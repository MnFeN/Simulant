using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.StatusDefs;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using System.Linq;

namespace Simulant.Content.U7b.Presets
{
    internal sealed partial class P4完整
    {
        private readonly bool[] _exReal = new bool[4];
        private bool _fireFirst;
        private bool _earlyFirst;
        private readonly int[][] _elements = { new int[4], new int[4] };
        private readonly int[][] _spreads = { new int[2], new int[2] };
        private readonly int[][] _eyes = { new int[2], new int[2] };
        private readonly int[][] _bombs = { new int[4], new int[4] };
        private readonly bool[] _faceEyes = new bool[2];
        private readonly bool[] _keepMoving = new bool[8];
        private readonly bool[] _lightning = new bool[8];
        private readonly bool[] _goLeft = new bool[8];
        private int _potDir8;
        private bool _purpleLeft;

        private void AssignCrosses()
        {
            // 有眼时，短炸弹来自第一次大十字，长炸弹来自第二次。无眼时相反。
            var bombRound = SelfBomb == Bomb.Short ? 0 : 1;
            var hasEye = SelfEyeMotion == EyeMotion.RealEye || SelfEyeMotion == EyeMotion.FakeEye;
            var bombWave = hasEye ? bombRound : 1 - bombRound;
            var still = SelfEyeMotion == EyeMotion.RealEye || SelfEyeMotion == EyeMotion.NoEyeStill;
            for (var i = 0; i < _exReal.Length; i++)
                _exReal[i] = i == bombWave ? still : Random.Next(2) == 0;
            _fireFirst = Random.Next(2) == 0;

            // 自身雷水来自另一次大十字。每组的四个名额按第一次获得的雷、水、短炸弹、长炸弹排列。
            var elementRound = SelfElement == Element.ShortLightning || SelfElement == Element.ShortWater ? 0 : 1;
            var elementIndex = SelfElement == Element.ShortLightning || SelfElement == Element.LongLightning ? 0 : 1;
            _earlyFirst = elementRound != bombWave;
            var selfIndex = bombWave == 0 ? 2 + bombRound : elementIndex;
            var selfShortIndex = bombRound == 0 ? elementIndex : 1 - elementIndex;
            for (var group = 0; group < 2; group++)
            {
                // 第二次大十字两两互换。同组两轮雷对应相同长短的炸弹，另一组的配对相反。
                var ownGroup = group == Self / 4;
                var pool = group == 0 ? new[] { 0, 1, 2, 3 } : new[] { 4, 5, 6, 7 };
                var slots = ownGroup ? AssignmentRandom.EqualDraw(pool, Random, selfIndex, slot => slot == Self)
                    : Random.Shuffled(pool);
                var shortIndex = ownGroup ? selfShortIndex : 1 - selfShortIndex;
                var first = _earlyFirst ? 0 : 1;
                var offset = group * 2;
                _elements[first][offset] = slots[0];
                _elements[first][offset + 1] = slots[1];
                _elements[1 - first][offset] = slots[2 + shortIndex];
                _elements[1 - first][offset + 1] = slots[3 - shortIndex];

                _eyes[0][group] = slots[2];
                _eyes[1][group] = slots[1 - shortIndex];
                _bombs[0][offset] = slots[2];
                _bombs[0][offset + 1] = slots[shortIndex];
                _bombs[1][offset] = slots[3];
                _bombs[1][offset + 1] = slots[1 - shortIndex];
            }

            for (var round = 0; round < 2; round++)
            {
                _faceEyes[round] = !_exReal[round];
                var real = _exReal[ElementWave(round)];
                for (var group = 0; group < 2; group++)
                {
                    var offset = group * 2;
                    _lightning[_elements[round][offset]] = true;
                    _spreads[round][group] = _elements[round][offset + (real ? 0 : 1)];
                    _keepMoving[_bombs[round][offset]] = !_exReal[0];
                    _keepMoving[_bombs[round][offset + 1]] = !_exReal[1];
                }
            }

            _potDir8 = (int)ExdeathDirection;
            _purpleLeft = Random.Next(2) == 0;
        }

        // 早、晚两轮雷水压缩分别来自哪一次大十字；同一轮炸弹则各有两人来自两次大十字。
        private int ElementWave(int round) => _earlyFirst ? round : 1 - round;

        private void ApplyCross(int wave)
        {
            if (wave == 2)
            {
                foreach (var slot in AllSlots)
                {
                    var actor = Scene.Party[slot];
                    var death = _exReal[2] ? Statuses.超越死亡_真 : Statuses.超越死亡_假;
                    actor.SetStatus(_lightning[slot] ? death : Statuses.亚拉戈领域);
                    var purple = Random.Next(2) == 0;
                    actor.SetStatus(Color(purple, _exReal[2]));
                    // 原雷得死超吃同色，原水得亚拉戈吃异色。两次真假均不改变实际选边规则。
                    _goLeft[slot] = _purpleLeft == (purple == _lightning[slot]);
                }
                return;
            }

            var round = _earlyFirst ? wave : 1 - wave;
            var seconds = (round == 0 ? 51 : 76) - 15 * wave;
            foreach (var slot in _elements[round])
            {
                var status = _lightning[slot] ? Statuses.叉形闪电 : Statuses.水属性压缩;
                Scene.Party[slot].SetStatus(status.Duration(seconds));
            }
            foreach (var slot in _eyes[wave])
                Scene.Party[slot].SetStatus(Statuses.诅咒之嚎.Duration(wave == 0 ? 60 : 69));
            for (var group = 0; group < 2; group++)
            {
                var index = group * 2 + wave;
                Scene.Party[_bombs[0][index]].SetStatus(Statuses.加速度炸弹.Duration(51 - wave * 15));
                Scene.Party[_bombs[1][index]].SetStatus(Statuses.加速度炸弹.Duration(76 - wave * 15));
            }
        }

