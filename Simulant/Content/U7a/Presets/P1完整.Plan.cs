using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7a.Presets
{
    internal sealed partial class P1FullLogic
    {
        // 数据来源：R2 = 光暗未来绝境战 2026.12.07 01.21.02.dat 第三把，R1 = 00.53.28.dat，均为国服 7.59。
        // 时刻写 R2 第三把的文件毫秒，首次普攻 09:15.684 为 P1 机制原点；# 为 ReplayInspector 包序号。
        private const int Pull = 555684;
        private static double At(int replayMs) => (replayMs - Pull) / 1000.0;

        // 第二、三把相对首次普攻的读条与结算时刻逐项相差不超过 0.3 秒，取第三把。
        private const int AutoAttackCast = 555684;          // #41473 40116 首次普攻
        private const int BossWalkIn = 555910;              // #41594 首领从 (100,90) 走向场中
        private const int CycloneCast = 562852;             // #42534 40148 起读 6.2 秒
        private const int CycloneCastEffect = 569348;       // #43237
        private const int TrailCast = 574904;               // #44583 40168 起读 4.7 秒，目标 MT
        private const int FirstTankSwap = 575174;          // #44631 副坦挑衅
        private const int TrailEffect = 579888;             // #45005
        private const int TrailStatus = 580693;             // #45060 4166 15.24 秒、2940 14 秒
        private const int TrailBurn = 596015;               // #46299 40169 两道
        private const int Teleport = 583987;                // #45370 40173 回到场中
        private const int UtopianCast = 586752;             // #45673 40154 起读 3.7 秒
        private const int UtopianEffect = 590714;           // #45958 同刻禁选、天气 4（3 秒过渡）
        private const int BossReturn = 635881;              // #51066 场中现身并恢复选中
        private const int GloryCast = 637127;               // #51331 40170 起读 4.7 秒
        private const int GloryEffect = 642123;             // #51816
        private const int GloryBleed = 642922;              // #51894 出血 2951 15 秒
        private const int FallOfFaithCast = 648665;         // #52328 40137，罪壤断轮次原点
        private const int SecondGloryCast = 672609;         // #54897
        private const int SecondTrailCast = 681124;         // #55566 目标 ST
        private const int SecondTankSwap = 682139;         // #55698 主坦挑衅
        private const int SecondTrailEffect = 686155;       // #56093
        private const int SecondTrailStatus = 686925;       // #56147
        private const int SecondTrailBurn = 702234;         // #57639
        private const int SecondTeleport = 688621;          // #56257
        private const int AdvanceCast = 706788;             // #58227 40128 起读 9.7 秒
        private const int BossDeath = 712766;               // #58739 首领倒下，推进节点

        private static readonly int[] AutoAttacks =
        {
            555684, 558712, 561732, 582295, 585322, 637034, 645104, 648175, 671485, 679563, 688525, 701660, 704697
        };

        private const ushort TrailMarker = 0xDA;               // #44584 TargetIcon

        // 开怪站位，R2 第三把 +0.5 秒（各包最近的移动记录）。
        private static readonly Vector2[] PullPositions =
        {
            new Vector2(99.9f, 107.7f), new Vector2(98.7f, 94.3f), new Vector2(92.8f, 107.6f), new Vector2(101.0f, 107.3f),
            new Vector2(96.3f, 98.1f), new Vector2(100.0f, 95.5f), new Vector2(97.7f, 111.5f), new Vector2(109.5f, 103.0f)
        };

        // 暴风破读条前的站位，R2 第三把 +3.0 秒；R1、R2 第一把同时刻相差在 2 米内。
        private static readonly Vector2[] OpeningPositions =
        {
            new Vector2(100.2f, 98.3f), new Vector2(103.3f, 101.5f), new Vector2(90.7f, 99.9f), new Vector2(100.5f, 107.3f),
            new Vector2(95.5f, 104.8f), new Vector2(100.4f, 105.7f), new Vector2(91.5f, 102.6f), new Vector2(109.2f, 96.0f)
        };

        // 暴风破结束后到乐园绝技前，R2 第三把 +28.0 秒。
        private static readonly Vector2[] AfterCyclonePositions =
        {
            new Vector2(100.1f, 94.6f), new Vector2(99.8f, 93.6f), new Vector2(90.6f, 100.1f), new Vector2(100.1f, 104.1f),
            new Vector2(97.3f, 103.2f), new Vector2(103.7f, 104.7f), new Vector2(92.8f, 92.8f), new Vector2(111.6f, 94.0f)
        };

        // 第一次光焰圆光后到罪壤断前，R2 第三把 +88.0 秒。
        private static readonly Vector2[] AfterGloryPositions =
        {
            new Vector2(94.7f, 99.7f), new Vector2(100.1f, 94.8f), new Vector2(94.7f, 92.8f), new Vector2(93.9f, 96.8f),
            new Vector2(103.7f, 94.4f), new Vector2(103.3f, 96.7f), new Vector2(105.5f, 101.2f), new Vector2(104.6f, 105.2f)
        };

        // 罪壤断后到塔前，R2 第三把 +128.0 秒，三把一致为两 T 在北、其余在南。
        private static readonly Vector2[] AfterFaithPositions =
        {
            new Vector2(99.2f, 96.4f), new Vector2(99.7f, 95.0f), new Vector2(99.6f, 105.8f), new Vector2(98.6f, 105.6f),
            new Vector2(102.1f, 105.1f), new Vector2(98.1f, 104.4f), new Vector2(100.0f, 107.1f), new Vector2(101.9f, 105.1f)
        };

        /// <summary>正北为 0 度、顺时针增加的罗盘方向转为场地坐标。</summary>
        private static Vector2 Compass(double degrees, float radius) => Center + Direction(Math.PI - degrees * Math.PI / 180) * radius;

        private sealed class P1Plan
        {
            internal bool CyclonePairs;
            internal bool ImagePairs;
            internal bool UtopianSpread;
            internal int SafeAxis;
            internal bool[] DangerFar;
            internal bool HeavensFire;
            internal bool HeavensWestFire;
            internal int[] Tethered;
            internal int[] BoundGroup;
            internal bool TowerLightning;
            internal int TowerSide;
            internal int[] TowerCounts;
            internal int[] TowerOf;

            /// <summary>罪壤断的随机抽取在前，以下顺序固定，便于同一种子复现整段点名。</summary>
            internal static P1Plan Draw(Random random)
            {
                var plan = new P1Plan
                {
                    CyclonePairs = random.Next(2) == 0,
                    UtopianSpread = random.Next(2) == 0,
                    SafeAxis = random.Next(4),
                    DangerFar = Enumerable.Range(0, 3).Select(_ => random.Next(2) == 0).ToArray(),
                    ImagePairs = random.Next(2) == 0,
                    HeavensFire = random.Next(2) == 0,
                    Tethered = Enumerable.Range(0, 8).OrderBy(_ => random.Next()).Take(2).ToArray(),
                    TowerLightning = random.Next(2) == 0,
                    TowerSide = random.Next(2) == 0 ? 1 : -1,
                    TowerCounts = TowerPatterns[random.Next(TowerPatterns.Length)],
                    HeavensWestFire = random.Next(2) == 0
                };
                plan.BoundGroup = BoundGroups(plan.Tethered);
                plan.TowerOf = TowerAssignment(plan.TowerCounts);
                return plan;
            }

            /// <summary>三只危险分身所在的罗盘方向；安全轴两端都没有分身，其余三条轴各占一端。</summary>
            internal int[] DangerSpots()
                => Enumerable.Range(1, 3).Select((step, i) => (SafeAxis + step) % 4 + (DangerFar[i] ? 4 : 0)).ToArray();

            internal static Vector2 CyclonePre(int slot, bool pairs)
                => Compass(CycloneDirections[slot], pairs ? CyclonePairBait[slot] : CyclonePreBait[slot]);

            internal static Vector2 CycloneBait(int slot, bool pairs)
                => Compass(CycloneDirections[slot], pairs ? CyclonePairBait[slot] : CycloneSpreadBait[slot]);

            /// <summary>T、H 逆时针，DPS 顺时针；双人分摊的搭档因此在同一方向会合。</summary>
            internal static Vector2 CycloneDodge(int slot, bool pairs)
                => Compass(CycloneDirections[slot] + (slot < 4 ? -CycloneDodgeStep : CycloneDodgeStep),
                    pairs ? CyclonePairDodge : CycloneSpreadDodge[slot]);

            internal static Vector2 ImageThird(int slot) => Compass(ImageThirdDirections[slot], ImageThirdRadius[slot]);
            internal static Vector2 ImageFourth(int slot) => Compass(ImageFourthDirections[slot], ImageFourthRadius[slot]);
            internal static Vector2 UtopianStart(int slot) => Compass(UtopianAngles[slot], UtopianRadius[slot]);

            /// <summary>A 组（初始在北半圈与西半圈）去安全轴靠西的一端，B 组去另一端。</summary>
            internal Vector2 UtopianFinish(int slot)
            {
                var west = SafeAxis == 0 ? 0 : SafeAxis + 4;
                var end = UtopianGroup(slot) == 0 ? west : (west + 4) % 8;
                if (!UtopianSpread)
                    return Compass(45 * end, UtopianStackRadius[slot]);
                var (offset, radius) = UtopianSpreadSpots[slot];
                return Compass(45 * end + offset, radius);
            }

            internal float BoundLane(int slot) => BoundGroup[slot] == 0 ? BoundLaneNorth : BoundLaneSouth;
            internal Vector2 BoundStack(int slot) => BoundGroup[slot] == 0 ? BoundStackNorth : BoundStackSouth;

            internal bool FlameHalo(int index) => (index < 4) == HeavensWestFire;

            internal Vector2 OnHeavensSafeSide(Vector2 point)
                => HeavensWestFire == HeavensFire ? point : new Vector2(2 * Center.X - point.X, point.Y);

            private Vector2 OnTowerSide(Vector2 offset) => Center + new Vector2(offset.X * TowerSide, offset.Y);
            internal Vector2 Tower(int index) => OnTowerSide(TowerOffsets[index]);

            internal Vector2 TowerWaitSpot(int slot)
            {
                if (slot < 2)
                    return OnTowerSide(TowerLightning ? TankTowerLightning[slot] : TankTowerFire[slot]);
                return TowerLightning ? Tower(TowerOf[slot]) : OnTowerSide(new Vector2(TowerWait, TowerLaneY[TowerOf[slot]] - Center.Y));
            }

            internal Vector2 TowerKnockSpot(int slot)
                => OnTowerSide(slot < 2 ? new Vector2(-TowerKnock, TankTowerFire[slot].Y) : new Vector2(TowerKnock, TowerLaneY[TowerOf[slot]] - Center.Y));

            internal Vector2 TankLightningOut(int slot) => OnTowerSide(TankTowerLightningOut[slot]);

            /// <summary>塔结算时的位置：踩塔人在塔心，两 T 南北分开等爆印。</summary>
            internal Vector2 TowerSoak(int slot)
                => slot >= 2 ? Tower(TowerOf[slot]) : OnTowerSide(TowerLightning ? TankTowerLightningReturn[slot] : TankTowerFireReturn[slot]);

            internal Vector2 AfterTower(int slot) => OnTowerSide(AfterTowerOffsets[slot]);
        }

        // 塔的人数，依次为北、中、南。R2 第三把 1/2/3（#56431–56433），R2 第一把 1/4/1，R1 4/1/1（南北镜像前）；
        // 其余排列按 BossMod FRU P1Explosion 的「2-2-2、1-2-3、1-1-4」三类补齐。
        private static readonly int[][] TowerPatterns =
        {
            new[] { 2, 2, 2 }, new[] { 1, 2, 3 }, new[] { 1, 3, 2 }, new[] { 2, 1, 3 }, new[] { 2, 3, 1 }, new[] { 3, 1, 2 },
            new[] { 3, 2, 1 }, new[] { 1, 1, 4 }, new[] { 1, 4, 1 }, new[] { 4, 1, 1 }
        };

        // 固定塔：H1 北、H2 中、D4 南；机动 D1、D2、D3 的本位依次为北、中、南。三把回放的踩塔名单都符合：
        // 本位塔需要两人以上时去本位，需要三人以上时再补本位只需一人的机动。
        private static readonly int[] FixedTowerSlots = { 2, 3, 7 };
        private static readonly int[] FlexTowerSlots = { 4, 5, 6 };

        private static int[] TowerAssignment(int[] counts)
        {
            var tower = Enumerable.Repeat(-1, 8).ToArray();
            for (var i = 0; i < 3; i++)
            {
                tower[FixedTowerSlots[i]] = i;
                if (counts[i] >= 2)
                    tower[FlexTowerSlots[i]] = i;
            }
            for (var i = 0; i < 3; i++)
                if (counts[i] > 2)
                    for (var j = 0; j < 3; j++)
                        if (counts[j] == 1)
                            tower[FlexTowerSlots[j]] = i;
            return tower;
        }

        // 光轮召唤分摊：T、H 北道，DPS 南道（三把回放的两道连线都是一 T/H 一 DPS，#49373、R1 #8832、R2 第一把 #8834）。
        // 两线同组时按 BossMod FRU P1BoundOfFaith：组内序号小的连线者换组，对组序号最小的无连线者换回。
        private static int[] BoundGroups(int[] tethered)
        {
            var group = Enumerable.Range(0, 8).Select(slot => slot < 4 ? 0 : 1).ToArray();
            if (group[tethered[0]] != group[tethered[1]])
                return group;
            var from = group[tethered[0]];
            group[Math.Min(tethered[0] % 4, tethered[1] % 4) + from * 4] = 1 - from;
            group[(1 - from) * 4] = from;
            return group;
        }

        // 暴风破的点名方向（罗盘度数），四把回放一致：MT 北、ST 东、H1 西、H2 南、D1 西南、D2 东南、D3 西北、D4 东北。
        private static readonly double[] CycloneDirections = { 0, 90, 270, 180, 225, 135, 315, 45 };

        // 分散版：首段诱导半径取 R2 第三把 +14.25 秒（H2 为本人，仅有 5 秒快照，取 R2 第一把），躲避半径取 +16.35 秒。
        private static readonly float[] CycloneSpreadBait = { 7.8f, 5.8f, 14.5f, 12.2f, 6.9f, 7.0f, 15.0f, 12.3f };
        private static readonly float[] CycloneSpreadDodge = { 6.2f, 6.0f, 16.0f, 13.0f, 7.7f, 6.3f, 15.5f, 14.0f };
        // 读条前的预站半径，R2 第三把 +10.0 秒。
        private static readonly float[] CyclonePreBait = { 7.6f, 6.2f, 9.0f, 4.8f, 6.9f, 7.0f, 10.1f, 12.4f };
        // 双人版：R2 第三把幻影暴风破 +56.4 秒诱导、+58.5 秒与搭档同角度分摊（R1 同类读条半径一致）。
        private static readonly float[] CyclonePairBait = { 9.9f, 6.4f, 10.0f, 7.7f, 5.6f, 7.7f, 9.7f, 7.9f };
        private const float CyclonePairDodge = 8.6f;
        private const double CycloneDodgeStep = 22.5;

        // 幻影暴风破后段一边躲第三、四次扇形一边走向光轮召唤的南北两侧，R2 第三把 +60.55、+62.6 秒。
        private static readonly double[] ImageThirdDirections = { 0, 45, 225, 180, 225, 180, 315, 90 };
        private static readonly float[] ImageThirdRadius = { 13.7f, 7.1f, 11.0f, 10.0f, 10.4f, 12.8f, 9.7f, 9.3f };
        private static readonly double[] ImageFourthDirections = { 337.5, 22.5, 202.5, 202.5, 202.5, 202.5, 337.5, 112.5 };
        private static readonly float[] ImageFourthRadius = { 15.1f, 13.4f, 14.4f, 14.4f, 14.2f, 13.2f, 9.5f, 8.5f };

        // 乐园绝技初始八方，R2 第三把 +40.0 秒（另两把相同）：MT 北、ST 东北、D4 东、D2 东南、H2 南、D1 西南、H1 西、D3 西北。
        private static readonly int[] UtopianSpots = { 0, 1, 6, 4, 5, 3, 7, 2 };
        private static readonly float[] UtopianRadius = { 18.3f, 18.2f, 17.6f, 17.0f, 16.4f, 17.1f, 18.7f, 17.0f };
        // 实际方向偏离正八方：三把 +40.0 秒的平均罗盘角。ST 比 D3 更靠近 MT，第一道爆印的第二目标才稳定落在 ST。
        private static readonly double[] UtopianAngles = { 4, 41, 269, 180, 227, 135, 310, 96 };
        // 分摊版终点沿安全轴，R2 第三把 +49.5 秒的半径。A 组（MT、H1、D1、D3）去北、西北、西、西南中的一端。
        private static readonly float[] UtopianStackRadius = { 15.5f, 14.4f, 14.1f, 14.0f, 16.4f, 14.5f, 14.7f, 14.1f };
        // 分散版无回放样本（R2 第二把在分散前团灭），按 BossMod FRU P1UtopianSky 默认点：H 近点 13，T 远点 19，近战与远程在远点两侧 18 度。
        private static readonly (double Offset, float Radius)[] UtopianSpreadSpots =
        {
            (0, 19), (0, 19), (0, 13), (0, 13), (-18, 19), (-18, 19), (18, 19), (18, 19)
        };

        private static int UtopianGroup(int slot) => UtopianSpots[slot] == 0 || UtopianSpots[slot] >= 5 ? 0 : 1;

        // 光轮召唤：横线前的南北站位（R2 第三把 +66.0 秒；R1、R2 第一把同为 MT、ST、D3 在北）。
        private static readonly Vector2[] HeavensBandPositions =
        {
            new Vector2(104.1f, 86.5f), new Vector2(102.0f, 85.8f), new Vector2(106.2f, 113.2f), new Vector2(104.5f, 113.5f),
            new Vector2(104.1f, 115.3f), new Vector2(105.7f, 115.6f), new Vector2(102.7f, 86.0f), new Vector2(103.7f, 112.1f)
        };

        // 击退后沿斜线穿过安全侧两个小光环之间的空隙。
        private const float BoundLaneNorth = 94.4f;
        private const float BoundLaneSouth = 105.6f;
        private const float BoundWaitX = 106.5f;
        private const float BoundKnockX = 100.65f;
        private static readonly Vector2 BoundStackNorth = new Vector2(104.8f, 95.4f);
        private static readonly Vector2 BoundStackSouth = new Vector2(104.8f, 104.6f);

        // 光环在半径 15 的八方（#49224–49231），西半圈与正北为一种，东半圈与正南为另一种。
        private static readonly Vector2[] HaloPositions =
        {
            new Vector2(89.393f, 89.393f), new Vector2(85, 100), new Vector2(89.393f, 110.607f), new Vector2(100, 85),
            new Vector2(100, 115), new Vector2(110.607f, 110.607f), new Vector2(115, 100), new Vector2(110.607f, 89.393f)
        };

        // 塔位（#56431–56433，R1 #16525–16527 为西侧镜像），依次为北、中、南。
        private static readonly Vector2[] TowerOffsets = { new Vector2(13.085f, -9.194f), new Vector2(15.984f, -0.008f), new Vector2(13.085f, 9.148f) };
        // 火：踩塔人在 x≈106.5 等直线，结算后贴到 x≈101.2 吃击退；T 在对侧 x≈93.3，击退后南北分开接爆印（R2 第三把 +138～146.5 秒）。
        // 雷：踩塔人直接进塔（R1 +139.5～141 秒）；T 先在对侧 x≈106，宽线前退到 x≈114.6，结算后南北分开接爆印（R1 +146.5 秒）。
        private static readonly float[] TowerLaneY = { 92.4f, 100.2f, 107.6f };
        private const float TowerWait = 6.6f;
        private const float TowerKnock = 1.2f;
        private static readonly Vector2[] TankTowerFire = { new Vector2(-6.7f, -3.8f), new Vector2(-6.5f, 4.0f) };
        private static readonly Vector2[] TankTowerFireReturn = { new Vector2(-3.5f, -6.3f), new Vector2(-7.4f, 7.5f) };
        private static readonly Vector2[] TankTowerLightning = { new Vector2(-6.2f, -3.4f), new Vector2(-6.6f, 3.3f) };
        private static readonly Vector2[] TankTowerLightningOut = { new Vector2(-14.6f, -9.0f), new Vector2(-15.9f, 6.8f) };
        private static readonly Vector2[] TankTowerLightningReturn = { new Vector2(-1.4f, -6.6f), new Vector2(-10.5f, 8.4f) };
    }
}
