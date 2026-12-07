using Simulant.Simulation.Geometry;
using System.Numerics;

namespace Simulant.Content.U7a.Presets
{
    internal sealed partial class AbsoluteZeroLogic
    {
        // R2 第三把，以 40259 起读 #81082 为阶段原点，回放时间为毫秒。
        private const int ReplayOrigin = 928837;
        private const int FirstBlizzard = 933921; // #81486–81493
        private const double DefeatAfterTargetable = 39.203; // #80963 → #84032
        private const int CrystalCount = 4;
        private const int FloodCast = 928837; // #81082
        private const float FloodCastTime = 39.7f;
        private const int FloodCancel = 967024; // #84031
        private const float CrystalCastTime = 3; // #81486–81493、#81575–81578
        private const float FloorHeight = -0.015f; // #81486、#81575
        private const float CrystalHitLock = 2.1f; // #81783、#81786、#81907、#82563
        private const float LightFlashLock = 1.1f; // #81941
        private const float IcecrusherLock = 4.1f; // #83935
        private const int RayTetherAt = 939880; // #82056–82059
        private const int RayHitAt = 945000; // #82563–82564
        private const int RayPuddleAt = 945631; // #82613–82614
        private const double RayExitGrace = 1; // 从残留生成起给点名者一秒离圈。
        private const int RayPuddleEnd = 957653; // #83485–83486
        private const int GaiaYellAt = 946509; // #82755
        private const int DarkUntargetableAt = 964926; // #83927–83933
        private const int GaiaStrikeAt = 965013; // #83935
        private const uint GaiaOpeningTalk = 22; // #80613，15:25.724
        private const int GaiaChannelTimeline = 7654; // #80636，15:25.818
        private const int GaiaYellVoice = 0x7D34F5; // #82756，15:46.509
        private const int GaiaStrikeVoice = 0x7D34F6; // #83936，16:05.013
        private const ushort GaiaName = 9326;
        private const ushort GaiaYell = 18313; // #82755，15:46.509
        private const ushort IceVeilInvulnerability = 775; // #80961，15:27.821
        private const ushort IceVeilResistance = 2198; // #82761，15:46.509
        private const uint Icecrusher = 40121; // #83935，16:05.013

        // 判定大小取 BossMod FRU 的 P2AbsoluteZero.cs。扇形半角 10°。
        private static readonly ActionArea StormArea = ActionArea.Circle(7);
        private static readonly ActionArea RayArea = ActionArea.Circle(4);
        private static readonly ActionArea BlizzardArea = ActionArea.Cone(50, 20);

        // R2 #80414–80426、#81575–81578，光晶按西、南、东、北排列，由近战和坦克引导。
        private static readonly (Vector2 Position, float Facing, int Slot, int Death, int Fade, int Despawn)[] LightCrystals =
        {
            (new Vector2(85, 100), 1.5708f, 4, 946253, 954307, 956054), // #82692、#83265、#83375
            (new Vector2(100, 115), -3.1416f, 5, 946473, 954538, 956458), // #82738、#83280、#83405
            (new Vector2(115, 100), -1.5708f, 1, 942776, 950837, 952440), // #82283、#83096、#83199
            (new Vector2(100, 85), 0, 0, 944116, 952165, 954048) // #82417、#83179、#83256
        };

        // R2 #80419–80422、#81486–81493，斜点由治疗和远程引导。
        private static readonly (Vector2 Position, Vector2 CastPosition, float Facing, int Slot)[] DarkCrystals =
        {
            (new Vector2(94.343f, 94.343f), new Vector2(94.316f, 94.316f), -2.3562f, 6),
            (new Vector2(94.343f, 105.657f), new Vector2(94.316f, 105.638f), -0.7854f, 2),
            (new Vector2(105.657f, 105.657f), new Vector2(105.638f, 105.638f), 0.7854f, 3),
            (new Vector2(105.657f, 94.343f), new Vector2(105.638f, 94.316f), 2.3562f, 7)
        };

