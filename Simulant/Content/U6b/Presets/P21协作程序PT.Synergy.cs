using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.EntityDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P21协作程序PT
    {
        private SimActor _femaleClone;
        private SimActor _maleClone;
        private readonly SimActor[] _men = new SimActor[4];
        private int _eyeDir8;
        private int _maleDir8;
        private int _femaleDirN8;
        private uint EyeSlot => (uint)(1 + (8 - _eyeDir8) % 8);

        private void SpawnSynergyClones()
        {
            var manager = Scene.EntityManager;
            manager.SpawnNetworkBNpc(Npcs.欧米茄F分身_P2.At(Center, πf), actor => _femaleClone = actor);
            manager.SpawnNetworkBNpc(Npcs.欧米茄M分身_P2.At(Center, πf), actor => _maleClone = actor);
            for (var i = 0; i < _men.Length; i++)
            {
                var index = i;
                manager.SpawnNetworkBNpc(Npcs.欧米茄M分身_P2.At(Center, πf), actor => _men[index] = actor);
            }
        }

        private void StartSynergy()
        {
            HideTwin(Scene.OmegaM2F);
            HideTwin(Scene.OmegaF2M);
            Scene.PlayMapEffect(EyeSlot, 2);
            var eye = Center + PolarDir(45, _eyeDir8, 8);
            Scene.OpticalUnit.ActorSetPos(new Vector3(eye, 0), (float)(_eyeDir8 + 4).Dir8ToRad());
            LinkSynergyPairs();
        }

        private void HideTwins()
        {
            Scene.OmegaF2M.PlayTimeline(7737);
            Scene.OmegaM2F.PlayTimeline(7737);
        }

        /// <summary>本体一只在场中，另一只在八方之一。首对分身在偏八方相对，其余四只在本体 M 两侧各偏 45° 和 135°。</summary>
        private void PlaceSynergyClones()
        {
            var male = Center + PolarDir(13, _maleDir8, 8);
            Scene.OmegaF2M.ActorSetPos(new Vector3(male, 0), (float)(_maleDir8 + 4).Dir8ToRad());
            Scene.OmegaM2F.ActorSetPos(new Vector3(Center, 0), 0);

            var offset = PolarDir(10, _femaleDirN8, -8);
            _femaleClone.ActorSetPos(new Vector3(Center + offset, 0), (float)(_femaleDirN8 + 4).DirN8ToRad());
            _maleClone.ActorSetPos(new Vector3(Center - offset, 0), (float)_femaleDirN8.DirN8ToRad());
            if (Sword)
                OmegaMF.DrawWeapon(_femaleClone);
            if (Shield)
                OmegaMF.DrawWeapon(_maleClone);

            for (var i = 0; i < _men.Length; i++)
            {
                var dir8 = _maleDir8 + 1 + 2 * i;
                _men[i].ActorSetPos(new Vector3(Center + PolarDir(13, dir8, 8), 0), (float)(dir8 + 4).Dir8ToRad());
            }
        }

        private void RevealSynergyClones()
        {
            Scene.OmegaF2M.PlayTimeline(7747);
            Scene.OmegaM2F.PlayTimeline(7747);
            _femaleClone.PlayTimeline(7747);
            _maleClone.PlayTimeline(7747);
            DodgeSynergyClones();
        }

        private void CastSynergyClones()
        {
            OmegaMF.WeaponCastF(this, _femaleClone, Sword, "协作程序 PT／");
            OmegaMF.WeaponCastM(this, _maleClone, Shield, "协作程序 PT／");
        }

        private void HideSynergyClones()
        {
            _femaleClone.PlayTimeline(7737);
            _maleClone.PlayTimeline(7737);
            _femaleClone.Despawn(2.35);
            _maleClone.Despawn(2.35);
        }

        private void RevealMen()
        {
            foreach (var actor in _men)
                actor.PlayTimeline(7747);
        }

        private void CastFiveSlashes()
        {
            OmegaMF.WeaponCastM(this, Scene.OmegaF2M, false, "聚光灯／本体");
            for (var i = 0; i < _men.Length; i++)
                OmegaMF.WeaponCastM(this, _men[i], false, $"聚光灯／分身 {i + 1}");
        }

        private void HideMen()
        {
            foreach (var actor in _men)
            {
                actor.PlayTimeline(7737);
                actor.Despawn(2.35);
            }
        }

        /// <summary>两具本体先各自液化，再交换形态。场中原 M 变 F 击退，场边原 F 变 M 放剑击。</summary>
        private void BuildTwinTransformation(SimTimeline timeline)
        {
            var m2f = Scene.OmegaM2F;
            var f2m = Scene.OmegaF2M;
            timeline.At(12.65, () => m2f.Execute(Actions.变形M2F), "场中变形 F");
            timeline.At(12.65, () => f2m.Execute(Actions.变形F2M), "场边变形 M");
            timeline.At(13.65, () => Scene.NextDummy(Center).Execute(Actions.变形演出1), "场中液化特效");
            timeline.At(13.75, () => OmegaMF.Liquid(m2f, true), "场中液化");
            timeline.At(14.1, () => Scene.NextDummy(f2m.Pos, f2m.Heading).Execute(Actions.变形演出3), "场边液化特效");
            timeline.At(14.3, () => OmegaMF.Liquid(f2m, false), "场边液化");
            timeline.At(14.75, () => m2f.Execute(Actions.变形演出2), "场中液态动作");
            timeline.At(14.75, () => f2m.Execute(Actions.变形演出5), "场边液态动作");
            timeline.At(15.25, () => m2f.SetModelState(11), "场中液态待机");
            timeline.At(15.45, () => f2m.SetModelState(11), "场边液态待机");
            timeline.At(18.85, () => f2m.Execute(Actions.液态变形F2M), "液态转为欧米茄 M");
            timeline.At(18.85, () => m2f.Execute(Actions.液态变形M2F), "液态转为欧米茄 F");
            timeline.At(22, () => Scene.NextDummy(f2m.Pos, f2m.Heading).Execute(Actions.变形演出1), "场边变形特效");
            timeline.At(22.15, () => OmegaMF.Restore(f2m, true), "切换 M 形态");
            timeline.At(22.4, () => Scene.NextDummy(Center).Execute(Actions.变形演出3), "场中变形特效");
            timeline.At(22.55, () => OmegaMF.Restore(m2f, false), "切换 F 形态");
            timeline.At(22.95, () => f2m.Execute(Actions.变形演出6), "场边变形动作");
            timeline.At(22.95, () => m2f.Execute(Actions.变形演出4), "场中变形动作");
            timeline.At(23.55, () => m2f.SetModelState(11), "场中 F 待机");
            timeline.At(23.75, () => f2m.SetModelState(11), "场边 M 待机");
        }
    }
}
