using Simulant.Simulation.Timeline;

namespace Simulant.Content.U6b.Presets
{
    internal sealed partial class P2Logic
    {
        // 实测毫秒（相对 7B40）：PT 前 M/F 同拍三次，归位后 M 两次、F 五次，技能 ID 互换。
        // 与队伍输出、减伤取同一训练场次；仅复用出手时间，目标按当下各自一仇决定。
        private void ScheduleAutos(SimTimeline t, int sample)
        {
            int[] ms;
            switch (sample)
            {
                case 3:  ms = new[] { 15757,18793,21827, 62155,65188, 62155,65188,68221,71258,74287 }; break;
                case 4:  ms = new[] { 15840,18840,21841, 62238,65279, 61256,64295,67337,70380,73380 }; break;
                case 5:  ms = new[] { 15815,18850,21887, 62233,66293, 61252,64284,67315,70346,73376 }; break;
                case 8:  ms = new[] { 15768,18800,21830, 62180,65213, 62180,65213,68245,71272,74296 }; break;
                case 9:  ms = new[] { 15806,18836,21873, 63208,66231, 61202,64229,67258,70285,73311 }; break;
                case 10: ms = new[] { 15818,18847,21881, 62172,65202, 61194,64222,67247,70274,73301 }; break;
                case 12: ms = new[] { 15816,18844,21872, 62165,65196, 61141,64168,67200,70231,73263 }; break;
                case 13: ms = new[] { 15811,18841,21869, 62156,65188, 62201,65233,68261,71298,74333 }; break;
                case 14: ms = new[] { 15774,18800,21828, 63177,66210, 62107,65140,68175,71209,74242 }; break;
                case 1:
                default: ms = new[] { 15803,18839,21872, 62170,65200, 61148,64175,67203,70234,73266 }; break;
            }
            for (int i=0; i<3; i++)
                t.At(ms[i]/1000.0, () => { Swing(1,0x7BFF); Swing(0,0x7BFE); }, "双体单体平A");
            for (int i=3; i<5; i++) t.At(ms[i]/1000.0, () => Swing(1,0x7BFE), "双体单体平A");
            for (int i=5; i<ms.Length; i++) t.At(ms[i]/1000.0, () => Swing(0,0x7BFF), "双体单体平A");
        }
    }
}