        // 40258 本体读条、40262 扇形预兆和两者各自结算。R2 #81486 起，末轮 #83885。
        private static readonly (int Cast, int Cone, int Effect, int ConeEffect)[] Blizzards =
        {
            (933921, 933921, 937203, 937203),
            (939299, 939337, 942603, 942648),
            (944688, 944688, 947987, 947987),
            (950079, 950118, 953336, 953375),
            (955434, 955434, 958721, 958721),
            (960820, 960859, 964070, 964107)
        };

        // 40256 开始和结算、40255 晶体动作。第三轮东／北与第四轮因光晶倒下而取消。
        private static readonly (int Cast, int Effect, int Flash)[] Storms =
        {
            (934941, 938224, 938314), // #81575、#81907、#81941
            (938275, 941572, 941659), // #81927、#82210、#82220
            (941572, 944870, 944962), // #82202、#82546、#82561
            (944870, 0, 0) // #82541–82542
        };

        private static double ReplayAt(int timestamp) => (timestamp - ReplayOrigin) / 1000.0;

        private static Vector2 Tangent(Vector2 outward) => new Vector2(-outward.Y, outward.X);

        // R2 15:34.941、15:38.275、15:41.572，正点沿场边交换左右，原地连圈相距 7.8–10.2 格。
        private static Vector2 StormBait(int lane, int round, int firstSide)
        {
            var outward = Vector2.Normalize(LightCrystals[lane].Position - Center);
            var side = (round % 2 == 0 ? 1 : -1) * firstSide;
            return Center + outward * 16.5f + Tangent(outward) * (side * 4.8f);
        }

        // R2 #80998、#81630、#82000、#82128 等，斜点把扇形引向外侧，读条期间横移。
        private static Vector2 BlizzardBait(int lane, int round, int firstSide)
        {
            var crystal = DarkCrystals[lane].Position;
            var outward = Vector2.Normalize(crystal - Center);
            var side = (round % 2 == 0 ? 1 : -1) * firstSide;
            return crystal + outward * 2.1f + Tangent(outward) * (side * 0.85f);
        }

        private static Vector2 LightReturn(int lane)
            => Center + (LightCrystals[lane].Position - Center) * (7f / 15f);

        private Vector2 FindSafePosition(Vector2 preferred, Vector2? planned, Vector2 from)
        {
            if (CanMoveTo(preferred, from))
                return preferred;
            if (planned.HasValue && CanMoveTo(planned.Value, from))
                return planned.Value;

            var outward = Heading(preferred - Center);
            for (var radius = 1; radius <= 8; radius++)
                for (var step = 0; step < 8; step++)
                {
                    var point = preferred + radius * Direction(outward + step * System.Math.PI / 4);
                    if (Vector2.DistanceSquared(point, Center) <= 19 * 19 && CanMoveTo(point, from))
                        return point;
                }

            return from;
        }

        private bool CanMoveTo(Vector2 point, Vector2 from)
        {
            const float margin = 0.3f;
            for (var lane = 0; lane < CrystalCount; lane++)
            {
                if (_stormActive && _lightAlive[lane] &&
                    StormArea.IntersectsCircle(point, margin, _stormCenters[_stormRound, lane]))
                    return false;
                if (_blizzardActive && BlizzardArea.IntersectsCircle(point, margin, DarkCrystals[lane].CastPosition,
                    _blizzardHeadings[lane]))
                    return false;

                var ray = _rayCenters[lane];
                if (ray.HasValue && (RayArea.IntersectsCircle(point, margin, ray.Value) ||
                    !RayArea.IntersectsCircle(from, margin, ray.Value) && CrossesRayPuddle(from, point, ray.Value, margin)))
                    return false;
            }

            return true;
        }

        private static bool CrossesRayPuddle(Vector2 from, Vector2 to, Vector2 ray, float margin)
        {
            var path = to - from;
            var along = Vector2.Dot(ray - from, path);
            var lengthSquared = path.LengthSquared();
            return along > 0 && along < lengthSquared &&
                RayArea.IntersectsCircle(from + path * (along / lengthSquared), margin, ray);
        }
    }
}
