using Simulant.Simulation.Geometry;
using System;
using System.Numerics;

namespace Simulant.Content.U6b.Presets
{
    // Save the cast pose once: never recover an axis from a helper that was moved in the same tick.
    internal readonly struct OmegaAoe
    {
        internal const float LegWidth=36, LegLength=80, ArenaRadius=20;
        internal readonly uint Action;
        internal readonly Vector2 Origin;
        internal readonly float Heading;
        private readonly ActionArea _area;

        private OmegaAoe(uint action,Vector2 origin,float heading,ActionArea area)
        {
            Action=action;
            Origin=origin;
            Heading=heading;
            _area=area;
        }
        internal bool Contains(Vector2 point) => _area.Contains(point,Origin,Heading);

        internal static OmegaAoe Male(Vector2 p,float heading,bool shield) => shield
            ? new OmegaAoe(0x7B25,p,heading,ActionArea.Donut(10,40))
            : new OmegaAoe(0x7B26,p,heading,ActionArea.Circle(10));
        internal static OmegaAoe Ice(Vector2 p,float heading)
            => new OmegaAoe(0x7B2D,p,heading,ActionArea.Cross(100,10));

        // Each 36 x 80 rectangle starts 40m behind F, leaving 4m per side of her axis safe.
        // P5 geometry reference: awgil/ffxiv_bossmod 1391bc42, TOP/P5Omega.cs.
        internal static OmegaAoe Leg(Vector2 p,float heading,bool first)
        {
            var forward=new Vector2((float)Math.Sin(heading),(float)Math.Cos(heading));
            var side=new Vector2(forward.Y,-forward.X);
            var origin=p-forward*(LegLength/2)+side*((first?1:-1)*(LegWidth/2+4));
            return new OmegaAoe(first?0x7B2Bu:0x7B2Cu,origin,heading,ActionArea.Rectangle(LegLength,LegWidth));
        }

        // 7B9C 先东西、7B9B 先南北；第二轮换轴。每个 7B79 为 120°。
        internal static OmegaAoe Spread(Vector2 origin,bool eastWest,int index)
        {
            float heading=(float)(eastWest ? (index==0?1:-1)*Math.PI/2 : index*Math.PI);
            return new OmegaAoe(0x7B79,origin,heading,ActionArea.Cone(ArenaRadius,120));
        }
    }
}
