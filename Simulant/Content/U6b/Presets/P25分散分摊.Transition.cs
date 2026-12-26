using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Game;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Numerics;
using static Simulant.Content.U6b.Scene;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P25分散分摊
    {
        /// <summary>F 液化，双子回中合体。P3 在首轮波动炮前生成，六手结束后才可选中。</summary>
        private void BuildTransition(SimTimeline timeline)
        {
            var male = Scene.OmegaF2M;
            var female = Scene.OmegaM2F;
            timeline.At(1.5, () => Scene.NextDummy(female.Pos).Execute(Actions.变形演出3), "F 液化特效");
            timeline.At(1.7, () => OmegaMF.Liquid(female, false), "F 液化");
            timeline.At(2.1, () => female.Execute(Actions.变形演出5), "F 液化动作");
            timeline.At(2.7, () => female.SetModelState(11), "F 液态待机");
            timeline.At(6.3, () => Scene.EntityManager.BattleTalk(7666, 35805, 5000), "双子合体对白");
            timeline.At(6.4, Scene.SpawnP3Omega, "生成不可选中的欧米茄");
            timeline.At(9.3, () => Scene.PlayMapEffect(1, 0x20), "光学单元收束");
            timeline.At(9.35, () => male.ExecuteAt(Actions.双子合体M, new Vector3(Center, 0), hits: Array.Empty<SimActor>()), "M 回中");
            timeline.At(9.35, () => female.ExecuteAt(Actions.双子合体F, new Vector3(Center, 0), hits: new[] { female }), "F 回中");
            timeline.At(10, () => female.ActorMove(new Vector3(Center, 0), 0, 0), "F 落地");
            timeline.At(10.4, () => FadeTwin(male), "M 消失");
            timeline.At(12.3, ChangeMusic, "切换 P3 音乐");
            timeline.At(12.4, () => female.Execute(Actions.双子融合), "双子融合");
            timeline.At(13.05, () => female.SetModelState(27), "切换融合形态");
            timeline.At(15.45, () => Scene.OmegaP34.Execute(Actions.欧米茄登场), "欧米茄登场");
            timeline.At(15.45, () => FadeTwin(female), "F 消失");
            timeline.At(18.35, ChangeArena, "切换 P3 场地");
            timeline.At(20.4, () => Scene.PlayMapEffect(1, 0x400, 4), "光学单元消失");
            timeline.At(21.4, () => SetWeather(Scene.P3.Weather, 0.1f), "P3 天气");
            timeline.At(26.45, () => Scene.EntityManager.BattleTalk(7636, 35808, 6000), "欧米茄对白");
        }

        private static void FadeTwin(SimActor actor)
        {
            actor.ActorControl(ActorControlCategory.ActorVisualControl, actor.Id, 1, 0, 100);
            actor.Despawn(2);
        }

        private void ChangeMusic()
        {
            SetBgm(Scene.P3.BGM);
            Scene.EntityManager.LogDirector(DirectorCommand.SetBaseBgm, Scene.P3.BGM);
            Scene.EntityManager.BattleTalk(7666, 35806, 5000);
        }

        private void ChangeArena()
        {
            Scene.PlayMapEffect(0x0B, 2, 4);
            Scene.PlayMapEffect(0x0A, 8);
            Scene.EntityManager.BattleTalk(7666, 35807, 5000);
        }
    }
}
