using System;

namespace Simulant.Game.FFCS.Client.Game.Gauge
{
    // 原生 SummonerGauge.AetherFlags 字段的位标志，底层类型为 byte。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Gauge/JobGaugeEnums.cs
    [Flags]
    internal enum AetherFlags : byte
    {
        None = 0,
        Aetherflow1 = 1 << 0,
        Aetherflow2 = 1 << 1,
        Aetherflow = Aetherflow1 | Aetherflow2,
        PhoenixPrimed = 1 << 2,
        SolarBahamutFirstPrimed = 1 << 3,
        SolarBahamutSecondPrimed = PhoenixPrimed | SolarBahamutFirstPrimed,
        IfritReady = 1 << 5,
        TitanReady = 1 << 6,
        GarudaReady = 1 << 7
    }
}
