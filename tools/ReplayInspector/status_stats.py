"""从格式 5 的 FFXIV 回放统计玩家和宠物技能施加的状态。

initDelay 根据确认结果和非负的剩余时间推算倒计时起点。
本机的来源状态效果（0x0F）可以提前出现，首次可用时刻需要客户端观测。
"""

from __future__ import annotations

import argparse
import csv
import gzip
import hashlib
import itertools
import json
import math
import mmap
import os
import re
import struct
from collections import Counter, defaultdict, deque
from concurrent.futures import ProcessPoolExecutor
from dataclasses import dataclass, field
from pathlib import Path
from statistics import median


REPLAY_MAGIC = b"FFXIVREPLAY\0"
# 与 ReplayReader.cs 的格式 5 布局一致。
PACKET_OFFSET = 0x36C
PACKET_HEADER = struct.Struct("<HHII")
U16 = struct.Struct("<H").unpack_from
U32 = struct.Struct("<I").unpack_from
STATUS = struct.Struct("<HHfI")
RESULT_STATUS = struct.Struct("<BxH4xfI")
WINDOW_MS = 4000
CLOCK_TOLERANCE_MS = 90
NO_TARGET = (0, 0xE0000000)
CAPACITIES = {120: 1, 632: 8, 1208: 16, 1784: 24, 2360: 32}
RESULT_CAPACITIES = {96: 1, 360: 4, 712: 8, 1416: 16}

# 已核对的直接施加路径。一部分无目标或自身生效的技能不发 0x0E/0x0F。
# True 表示施法者，False 表示 ActionEffect 的实际目标。
STATUS_HINTS = {
    27: {80: True, 81: False},
    40: {87: True},
    188: {1944: True},
    3545: {2513: True},
    3612: {845: True, 846: False},
    7439: {1224: True},
    7480: {1299: True},
    7553: {13: False},
    7554: {14: False},
    25746: {2674: True, 2675: True, 2676: True},
    25765: {2513: True},
    25768: {2513: True},
    25862: {2709: True},
    25882: {2513: True},
    34652: {3679: True},
    34655: {3679: True},
    34658: {3679: True},
    34661: {3679: True},
    34683: {3674: True, 3691: True},
    34685: {3686: True},
    36935: {3838: True},
    36948: {2513: True},
}
# 条件触发首次出现在快照时，需要接近完整倒计时，以免把开场已有状态配给技能。
CONDITIONAL_FULL_SECONDS = {1299: 40, 3679: 30}

# 以两次判定分别计时。只有唯一的主人指令可与宠物技能配对时才补主人一行。
PET_COMMANDS = {
    803: 16537,
    805: 16538,
    7438: 7437,
    16547: 16546,
    16550: 16537,
    16551: 16538,
    25841: 25799,
}
COMMAND_ACTIONS = set(PET_COMMANDS.values())

EVIDENCE_FIELDS = (
    "replay", "build", "action_offset", "action_ms", "action_id", "caster", "owner",
    "sequence", "status_id", "recipient", "party_order", "first_recipient",
    "record_offset", "observed_ms", "remaining_ms", "kind",
)


def is_player(actor):
    return actor >> 28 == 1


@dataclass
class Cast:
    action: int
    source: int
    owner: int
    sequence: int
    at: int
    offset: int
    targets: tuple
    expected: dict = field(default_factory=dict)
    observations: dict = field(default_factory=dict)
    command: Cast | None = None


def replay_files(roots):
    paths = set()
    for root in roots:
        if root.is_dir():
            paths.update(p.resolve() for p in root.rglob("*.dat"))
        elif root.is_file():
            paths.add(root.resolve())
        else:
            raise FileNotFoundError(root)
    return sorted(paths, key=lambda path: str(path).casefold())


