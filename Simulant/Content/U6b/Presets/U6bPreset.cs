using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    /// <summary>
    /// 用于表示 随机 + 1-4 的枚举，不同阶段语义不同。
    /// </summary>
    internal enum TargetNumber
    {
        [RandomEnum(First, Second, Third, Fourth)]
        Random = -1,
        First, Second, Third, Fourth
    }

    /// <summary>绝欧练习共用的小队、场地和开战流程。</summary>
    internal abstract class U6bPreset : SimPresetBase<Scene>
    {
        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

        public override int TerritoryId => 1122;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override int Level => 90;
        protected override double StartDelay => ManualStart ? 0.00 : base.StartDelay;

        internal enum Glitch
        {
            [RandomEnum(Mid, Far)]
            Random,
            Mid,
            Far
        }

        internal enum WeaponTypeM
        {
            [RandomEnum(Steel, Shield)]
            Random,
            Steel,
            Shield
        }

        internal enum WeaponTypeF
        {
            [RandomEnum(Cross, Sword)]
            Random,
            Cross,
            Sword
        }

        internal Glitch LinkDistance { get; set; }
        internal WeaponTypeM WeaponM { get; set; }
        internal WeaponTypeF WeaponF { get; set; }
        protected bool Far => LinkDistance == Glitch.Far;
        protected bool Shield => WeaponM == WeaponTypeM.Shield;
        protected bool Sword => WeaponF == WeaponTypeF.Sword;

        /// <summary>故障连线：远/中。</summary>
        protected static ComboBoxOption<Glitch> GlitchLinkDistanceOption()
            => Choice(nameof(LinkDistance), "故障连线", Glitch.Random,
                (Glitch.Random, "随机"), (Glitch.Mid, "中线"), (Glitch.Far, "远线"));

        protected static ComboBoxOption<WeaponTypeM> WeaponTypeOptionM()
            => Choice(nameof(WeaponM), "欧米茄 M", WeaponTypeM.Random,
                (WeaponTypeM.Random, "随机"), (WeaponTypeM.Steel, "无（钢铁）"), (WeaponTypeM.Shield, "盾（月环）"));

        protected static ComboBoxOption<WeaponTypeF> WeaponTypeOptionF()
            => Choice(nameof(WeaponF), "欧米茄 F", WeaponTypeF.Random,
                (WeaponTypeF.Random, "随机"), (WeaponTypeF.Cross, "无（十字）"), (WeaponTypeF.Sword, "剑（辣翅）"));

        protected const string PrioTHD = "12345678";
        protected const string PrioHTDH = "23184567";
        protected const string PrioTMRH = "45183627";
        protected const string PrioHTD = "34125678";
        protected const bool DefaultEqualGroups = true;

        internal string Priority { get; set; }
        internal TargetNumber SelfNumber { get; set; }
        internal bool EqualGroups { get; set; }
        internal bool AutoMarkByPriority { get; set; }

        /// <summary>点名时从存活队员中不重复抽取，人数不足时只返回实际目标。</summary>
        internal int[] DrawLivingSlots(int count)
        {
            var slots = Scene.Snapshot().Alive().Members.Select(member => member.Slot).ToArray();
            AssignmentRandom.Shuffle(slots, Random);
            return slots.Take(count).ToArray();
        }

        // 按 MT、ST、H1、H2、D1～D4 顺序记录名次，数值越小越优先。
        protected static ComboBoxOption<string> PriorityOption()
            => Choice(nameof(Priority), "同点名优先级", PrioHTDH,
                (PrioHTDH, "国服：H1 MT ST D1–D4 H2"),
                (PrioTHD, "MT ST H1 H2 D1–D4"),
                (PrioTMRH, "美服：H1 D3 D1 MT ST D2 D4 H2"),
                (PrioHTD, "H1 H2 MT ST D1–D4"));

        protected static ComboBoxOption<TargetNumber> NumberOption()
            => Choice(nameof(SelfNumber), "自身序号", TargetNumber.Random,
                (TargetNumber.Random, "随机"),
                (TargetNumber.First, "1 号"),
                (TargetNumber.Second, "2 号"),
                (TargetNumber.Third, "3 号"),
                (TargetNumber.Fourth, "4 号"));

        protected static CheckBoxOption AutoMarkByPriorityOption()
            => new CheckBoxOption(nameof(AutoMarkByPriority), "自动标点", false,
                "分工完全遵循优先级，此阶段处理机制不需要标点。");

        protected static CheckBoxOption EqualGroupsOption()
            => new CheckBoxOption(nameof(EqualGroups), "等概率练习高低优先级", DefaultEqualGroups,
                "使本人被分到高、低优先级的概率相等。优先级最高和最低的职能不受影响。");

        /// <summary>仅显示已经排好的分工，不从头标反推站位。</summary>
        protected void MarkByPriority(IEnumerable<int> slots, MarkerType[] markers)
        {
            if (AutoMarkByPriority)
                Scene.MarkParty(slots.Select((slot, i) => (Scene.Party[slot], markers[i])).ToArray());
        }

        protected void ClearPriorityMarks(MarkerType[] markers)
        {
            if (!AutoMarkByPriority)
                return;
            foreach (var marker in markers)
                Scene.ClearMark(marker);
        }

        protected override string FormatFailure(MechanicError error) => TimedFailure(_preset.Name, error);

        protected sealed override void OnStart()
        {
            PrepareBosses();
            PositionParty(InitialPartyPosition, Center);
            StartCombat(SetOpeningEnmity, BeginExercise);
        }

        protected virtual void PrepareBosses() => Scene.PrepareP1Omega(ManualStart);

        /// <summary>单练开场按此区域放置队员，完整阶段可用同一子预设的点位安排机制前集合。</summary>
        internal virtual SimPosition InitialPartyPosition(int slot)
        {
            // 欧米茄追到距一仇约 14.5 米时停下。手动开怪时 MT 站在正南，把欧米茄带到场中。
            if (ManualStart && slot == 0)
                return Center + Polar(14.50, 0);
            return SimPosition.Rectangle(Center + Polar(13, 0), 2, 0.25f);
        }

        private void BeginExercise()
        {
            BeginTimeline();
            PlayFromOrigin(BuildExercise());
        }

        internal abstract SimTimeline BuildExercise();

        protected const double Opening = 10.20;

        protected SimTimeline BuildOpening()
            => new SimTimeline().Repeat(3.10, 3.00, 3, _ => AutoAttack(), "欧米茄开场普攻");

        protected void AutoAttack() => Scene.OmegaP1.Execute(Actions.AutoAttack_P1, Scene.OmegaP1.GetPartyEnmityOrder()[0]);

        protected static void AutoAttackTwin(SimActor boss, ActionDef action)
            => boss.Execute(action, boss.GetPartyEnmityOrder()[0]);

        /// <summary>三阶段普攻在出手时读取当前一仇。</summary>
        protected void AutoAttackP3() => Scene.OmegaP34.Execute(Actions.AutoAttack_P3, Scene.OmegaP34.GetPartyEnmityOrder()[0]);

        /// <summary>循环程序的破灭之印持续 11 秒，探测式波动炮持续 7 秒。再次受击时由本次施法者施加死亡宣告。</summary>
        internal static void ApplyDoom(SimActor actor, SimActor source, float seconds)
        {
            if (actor.HasStatus(Statuses.破灭之印_贰))
            {
                actor.RemoveStatus(Statuses.破灭之印_贰);
                actor.SetStatus(Statuses.死亡宣告, source: source);
            }
            else if (!actor.HasStatus(Statuses.死亡宣告))
                actor.SetStatus(Statuses.破灭之印_贰.Duration(seconds), 1, source);
        }

        /// <summary>只附加伤害降低的技能按实际受击者报告个人失误，判定后继续模拟。</summary>
        internal void CheckDamageDown(string name, ActionResult hit)
        {
            if (hit.Hits.Count == 0)
                return;
            Scene.Run(new AreaCheck(name, hit)
            {
                MaxPlayers = 0,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Failed = result => Report(result.DescribeFailure(name, Array.Empty<int>())
                    .WithAttribution(result.Participants.Select(member => member.Slot)), result)
            });
        }

        protected virtual void SetOpeningEnmity()
        {
            // P2 由完整阶段的登场节点或单练的起读节点建立仇恨。
            if (Phase == Scene.P1)
            {
                Scene.StartP1Combat();
                Scene.OmegaP1.FollowTopEnmity = ManualStart ? EnmityFollowMode.MoveAndFace : EnmityFollowMode.FacingOnly;
            }
            MoveAll(slot => Scene.Party[slot].Pos, Now, Now + (ManualStart ? Opening : StartDelay));
        }

        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            Priority = options.Read(nameof(Priority), PrioHTDH);
            EqualGroups = options.Read(nameof(EqualGroups), DefaultEqualGroups);
            SelfNumber = TargetNumber.Random.ResolveRandom(Random);
        }

        protected (int[] Numbers, int[][] Pairs) DrawNumbers()
        {
            var order = AllSlots.OrderBy(slot => Priority[slot]).ToArray();
            var numbers = AssignmentRandom.EqualDraw(new[] { 0, 0, 1, 1, 2, 2, 3, 3 }, Random, Self,
                number => number == (int)SelfNumber, EqualGroups ? order : null);
            var pairs = order.GroupBy(slot => numbers[slot]).OrderBy(pair => pair.Key).Select(pair => pair.ToArray()).ToArray();
            return (numbers, pairs);
        }

        protected void LogGroups(string name, int[][] pairs)
        {
            var groups = pairs.Select((pair, number) => $"#{number + 1} {Roles[pair[0]]} {Roles[pair[1]]}");
            _host.LogSim($"[{name}] " + string.Join("；", groups));
        }
    }
}
