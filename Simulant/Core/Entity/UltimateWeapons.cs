using Simulant.Game.FFCS.Client.Game.Character;
using System;
using System.Collections.Generic;

namespace Simulant.Core.Entity
{
    // Item sheet IDs, not model numbers. Only for the seven U6b practice bots.
    internal static class UltimateWeapons
    {
        // Job order differs across tiers. VPR/PCT were added outside the original Omega range.
        private static readonly Dictionary<Job, (uint Omega, uint Eden, bool NeedsSub)> Items =
            new Dictionary<Job, (uint, uint, bool)>
            {
                [Job.PLD] = (39164, 44721, false),
                [Job.MNK] = (39165, 44722, true),
                [Job.WAR] = (39166, 44723, false),
                [Job.DRG] = (39167, 44724, false),
                [Job.BRD] = (39168, 44725, true),
                [Job.NIN] = (39169, 44730, true),
                [Job.DRK] = (39170, 44731, false),
                [Job.MCH] = (39171, 44732, true),
                [Job.WHM] = (39172, 44726, false),
                [Job.BLM] = (39173, 44727, false),
                [Job.SMN] = (39174, 44728, false),
                [Job.SCH] = (39175, 44729, false),
                [Job.AST] = (39176, 44733, true),
                [Job.SAM] = (39177, 44734, true),
                [Job.RDM] = (39178, 44735, true),
                [Job.GNB] = (39179, 44736, false),
                [Job.DNC] = (39180, 44737, true),
                [Job.SGE] = (39181, 44739, false),
                [Job.RPR] = (39182, 44738, false),
                [Job.VPR] = (43642, 44740, true),
                [Job.PCT] = (43663, 44741, true)
            };

        internal static (ulong Main, ulong Off) Resolve(Job job, Func<uint, (ulong Main, ulong Sub)> read)
        {
            if (!Items.TryGetValue(job, out var ids)) return default;
            for (int tier = 0; tier < 2; tier++)
            {
                var weapon = read(tier == 0 ? ids.Omega : ids.Eden);
                if (weapon.Main == 0 || (ids.NeedsSub && weapon.Sub == 0)) continue;
                if (job != Job.PLD) return (weapon.Main, weapon.Sub);
                // Never mix a sword and a shield from different ultimates.
                var shield = read(tier == 0 ? 39183u : 44742u);
                if (shield.Main != 0) return (weapon.Main, shield.Main);
            }
            return default;
        }
    }
}