class ReplayScan:
    def __init__(self, data, build, profile):
        self.data = data
        self.build = build
        self.opcodes = {int(op, 0): name for name, op in profile["opcodes"].items()}
        self.owner = {}
        self.slots = {}
        self.pending = defaultdict(dict)
        self.recent = deque()
        self.by_sequence = defaultdict(list)
        self.prior_expiry = {}
        self.pet_commands = {}
        self.stats = Counter()
        self.conflicts = Counter()
        self.rows = []

    def read(self):
        data = self.data
        offset = PACKET_OFFSET
        last_ms = 0
        headers = PACKET_HEADER.unpack_from
        while offset < len(data):
            if len(data) - offset < PACKET_HEADER.size:
                raise ValueError(f"记录头截断，偏移 0x{offset:X}")
            opcode, length, at, actor = headers(data, offset)
            start = offset + PACKET_HEADER.size
            end = start + length
            if end > len(data):
                raise ValueError(f"负载截断，偏移 0x{offset:X}")
            self.stats["records"] += 1
            if at < last_ms:
                self.stats["time_regressions"] += 1
                self.flush(float("inf"))
                self.owner.clear()
                self.slots.clear()
                self.prior_expiry.clear()
            last_ms = at
            name = self.opcodes.get(opcode)
            if name:
                if name.startswith("Ability"):
                    self.flush(at - WINDOW_MS)
                    self.read_action(name, start, length, actor, at, offset)
                elif name.startswith("EffectResult"):
                    self.read_result(name, start, length, actor, at, offset)
                elif name in ("NpcSpawn", "NpcSpawn2", "PlayerSpawn", "DespawnCharacter"):
                    self.read_spawn(name, start, length, actor)
                elif actor in self.pending and "StatusEffectList" in name:
                    self.read_snapshot(name, start, length, actor, at, offset)
            offset = end
        self.flush(float("inf"))

    def conflict(self, name, length):
        self.conflicts[f"{name}/{length}"] += 1

    def read_spawn(self, name, start, length, actor):
        if name == "DespawnCharacter" and length == 8:
            previous = self.slots.pop(self.data[start], None)
            self.owner.pop(previous, None)
            self.owner.pop(U32(self.data, start + 4)[0], None)
            return
        player = name == "PlayerSpawn" and length == 0x298
        npc = name in ("NpcSpawn", "NpcSpawn2") and length == 0x290
        if not (player or npc):
            return
        common = start + (0x20 if player else 0x10)
        slot = self.data[common + 0x6E]
        previous = self.slots.get(slot)
        self.owner.pop(previous, None)
        self.slots[slot] = actor
        owner = U32(self.data, common + 0x44)[0]
        self.owner.pop(actor, None)
        if npc and is_player(owner):
            self.owner[actor] = owner

    def read_action(self, name, start, length, actor, at, offset):
        capacity = CAPACITIES.get(length)
        if capacity is None or name != f"Ability{capacity}":
            self.conflict(name, length)
            return
        owner = actor if is_player(actor) else self.owner.get(actor)
        data = self.data
        if not owner or data[start + 0x1F] != 1:
            return
        count = data[start + 0x21]
        if count > capacity:
            self.conflict(name, length)
            return
        action, sequence = struct.unpack_from("<II", data, start + 8)
        target_start = start + 0x30 + 64 * capacity
        targets = tuple(U32(data, target_start + 8 * index)[0] for index in range(count))
        cast = Cast(action, actor, owner, sequence, at, offset, targets)
        for index, target in enumerate(targets):
            for item in range(start + 0x2A + index * 64, start + 0x2A + (index + 1) * 64, 8):
                effect_type = data[item]
                if effect_type not in (0x0E, 0x0F):
                    continue
                holder = actor if effect_type == 0x0F else target
                status = U16(data, item + 6)[0]
                if holder not in NO_TARGET and status:
                    cast.expected.setdefault((status, holder), (index, "effect"))
        for status, at_source in STATUS_HINTS.get(action, {}).items():
            if at_source:
                cast.expected.setdefault((status, actor), (0, "hint"))
            else:
                for index, target in enumerate(targets):
                    if target not in NO_TARGET:
                        cast.expected.setdefault((status, target), (index, "hint"))

        self.stats["actions"] += 1
        if actor != owner and action in PET_COMMANDS:
            key = owner, PET_COMMANDS[action]
            commands = self.pet_commands.get(key, [])
            if len(commands) == 1 and at - commands[0].at <= WINDOW_MS:
                cast.command = commands.pop()
                self.stats["paired_pet_commands"] += 1
        elif actor == owner and action in COMMAND_ACTIONS:
            self.pet_commands.setdefault((owner, action), []).append(cast)
        self.recent.append(cast)
        if sequence:
            self.by_sequence[sequence].append(cast)
        for status, holder in cast.expected:
            for source in {actor, owner}:
                self.pending[holder].setdefault((status, source), []).append(cast)

    def read_result(self, name, start, length, holder, at, offset):
        capacity = RESULT_CAPACITIES.get(length)
        count = self.data[start] if length else 0
        if capacity is None or name != f"EffectResult{capacity if capacity != 1 else ''}" or count > capacity:
            self.conflict(name, length)
            return
        data = self.data
        for item in range(start + 4, start + 4 + 88 * count, 88):
            sequence, target = struct.unpack_from("<II", data, item)
            target_index, status_count = data[item + 18], data[item + 21]
            if status_count > 4:
                self.conflict(name, length)
                continue
            if not status_count:
                continue
            casts = [
                cast for cast in self.by_sequence.get(sequence, ())
                if 0 <= at - cast.at <= WINDOW_MS and (
                    target_index < len(cast.targets) and cast.targets[target_index] == target
                    or not cast.targets and holder in (cast.source, cast.owner) and target == holder
                ) and holder in (target, cast.source, cast.owner)
            ]
            if len(casts) != 1:
                if casts:
                    self.stats["ambiguous_results"] += 1
                continue
            cast = casts[0]
            for status_at in range(item + 24, item + 24 + 16 * status_count, 16):
                slot, status, seconds, source = RESULT_STATUS.unpack_from(data, status_at)
                if slot >= 60 or source not in (cast.source, cast.owner) or not status or not valid_time(seconds):
                    continue
                key = status, holder
                expected = cast.expected.get(key)
                kind = expected[1] if expected else "linked"
                cast.observations.setdefault((key, "result"), (offset, at, seconds, kind, target_index))
                self.prior_expiry[holder, status, source] = expiry(at, seconds)

    def read_snapshot(self, name, start, length, holder, at, offset):
        if name == "StatusEffectList" and length == 0x180:
            arrays = (0x14,)
        elif name == "BossStatusEffectList" and length == 0x2E8:
            arrays = (0, 0x17C)
        elif name == "StatusEffectListPlayerDouble" and length == 0x2D0:
            arrays = (0, 0x168)
        elif name == "StatusEffectList3" and length == 0x168:
            arrays = (0,)
        elif name in ("StatusEffectList2", "EurekaStatusEffectList") and length == 0x184:
            arrays = (0x18,)
        else:
            # 同 opcode 的玩法专用变体保留为待核对。
            self.conflict(name, length)
            return
        pending = self.pending[holder]
        seen = set()
        for first in arrays:
            for item in range(start + first, start + first + 360, 12):
                status, _, seconds, source = STATUS.unpack_from(self.data, item)
                status_key = status, source
                casts = pending.get(status_key)
                if not casts or not valid_time(seconds):
                    continue
                seen.add(status_key)
                candidates = [cast for cast in casts if 0 <= at - cast.at <= WINDOW_MS]
                if len(candidates) != 1:
                    continue
                cast = candidates[0]
                observation = (status, holder), "list"
                if observation in cast.observations:
                    continue
                key = holder, status, source
                observed_expiry = expiry(at, seconds)
                prior = self.prior_expiry.get(key)
                if prior is not None and observed_expiry <= prior + 220:
                    continue
                index, kind = cast.expected[status, holder]
                full = CONDITIONAL_FULL_SECONDS.get(status)
                if prior is None and kind == "hint" and full and not full - 0.2 <= seconds <= full + 0.2:
                    continue
                self.prior_expiry[key] = observed_expiry
                cast.observations[observation] = (offset, at, seconds, "list", index)
        for status, source in pending.keys() - seen:
            self.prior_expiry.pop((holder, status, source), None)

    def flush(self, until):
        while self.recent and self.recent[0].at < until:
            cast = self.recent.popleft()
            command_key = cast.owner, cast.action
            commands = self.pet_commands.get(command_key)
            if commands and cast in commands:
                commands.remove(cast)
                if not commands:
                    del self.pet_commands[command_key]
            if cast.sequence:
                casts = self.by_sequence[cast.sequence]
                casts.remove(cast)
                if not casts:
                    del self.by_sequence[cast.sequence]
            order = defaultdict(list)
            for (status, holder), (index, _) in cast.expected.items():
                order[status].append((index, holder))
                for source in {cast.source, cast.owner}:
                    pending = self.pending[holder]
                    casts = pending[status, source]
                    casts.remove(cast)
                    if not casts:
                        del pending[status, source]
                if not self.pending[holder]:
                    del self.pending[holder]

            for status, expected in order.items():
                expected.sort()
            command_rows = []
            for ((status, holder), _), (offset, at, seconds, kind, index) in sorted(cast.observations.items()):
                expected = order.get(status)
                if expected:
                    party = [actor for _, actor in expected if is_player(actor)]
                    party_order = party.index(holder) if holder in party else -1
                    first = holder == expected[0][1]
                else:
                    party_order = index if is_player(holder) and holder in cast.targets else -1
                    first = index == 0
                row = (
                    self.build, cast.offset, cast.at, cast.action, cast.source, cast.owner, cast.sequence,
                    status, holder, party_order, int(first), offset, at, round(seconds * 1000, 3), kind,
                )
                self.rows.append(row)
                if cast.command and kind != "linked":
                    command = cast.command
                    command_rows.append((
                        self.build, command.offset, command.at, command.action, command.source, command.owner,
                        command.sequence, *row[7:],
                    ))
            self.rows.extend(command_rows)


