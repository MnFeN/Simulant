using System;
using System.Numerics;
using static Simulant.Content.U6b.Presets.OmegaStance;

namespace Simulant.Content.U6b.Presets
{
    internal enum OmegaStance { LegSword, LegShield, IceSword, IceShield }

    // 一对对角分身。顺序、外观、读条、判定和集合点都由同一次抽取决定。
    internal readonly struct OmegaPair
    {
        internal readonly Vector2 Female, Male, Rally;
        internal readonly bool Leg, Shield, FanEW;
        internal readonly string Destination;
        internal uint FemaleAction => Leg ? 0x7B2Au : 0x7B2Du;
        internal uint MaleAction => Shield ? 0x7B25u : 0x7B26u;

        // axis 指向 F 所在的安全正点，side 指向 F 所在的扩散轴一侧。
        private OmegaPair(OmegaStance stance,Vector2 axis,Vector2 side)
        {
            Leg=stance==LegSword || stance==LegShield;
            Shield=stance==LegShield || stance==IceShield;
            FanEW=axis.Y!=0;
            var diagonal=(axis+side)*7.07f;
            Female=OmegaPlan.Center+diagonal;
            Male=OmegaPlan.Center-diagonal;
            // 剑击远离 M，盾环靠 M；腿刀走近点，冰封走远点并偏离十字。
            // 37/38 落位样本取整，保留距离和扇形余量；不参与技能碰撞判定。
            var toward=Shield ? -axis : axis;
            var offset=Leg ? toward*3.6f : Shield ? toward*7.7f+side*1.5f : toward*7.2f-side*2.3f;
            Rally=OmegaPlan.Center+offset;
            Destination=(toward.X>0 ? "B东" : toward.X<0 ? "D西" : toward.Y>0 ? "C南" : "A北")
                +(Leg ? "近" : "远偏"+(FanEW ? (offset.X>0 ? "东" : "西") : (offset.Y>0 ? "南" : "北")));
        }

        // 28 次完整 8015：以首轮扩散轴归一化，保留实测两轮姿态与 F 换边关系。
        // 去重后等权练习，整体旋转/镜像；不假设四个模型能各自独立抽签。
        private static readonly (OmegaStance first,OmegaStance second,bool flipAxis)[] Patterns = {
            (LegSword, LegShield,false), (LegSword, IceSword,false), (LegSword, IceSword,true),
            (LegSword, IceShield,false), (LegSword, IceShield,true),
            (LegShield,LegSword,false), (LegShield,IceSword,false), (LegShield,IceSword,true),
            (LegShield,IceShield,true),
            (IceSword, LegSword,false), (IceSword, LegShield,false), (IceSword, LegShield,true),
            (IceSword, IceShield,false), (IceSword, IceShield,true),
            (IceShield,LegSword,false), (IceShield,LegSword,true), (IceShield,LegShield,true)
        };
        internal static OmegaPair[] Draw(Random rng)
        {
            var pattern=Patterns[rng.Next(Patterns.Length)];
            var x=rng.Next(2)==0 ? Vector2.UnitX : -Vector2.UnitX;
            var y=rng.Next(2)==0 ? Vector2.UnitY : -Vector2.UnitY;
            bool eastWest=rng.Next(2)==0;
            var axis=eastWest ? y : x;
            var side=eastWest ? x : y;
            // 次轮扩散转 90°，F 只翻一轴，M 在对角，四个斜点不重叠。
            return new[]{new OmegaPair(pattern.first,axis,side),
                new OmegaPair(pattern.second,pattern.flipAxis ? side : -side,pattern.flipAxis ? -axis : axis)};
        }
    }
}
