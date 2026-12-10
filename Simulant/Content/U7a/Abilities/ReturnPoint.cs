using Simulant.Simulation.Runtime;
using System.Numerics;

namespace Simulant.Content.U7a.Abilities
{
    internal readonly struct ReturnPoint
    {
        private readonly Vector3 _position;
        internal Vector2 GroundPosition => new Vector2(_position.X, _position.Y);

        internal ReturnPoint(SimActor member) => _position = member.JudgementPosition3D;

        // 回返点用 ActorControlSelf 0xB7 在指定坐标播放特效。
        internal void ShowTo(SimActor self) => self.Entity.PlayPositionVfx(1013, _position);

        // 回返保留传送当下的面向，0xF1 让客户端在 return_warp 动画中完成位移。
        internal void Return(SimActor member) => member.Entity.WarpWithAnimation(_position, member.Heading, 8488);
    }
}