def valid_time(seconds):
    return math.isfinite(seconds) and 0 <= seconds <= 3600


def expiry(at, seconds):
    return at + seconds * 1000 if seconds else float("inf")


def scan_file(task):
    path, profiles = task
    try:
        with path.open("rb") as source:
            header = source.read(0x68)
            if not header.startswith(REPLAY_MAGIC):
                return None
            version, build = U16(header, 0x0C)[0], U32(header, 0x10)[0]
            profile = profiles.get(build)
            info = {"path": str(path), "format": version, "build": f"0x{build:08X}"}
            with mmap.mmap(source.fileno(), 0, access=mmap.ACCESS_READ) as data:
                info["bytes"] = len(data)
                info["sha256"] = hashlib.sha256(data).hexdigest()
                if version != 5 or not profile:
                    return {**info, "error": "没有已核对的格式或版本配置"}, ()
                info.update(version=profile["version"], opcode_source=profile["source"])
                try:
                    if len(data) < PACKET_OFFSET or U32(data, 0x68)[0] > 64:
                        raise ValueError("回放头或章节区无效")
                    scan = ReplayScan(data, build, profile)
                    scan.read()
                except ValueError as error:
                    return {**info, "error": str(error)}, ()
                scan.rows.sort(key=lambda row: (row[1], row[7]))
                return {**info, **scan.stats, "layout_conflicts": dict(scan.conflicts)}, scan.rows
    except (OSError, struct.error) as error:
        return {"path": str(path), "error": str(error)}, ()