        private static StatusDef Color(bool purple, bool real)
        {
            if (real)
                return purple ? Statuses.生者之伤_真 : Statuses.死者之伤_真;
            return purple ? Statuses.生者之伤_假 : Statuses.死者之伤_假;
        }

        private static readonly StatusDef[] Colors =
        {
            Statuses.生者之伤_真, Statuses.死者之伤_真, Statuses.生者之伤_假, Statuses.死者之伤_假
        };

        private static void RemoveColor(SimActor actor)
        {
            foreach (var status in Colors)
                if (actor.HasStatus(status))
                    actor.RemoveStatus(status);
        }

        private void ResolveHalf(ActionResult hit)
        {
            var purple = hit.Action.Id == Actions.生者暗黑光.Id;
            var name = purple ? "生者暗黑光（紫）" : "死者暗黑光（蓝）";
            var expected = AllSlots.Where(slot => _goLeft[slot] == (purple == _purpleLeft)).ToArray();
            var check = new AreaCheck(name, hit).RequireSlots(expected);
            check.FailureSeverity = MechanicFailureSeverity.Warning;
            check.Failed = result =>
            {
                var error = result.DescribeFailure(name, expected);
                Report(error.WithAttribution(error.Missing.Concat(error.Extra)), result);
            };
            Scene.Run(check);
            Scheduler.ScheduleRelativeToNode(0.25, ApplyColor, name + "更新生死状态");

            void ApplyColor()
            {
                var color = Color(purple, true);
                foreach (var member in hit.Hits)
                {
                    var actor = member.Actor;
                    // 同编号的光不再附加新色。真死超在此处消耗，亚拉戈同色失误则仍保留原色。
                    if (actor.HasStatus(color))
                    {
                        if (actor.HasStatus(Statuses.超越死亡_真))
                        {
                            actor.RemoveStatus(color);
                            actor.RemoveStatus(Statuses.超越死亡_真);
                        }
                        continue;
                    }
                    // 两侧重叠时，第二次命中覆盖第一次刚写入的实色。
                    RemoveColor(actor);
                    actor.SetStatus(color, source: hit.Caster);
                }
            }
        }

        private void ResolveFields()
        {
            var action = _exReal[2] ? Actions.死亡波涛 : Actions.假死亡波涛;
            foreach (var slot in AllSlots)
            {
                var actor = Scene.Party[slot];
                RemoveColor(actor);
                // 按大十字分配的四名领域持有人锁定，状态在锁定时到期。
                if (_lightning[slot])
                    continue;
                var position = actor.JudgementPosition;
                Scheduler.ScheduleRelativeToNode(0.1, () => Scene.NextDummy(position).Execute(action), "死亡波涛");
            }
        }

        private void ResolveElement(int round, int slot)
        {
            var spread = _spreads[round].Contains(slot);
            var lightning = _lightning[slot];
            var action = lightning
                ? (spread ? Actions.死亡落雷_分散 : Actions.死亡落雷_分摊)
                : (spread ? Actions.死亡波纹_分散 : Actions.死亡波纹_分摊);
            var expected = spread ? new[] { slot } :
                AllSlots.Where(other => (other < 4) == (slot < 4) && !_spreads[round].Contains(other)).ToArray();
            var name = $"第 {round + 1} 轮" + (lightning ? "死亡落雷" : "死亡波纹") + (spread ? "分散" : "三人分摊");
            Scene.Run(new AreaCheck(name, action, centerSlot: slot).RequireSlots(expected)
                .ReportTo(this, slot).FromDummy(Scene, Scene.Party[slot]));
        }

        private void CheckBombs(int round, double delay)
        {
            var name = $"第 {round + 1} 轮加速度炸弹";
            foreach (var slot in _bombs[round])
            {
                Scene.Run(new MotionStateCheck(slot, _keepMoving[slot], delay, duration: 0)
                {
                    Name = name,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    Failed = Explode
                });
            }

            void Explode(CheckResult result)
            {
                var member = result.Participants[0];
                Scene.NextDummy(member.Position).Execute(Actions.死亡爆弹, member.Actor);
                var slots = new[] { member.Slot };
                var rule = _keepMoving[member.Slot]
                    ? "假炸弹判定前 1 秒需要保持移动，或在最后 0.5 秒持续做动作。"
                    : "真炸弹判定前 1 秒需要停止移动，最后 0.5 秒也不能做动作。";
                Report(MechanicError.Rule(name, slots, rule).WithAttribution(slots, "自身" + result.Reason), result);
            }
        }
    }
}
