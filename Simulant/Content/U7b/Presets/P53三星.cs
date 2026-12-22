using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.StatusDefs;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(5.3)]
    internal sealed class P53三星 : U7bPreset
    {
        public override string Name => "P5-3 三星（三色塔）";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(TowerOrder), "火易伤组首轮找塔方式", TowerRotation.Clockwise,
                (TowerRotation.Clockwise, "去火塔顺时针方向"),
                (TowerRotation.Counterclockwise, "去火塔逆时针方向"),
                (TowerRotation.FireLightningIce, "固定找雷"),
                (TowerRotation.FireIceLightning, "固定找冰")),
            Choice(nameof(IdleClockwise), "闲人组踩同色双塔中哪一个", true,
                (true, "偏顺时针／面向场外偏右"),
                (false, "偏逆时针／面向场外偏左"))
        };

        public TowerRotation TowerOrder { get; set; }
        public bool IdleClockwise { get; set; } = true;

        public P53三星() : base(6)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = Build(this, TowerOrder, IdleClockwise);
            timeline.At(29, Complete, "三星结束");
            return timeline;
        }

        private static readonly (string Name, ActionDef Hit, ActionDef Miss, StatusDef Status)[] Elements =
        {
            ("爆炎（火塔）", Actions.爆炎, Actions.三星_漏火塔, Statuses.火属性耐性大幅降低),
            ("暴雷（雷塔）", Actions.暴雷, Actions.三星_漏雷塔, Statuses.雷属性耐性大幅降低),
            ("冰封（冰塔）", Actions.冰封, Actions.三星_漏冰塔, Statuses.冰属性耐性大幅降低)
        };

        internal static SimTimeline Build(U7bPreset preset, TowerRotation order, bool idleClockwise)
        {
            var scene = preset.Scene;
            var timeline = new SimTimeline();
            // 三座同色塔连续排列。三轮各有四塔，每种元素恰好一次出现双塔。
            var colors = new[] { 0, 0, 0, 2, 2, 2, 1, 1, 1 };
            var rotation = preset.Random.Next(3) * 3;
            var mirror = preset.Random.Next(2) == 0;
            int TowerDirN9(int index) => Mod((mirror ? index : 8 - index) - rotation, 9);

            var positions = Enumerable.Range(0, 9).Select(index => Center + PolarDir(10, TowerDirN9(index), -9)).ToArray();
            var initialPairs = AllSlots.OrderBy(_ => preset.Random.Next()).ToArray();
            var statusBySlot = AllSlots.Select(slot => Array.IndexOf(initialPairs, slot) / 2).ToArray();
            var lightningClockwise = mirror;
            var fireToLightning = order == TowerRotation.Clockwise ? lightningClockwise :
                order == TowerRotation.Counterclockwise ? !lightningClockwise : order == TowerRotation.FireLightningIce;
            var doubles = new[] { 0, 1, 2 }.OrderBy(_ => preset.Random.Next()).ToArray();
            var picks = Enumerable.Range(0, 3).Select(_ => new[] { 0, 1, 2 }.OrderBy(i => preset.Random.Next()).ToArray()).ToArray();
            var towers = new EventObject[9];
            timeline.At(0, () => scene.Kefka.BeginCast(Actions.三星_读条), "三星读条");
            timeline.At(4.97, ShowTowers, "出现三组元素塔并施加初始易伤");

            for (var i = 0; i < 3; i++)
            {
                var round = i;
                var duplicate = doubles[round];
                var active = Enumerable.Range(0, 9).Where(index => index % 3 == picks[colors[index]][round] ||
                    colors[index] == duplicate && index % 3 == picks[colors[index]][(round + 1) % 3]).ToArray();
                var towerByColor = new int[4];
                foreach (var color in Enumerable.Range(0, 3))
                {
                    var selected = active.Where(index => colors[index] == color)
                        .OrderByDescending(TowerDirN9).ToArray();
                    towerByColor[color] = selected[selected.Length == 1 || idleClockwise ? 0 : 1];
                    if (color == duplicate)
                        towerByColor[3] = selected[idleClockwise ? 1 : 0];
                }
                int AssignedTower(int slot)
                {
                    var status = statusBySlot[slot];
                    if (status == 3)
                        return towerByColor[3];
                    var shift = round == 2 ? 0 : (round == 0) == fireToLightning ? 1 : 2;
                    return towerByColor[(status + shift) % 3];
                }
                var hit = 14 + round * 6.03;
                var inner = round != 1 && preset.Random.Next(2) == 0;
                var catastrophe = inner ? Actions.龙卷 : Actions.地震;
                var catastropheCast = inner ? Actions.二选一的灾祟_龙卷读条 : Actions.二选一的灾祟_地震读条;
                timeline.At(hit - 6.04, () =>
                {
                    foreach (var index in active)
                        scene.PlayEObjAnimation(towers[index], 0x20, 0x10);
                }, $"第 {round + 1} 轮三色塔发光");
                if (round != 1)
                {
                    timeline.At(hit - 4.91, () => scene.Kefka.BeginCast(catastropheCast), "二选一的灾祟读条");
                    timeline.At(hit - 0.65, () => scene.Kefka.Execute(catastropheCast), "二选一的灾祟起手");
                }
                timeline.At(hit - 4.35, () =>
                {
                    for (var slot = 0; slot < 8; slot++)
                    {
                        var position = positions[AssignedTower(slot)];
                        var radiusOffset = round == 1 ? 0 : inner ? -1.65f : 1.65f;
                        preset.Move(slot, position + Polar(radiusOffset, Center.HeadingTo(position)), hit - 0.24, hit + 0.35, 0.45f);
                    }
                }, $"第 {round + 1} 轮走向分配塔");
                timeline.At(hit, () => scene.Run(active.Select(CreateTower)), $"第 {round + 1} 轮三星踩塔");
                if (round != 1)
                    timeline.At(hit + 0.18, () => scene.Run(preset.Avoid(inner ? "龙卷（月环）" : "地震（钢铁）",
                        catastrophe, Center, πf, scene.Helpers[5])), inner ? "龙卷结算" : "地震结算");

                AreaCheck CreateTower(int tower, int helper)
                {
                    var element = Elements[colors[tower]];
                    var expected = AllSlots.Where(slot => AssignedTower(slot) == tower).ToArray();
                    var name = $"三星第 {round + 1} 轮／{element.Name}";
                    return new AreaCheck(name, element.Hit, positions[tower])
                    {
                        Visual = PlayTower
                    }.RequireSlots(expected).ReportTo(preset);

                    void PlayTower(CheckResult result)
                    {
                        var actor = scene.PlaceHelper(helper, positions[tower]);
                        if (result.Participants.Count == 0)
                            actor.Execute(element.Miss, snapshot: result.Snapshot);
                        else
                            result.Apply(actor, element.Hit);
                        scene.PlayEObjAnimation(towers[tower], 0x40, 1);
                        // 各施法者的易伤独立计时，踩塔时保留其他来源的同名易伤。
                        foreach (var member in result.Participants)
                            member.Actor.SetStatus(element.Status, source: actor);
                    }
                }
            }
            timeline.At(27.1, RemoveTowers, "移除三星塔与练习用元素易伤");
            return timeline;

            void ShowTowers()
            {
                scene.Kefka.Execute(Actions.三星_读条);

                for (var i = 0; i < towers.Length; i++)
                {
                    var color = colors[i];
                    var elementIndex = color == 0 ? 0 : 3 - color;
                    var baseId = 2015294u + (uint)elementIndex;
                    var layout = 12327430u + (uint)(elementIndex * 3 + i % 3);
                    towers[i] = scene.SpawnEObj(new EventObjectSpawnSpec
                    {
                        Index = (byte)i,
                        BaseId = baseId,
                        LayoutId = layout,
                        EventId = scene.DirectorId,
                        Pos = new Vector3(positions[i], 0),
                        Heading = (float)positions[i].HeadingTo(Center),
                        SharedTimelineState = 2,
                        SharedGroupState = (uint)((layout - 12327365) << 16) | 3,
                    });
                }
                foreach (var slot in AllSlots)
                {
                    if (statusBySlot[slot] < Elements.Length)
                        scene.Party[slot].SetStatus(Elements[statusBySlot[slot]].Status, source: scene.Kefka);
                }
            }

            void RemoveTowers()
            {
                foreach (var tower in towers)
                    scene.RemoveEObj(tower);
                foreach (var actor in scene.Party)
                    foreach (var element in Elements)
                        actor.RemoveStatus(element.Status);
            }
        }
    }

    internal enum TowerRotation
    {
        Clockwise,
        Counterclockwise,
        FireLightningIce,
        FireIceLightning
    }
}