def scan_all(paths, profiles, folder, workers):
    tasks = ((path, profiles) for path in paths)
    manifest = []
    seen = set()
    with ProcessPoolExecutor(max_workers=workers) as pool, gzip.open(
        folder / "status-evidence.tsv.gz", "wt", encoding="utf-8", newline="", compresslevel=3
    ) as dest:
        writer = csv.writer(dest, delimiter="\t")
        writer.writerow(EVIDENCE_FIELDS)
        for loaded in pool.map(scan_file, tasks, chunksize=1):
            if loaded is None:
                continue
            source, rows = loaded
            number = len(manifest) + 1
            manifest.append(source)
            digest = source.get("sha256")
            if digest in seen:
                source["duplicate"] = True
                continue
            if digest:
                seen.add(digest)
            writer.writerows((number, *row) for row in rows)
            if number % 25 == 0:
                print(f"已扫描 {number} 份回放", flush=True)
    (folder / "sources.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


@dataclass(frozen=True)
class Observation:
    holder: int
    order: int
    first: bool
    delta: float
    remaining: float
    kind: str

    @property
    def end(self):
        return self.delta + self.remaining


def read_evidence(path):
    with gzip.open(path, "rt", encoding="utf-8", newline="") as source:
        for row in csv.DictReader(source, delimiter="\t"):
            key = tuple(int(row[k]) for k in ("replay", "build", "action_offset", "action_id", "status_id"))
            yield key, Observation(int(row["recipient"]), int(row["party_order"]), row["first_recipient"] == "1",
                                   int(row["observed_ms"]) - int(row["action_ms"]), float(row["remaining_ms"]), row["kind"])


def study_durations(path):
    explicit = set()
    durations = defaultdict(Counter)
    for (_, build, _, action, status), row in read_evidence(path):
        if row.kind in ("effect", "hint"):
            explicit.add((action, status))
            whole = round(row.remaining / 500) * 500
            if abs(whole - row.remaining) < 3:
                durations[build, action, status][whole] += 1
    return explicit, durations


def measure_cast(rows, durations):
    by_holder = defaultdict(list)
    for row in rows:
        by_holder[row.holder].append(row)
    observed = []
    timed = any(durations)
    for items in by_holder.values():
        result = next((row for row in items if row.kind != "list"), None)
        snap = next((row for row in items if row.kind == "list"), None)
        if result and not result.remaining and timed:
            # 已确认有正持续时间的状态可能在后续确认前已被消耗。
            result = None
        if snap and (snap.remaining or not timed) and (
            not result or abs(snap.end - result.end) <= CLOCK_TOLERANCE_MS and snap.delta < result.delta
        ):
            observed.append(snap)
        elif result:
            observed.append(result)
    if not observed:
        return None, None, None, 0

    ends = [row.end for row in observed]
    remaining = [row.remaining for row in observed]
    observation_times = [row.delta for row in observed]
    first = next((row for row in observed if row.first), None)
    duration = infer_duration(observed, durations)
    common_snapshot = Counter((row.delta, round(row.remaining)) for row in observed if row.kind == "list")
    shared = common_snapshot.most_common(1)
    simultaneous = len(observed) > 1 and max(ends) - min(ends) <= CLOCK_TOLERANCE_MS and (
        max(observation_times) == min(observation_times) or max(remaining) - min(remaining) >= 60
    )
    if shared and shared[0][1] >= max(2, math.ceil(len(observed) * 2 / 3)):
        # 同刻状态列表有多个目标，且各自已通过剩余时间或后续确认的到期时间校验。
        simultaneous = True
        initial = shared[0][0][0]
    elif simultaneous and duration is not None:
        initial = max(0.0, median(ends) - duration)
    elif first and duration is not None:
        initial = max(0.0, first.end - duration)
    else:
        initial = None
    ally = sorted((row.order, row.end) for row in observed if row.order >= 0)
    differences = [second[1] - first[1] for first, second in zip(ally, ally[1:]) if second[0] == first[0] + 1]
    gap = None
    if differences:
        gap = 0.0 if simultaneous else max(0.0, sum(differences) / len(differences))
    return duration, initial, gap, len(differences)


def infer_duration(observed, durations):
    remaining = [row.remaining for row in observed]
    if not any(remaining):
        return 0
    if all(row.kind != "list" for row in observed) and max(remaining) - min(remaining) < 3:
        nominal = median(remaining)
        if len(remaining) > 1 or abs(round(nominal / 500) * 500 - nominal) < 3:
            return nominal
    ends = [row.end for row in observed]
    shortest = max(remaining) - 12
    longest = min(ends) + CLOCK_TOLERANCE_MS
    possible = [(count, nominal) for nominal, count in durations.items() if shortest <= nominal <= longest]
    if possible:
        return max(possible)[1]
    lower = math.ceil(shortest / 1000)
    upper = math.floor(longest / 1000)
    if lower == upper:
        return lower * 1000
    # 固定倒计时从判定时开始的样本，校正后的到期时间聚集在整数秒附近。
    end = median(ends)
    nearest = round(end / 1000) * 1000
    if abs(end - nearest) <= 120 and shortest <= nearest <= longest:
        return nearest
    return None


def index_names(root):
    jobs = root / "Simulant/Simulation/Runtime/PlayerActions"
    action_names = {}
    status_names = {}
    for path in [jobs / "GeneralActions.cs", *sorted((jobs / "Jobs").glob("*Actions.cs"))]:
        source = path.read_text(encoding="utf-8-sig")
        for enum, names in (("ActionId", action_names), ("StatusId", status_names)):
            match = re.search(r"\benum " + enum + r"\s*:[^\n]+\n\s*\{([^}]+)\}", source)
            if match:
                for name, number in re.findall(r"(\w+)\s*=\s*(0x[\da-fA-F]+|\d+)", match[1]):
                    names.setdefault(int(number, 0), name)
    return action_names, status_names


def percentile(values, ratio):
    ordered = sorted(values)
    return ordered[round((len(ordered) - 1) * ratio)]


def format_seconds(value):
    return "" if value is None else f"{value / 1000:.3f}"


def summarize(folder, root, include_actions, game_names):
    path = folder / "status-evidence.tsv.gz"
    explicit, durations = study_durations(path)
    samples = defaultdict(list)
    for (_, build, _, action, status), cast in itertools.groupby(read_evidence(path), key=lambda row: row[0]):
        rows = [obs for _, obs in cast if obs.kind != "linked" or (action, status) in explicit]
        if rows:
            values = measure_cast(rows, durations[build, action, status])
            if any(value is not None for value in values[:3]):
                samples[action, status].append((build, *values))
    action_names, status_names = index_names(root)
    if game_names:
        labels = json.loads(game_names.read_text(encoding="utf-8-sig"))
        action_names.update({int(key): value for key, value in labels["Action"].items()})
        status_names.update({int(key): value for key, value in labels["Status"].items()})
    if include_actions:
        observed_actions = {action for action, _ in samples}
        for action in include_actions - observed_actions:
            samples[action, 0] = []

    with (folder / "skills.tsv").open("w", encoding="utf-8-sig", newline="") as dest, (
        folder / "large-variation.tsv"
    ).open("w", encoding="utf-8-sig", newline="") as exceptions:
        writer = csv.writer(dest, delimiter="\t")
        spread = csv.writer(exceptions, delimiter="\t")
        writer.writerow(("skill", "duration", "initDelay", "gap", "samples"))
        spread.writerow(("skill", "metric", "p10", "p90"))
        for (action, status), entries in sorted(samples.items()):
            skill = f"{action_names.get(action, '技能')} [{action}]"
            if status:
                skill += f" · {status_names.get(status, '状态')} [{status}]"
            metrics = [[row[index] for row in entries if row[index] is not None] for index in (1, 2, 3)]
            duration = median(metrics[0]) if metrics[0] else None
            initial = median(metrics[1]) if metrics[1] else None
            gap_count = sum(row[4] for row in entries)
            gap = None
            if gap_count:
                gap = sum(row[3] * row[4] for row in entries if row[4]) / gap_count
                if gap < 10 and percentile(metrics[2], 0.9) == 0:
                    gap = 0
            writer.writerow((skill, *map(format_seconds, (duration, initial, gap)), len(entries)))
            for name, values, threshold in zip(("duration", "initDelay", "gap"), metrics, (1000, 500, 200)):
                if len(values) < 10:
                    continue
                low, high = percentile(values, 0.1), percentile(values, 0.9)
                if high - low > threshold:
                    spread.writerow((skill, name, format_seconds(low), format_seconds(high)))
    print(f"{len(samples)} 个技能状态组合，{sum(map(len, samples.values()))} 次技能状态样本", flush=True)


def main():
    here = Path(__file__).resolve().parent
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("roots", nargs="*", type=Path, help="回放文件或递归扫描的目录")
    parser.add_argument("--out", required=True, type=Path, help="输出报告目录")
    parser.add_argument("--profiles", type=Path, default=here / "status_profiles.json", help="客户端版本与操作码表")
    parser.add_argument("--workers", type=int, default=min(4, os.cpu_count() or 1))
    parser.add_argument("--reuse-evidence", action="store_true", help="使用输出目录里已有的配对结果重新统计")
    parser.add_argument("--include-actions", type=Path, help="每行一个技能编号，保留样本数为零的行")
    parser.add_argument("--game-names", type=Path, help="Action 和 Status 的客户端名称 JSON")
    args = parser.parse_args()
    if not args.roots and not args.reuse_evidence:
        parser.error("请提供至少一个回放目录或文件")
    if args.workers < 1:
        parser.error("进程数至少为 1")
    args.out.mkdir(parents=True, exist_ok=True)
    if not args.reuse_evidence:
        profiles = {int(key, 0): row for key, row in json.loads(args.profiles.read_text(encoding="utf-8")).items()}
        scan_all(replay_files(args.roots), profiles, args.out, args.workers)
    include = set()
    if args.include_actions:
        include = {int(line) for line in args.include_actions.read_text(encoding="utf-8").splitlines() if line.strip()}
    summarize(args.out, here.parents[1], include, args.game_names)


if __name__ == "__main__":
    main()
