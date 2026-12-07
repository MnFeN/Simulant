namespace Simulant.Simulation.Runtime
{
    /// <summary>一次模拟最先确定的结束原因。</summary>
    internal enum SimSessionResult
    {
        Cleared = 1,
        Wipe,
        Stopped,
        ZoneChanged,
        Error
    }
}
