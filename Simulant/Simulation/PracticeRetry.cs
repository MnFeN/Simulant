using System;

namespace Simulant.Simulation
{
    // 仅主动加入的预设改变重开行为。其他阶段保留原来的同种子重试。
    internal interface IRerollOnRetry { }

    internal static class PracticeRetry
    {
        internal static int SelectSeed(bool reroll, bool replay, int previous)
        {
            if (!reroll || replay) return previous;
            // System.Random 在旧框架上会把 int.MaxValue 和 0 视为等效种子。
            int next;
            do
            {
                next = BitConverter.ToInt32(Guid.NewGuid().ToByteArray(), 0) & int.MaxValue;
            } while (next == int.MaxValue || next == previous % int.MaxValue);
            return next;
        }
    }
}
