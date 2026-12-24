using System;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    /// <summary>
    /// 一运无客户端依赖的分工、坐标及实测时间。规范坐标以光头北、蟑螂南、眼西为基准。
    /// 游戏坐标 X 向东、Y 向南。EyeQuarter 将整套规范坐标一起旋转，眼睛作为玩家的 12 点。
    /// </summary>
    internal sealed class DeltaPlan
    {
        internal static readonly Vector2 Center = new Vector2(100, 100);
        internal const double DeltaAt = 22.842;
        internal const double EndAt = 81.883;
        internal const double SmellAt = 8.063;
        internal const double ActiveAt = 26.058;
        internal const double FistSpawnAt = 15.764;
        internal const double FistLockAt = 28.199;
        internal const double FistHitAt = 31.184;
        internal const double ArmCastAt = 33.544;
        internal const double ArmFirstAt = 36.039;
        internal const double TvStartAt = 28.376;
        internal const double TvHitAt = 38.534;
        internal const double ShieldHitAt = 33.678;
        internal const double StackHitAt = 38.801;
        internal const double SwivelAt = 41.472;
        internal const double SwivelHitAt = 51.451;
        internal const double WorldAt = 52.120;
        internal const double FinalSolarAt = 65.261;

        // 座位 0..3 为攻击1..4；4 为锁链1/远世界；6 为锁链2/近世界。
        // 5、7 是相应蓝线的禁止1/2搭档。座位和职能相互独立。
        internal readonly int[] SeatToSlot = new int[8];
        internal readonly int[] SlotToSeat = new int[8];
        internal readonly bool[] BlueFist = new bool[8];
        internal readonly bool[] ClockwiseArm = new bool[6];
        internal readonly int[] PairA = { 0, 2, 4, 6 };
        internal readonly int[] PairB = { 1, 3, 5, 7 };
        internal int EyeQuarter;
        internal uint EyeMapSlot => (uint)(1 + EyeQuarter * 2);
        internal static readonly double[] ArmTimes = { ArmFirstAt, 36.663, 37.242, 37.821, 38.401, 38.980 };
        internal static readonly double[] WorldTimes = { WorldAt, 53.143, 54.123 };
        // 近/远阈值是训练近似值，不能由事件采样推回精确服务端距离。
        internal static bool InBreakRange(int pair, float distance) => pair<2 ? distance < 12 : distance > 10;
        internal static bool InSwivel(Vector2 local, bool safeWest)
        {
            // 以蟑螂为扇心，朝侧面覆盖210度，故边界向安全侧偏15度。
            float towardDanger = safeWest ? local.X : -local.X;
            return towardDanger >= -Math.Tan(Math.PI / 12) * (20 - local.Y);
        }
        internal bool SafeWest;
        internal bool BossTvWest;
        internal bool PlayerTvLeft;
        internal bool SwapGreen;
        internal bool SwapBlue;
        internal int ShieldSeat = -1;
        internal int TvSeat;

        internal static readonly Vector2[] Initial =
        {
            new Vector2(-9.5f, 8), new Vector2(9.5f, 8),
            new Vector2(-9.5f, 12), new Vector2(9.5f, 12),
            new Vector2(-10, -10), new Vector2(10, -10),
            new Vector2(-3, -13), new Vector2(3, -13),
        };
        internal static readonly Vector2[] Arms =
        {
            new Vector2(-10, -17.3205f), new Vector2(10, -17.3205f),
            new Vector2(-20, 0), new Vector2(20, 0),
            new Vector2(-10, 17.3205f), new Vector2(10, 17.3205f),
        };
        internal static readonly uint[] ArmBases = { 15718, 15719, 15719, 15719, 15718, 15718 };
        internal static readonly uint[] ArmNames = { 7637, 7638, 7638, 7638, 7637, 7637 };
        // 顺序对应实际六臂，009C 每发 heading -20°，009D 每发 +20°。
        // 11/2 22:00：9C、9C、9D、9D、9D、9C；其他场次旋向不同。

        internal DeltaPlan(Random random, int eyeQuarter = -1, int self = 0, int focus = -1)
        {
            EyeQuarter = eyeQuarter < 0 ? random.Next(4) : eyeQuarter;
            SafeWest = random.Next(2) == 0;
            BossTvWest = random.Next(2) == 0;
            PlayerTvLeft = random.Next(2) == 0;
            TvSeat = 4 + random.Next(4);
            for (var i = 0; i < 8; i++) SeatToSlot[i] = i;
            for (var i = 7; i > 0; i--)
            {
                var j = random.Next(i + 1);
                var value = SeatToSlot[i]; SeatToSlot[i] = SeatToSlot[j]; SeatToSlot[j] = value;
            }
            if (focus >= 0 && focus < 8)
            {
                var other = Array.IndexOf(SeatToSlot, self);
                SeatToSlot[other] = SeatToSlot[focus]; SeatToSlot[focus] = self;
            }
            for (var i = 0; i < 8; i++) SlotToSeat[SeatToSlot[i]] = i;
            // 每半场独立抽取2蓝2黄。若相邻同色，必然两侧均同色，只需外组交换。
            for (int start=0;start<=4;start+=4)
            {
                var first = random.Next(4); var second = random.Next(3);
                if (second >= first) second++;
                BlueFist[start+first] = BlueFist[start+second] = true;
            }
            SwapGreen = BlueFist[0] == BlueFist[2];
            SwapBlue = BlueFist[4] == BlueFist[6];
            for (var i = 0; i < 6; i++) ClockwiseArm[i] = random.Next(2) == 0;
        }

        internal Vector2 World(Vector2 offset)
        {
            var a = (EyeQuarter + 1) * Math.PI / 2;
            return Center + new Vector2((float)(offset.X * Math.Cos(a) - offset.Y * Math.Sin(a)),
                (float)(offset.X * Math.Sin(a) + offset.Y * Math.Cos(a)));
        }
        internal Vector2 Local(Vector2 position)
        {
            var p = position - Center;
            var a = -(EyeQuarter + 1) * Math.PI / 2;
            return new Vector2((float)(p.X * Math.Cos(a) - p.Y * Math.Sin(a)),
                (float)(p.X * Math.Sin(a) + p.Y * Math.Cos(a)));
        }
        internal float Heading(double canonicalHeading)
            => Normalize((float)(canonicalHeading - (EyeQuarter + 1) * Math.PI / 2));
        internal static float Aim(Vector2 from, Vector2 to)
            => (float)Math.Atan2(to.X - from.X, to.Y - from.Y);
        internal static float Normalize(float angle) => (float)Math.IEEERemainder(angle, 2 * Math.PI);
        internal int Slot(int seat) => SeatToSlot[seat];
        internal int Seat(int slot) => SlotToSeat[slot];
        internal int Side(int seat)
        {
            if (seat < 2) return seat == 0 ? -1 : 1;
            if (seat < 4) return ((seat == 2) ^ SwapGreen) ? -1 : 1;
            if (seat < 6) return seat == 4 ? -1 : 1;
            return ((seat == 6) ^ SwapBlue) ? -1 : 1;
        }
        internal Vector2 FistMeet(int seat)
            => seat < 4 ? new Vector2(Side(seat) * 9.5f, 10) : new Vector2(Side(seat) * 3.2f, -10);
        internal int ArmIndex(int seat)
        {
            if (seat < 2) return Side(seat) < 0 ? 2 : 3;
            if (seat < 4) return Side(seat) < 0 ? 4 : 5;
            if (seat >= 6) return Side(seat) < 0 ? 0 : 1;
            return -1;
        }
        internal Vector2 ArmBait(int arm)
        {
            var radial = Vector2.Normalize(Arms[arm]);
            var clockwise = new Vector2(-radial.Y, radial.X);
            // 面向场外：橙色左、蓝色右。留在边界内侧，避开电网。
            return radial * 18.4f + clockwise * (ClockwiseArm[arm] ? 2.8f : -2.8f);
        }
        internal Vector2 TvPosition(int seat)
        {
            if (seat == ShieldSeat) return new Vector2((BossTvWest ? 1f : -1f) * (seat == TvSeat ? 7.5f : 1.0f), -13);
            if (seat < 2) return new Vector2(Side(seat) * 13.8f, 0);
            if (seat < 4) return new Vector2(Side(seat) * 9.5f, 10);
            var safeSign = BossTvWest ? 1f : -1f;
            if (seat == TvSeat) return new Vector2(safeSign * 5.5f, -1.5f);
            return new Vector2(safeSign * 3.3f, seat == 4 || seat == 6 ? 0.35f : -0.35f);
        }
        internal Vector2 OnePass(int seat)
        {
            // 11/2 22:00 场的实测几何，攻3/4按莫灵喵文字版内外优先级整理。
            // 西安全时：远世界→攻击1→攻击2；近世界→攻击3→攻击4。
            Vector2 p;
            switch (seat)
            {
                case 0: p = new Vector2(-2.5f, 18.3f); break;
                case 1: p = new Vector2(-10.6f, -16.1f); break;
                case 2: p = new Vector2(-8.3f, 9.4f); break;
                case 3: p = new Vector2(-12.8f, 14); break;
                case 4: p = new Vector2(-19.1f, 0); break;
                case 6: p = new Vector2(-6.6f, -0.9f); break;
                default: p = new Vector2(-15.0f, -11.6f); break;
            }
            if (!SafeWest) p.X = -p.X;
            return p;
        }
        internal float TvFace()
        {
            var desiredShot = BossTvWest ? (float)(Math.PI / 2) : (float)(-Math.PI / 2);
            // D7D 左侧发射；D7C 右侧发射。heading 正方向朝东，左右偏转正负相反。
            return Normalize(desiredShot - (PlayerTvLeft ? (float)(Math.PI / 2) : (float)(-Math.PI / 2)));
        }
        internal static string PassHint(int seat)
        {
            switch(seat)
            {
                case 0: return "贴蟑螂脚下，稍偏安全侧，等远世界第一跳";
                case 1: return "到对面安全侧场边，黄区出现再微调，等远世界第二跳";
                case 2: return "和攻击4消线后留在靠蟑螂的安全斜点，接近世界第一跳";
                case 3: return "和攻击3消线后沿同一斜点延长线到场边，接近世界第二跳";
                case 4: return "沿锁链2向安全正点延伸到场边，自己是远世界起点";
                case 6: return "站在攻1、攻2连线中点附近，自己是近世界起点";
                default: return "去远离蟑螂的安全侧斜点，和另一禁止标记贴边重合，不吃传递";
            }
        }
        internal static string Label(int seat)
        {
            if (seat < 4) return "攻击" + (seat + 1) + (seat < 2 ? "（绿线内侧）" : "（绿线外侧）");
            if (seat == 4) return "锁链1（蓝线内侧，远世界）";
            if (seat == 6) return "锁链2（蓝线外侧，近世界）";
            return seat == 5 ? "禁止1（蓝线内侧）" : "禁止2（蓝线外侧）";
        }
    }
}
