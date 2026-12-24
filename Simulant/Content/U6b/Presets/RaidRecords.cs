using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Simulant.Content.U6b.Presets
{
    // Immutable, de-identified calibration inputs. The four validation pulls are not embedded.
    internal static class RaidRecords
    {
        internal sealed class Row
        {
            internal int Ms, Source, Target, Amount, Duration, Mask;
            internal uint Id;
            internal string Kind;
        }
        internal sealed class Strike
        {
            internal int Normal, Tank, Delay;
            internal int Raw(bool tank) => tank ? (Tank > 0 ? Tank : Normal * 62 / 100) :
                (Normal > 0 ? Normal : Tank * 100 / 62);
        }
        internal static readonly int[] Samples = { 1,3,4,5,8,9,10,12,13,14 };
        internal static readonly Dictionary<int,int[]> Caps = new Dictionary<int,int[]>();
        internal static readonly Dictionary<uint,Strike> Hits = new Dictionary<uint,Strike>();
        internal static readonly Dictionary<uint,int> Mitigation = new Dictionary<uint,int>();
        internal static readonly Dictionary<uint,int> Shields = new Dictionary<uint,int>();
        private static readonly Dictionary<int,List<Row>> Pulls = new Dictionary<int,List<Row>>();
        private static readonly Dictionary<uint,int> ActionMean = new Dictionary<uint,int>();
        private static readonly int[] SlotMean = new int[8];
        private static readonly int[] AutoMean = new int[8];
        private static readonly int[] DotMean = new int[8];
        internal static IEnumerable<Row> For(int phase, int sample) => Pulls[phase*100+sample];
        private static int I(string s) => int.Parse(s, CultureInfo.InvariantCulture);
        private static uint X(string s) => uint.Parse(s,NumberStyles.HexNumber,CultureInfo.InvariantCulture);
        private static IEnumerable<string[]> Read(string table)
        {
            var stream = typeof(RaidRecords).Assembly.GetManifestResourceStream("Simulant.Practice.Raid"+table+".tsv");
            if (stream == null) throw new InvalidDataException("缺少校准表："+table);
            using (var reader = new StreamReader(stream))
            {
                string line;
                while ((line = reader.ReadLine()) != null) if (line.Length != 0) yield return line.Split('\t');
            }
        }
        private static List<Row> Pull(string[] r) => Pulls[100*I(r[0])+I(r[1])];
        static RaidRecords()
        {
            foreach (var s in Samples)
                for (int p=1;p<=2;p++) Pulls.Add(p*100+s,new List<Row>());
            foreach (var r in Read("Caps")) Caps.Add(I(r[0]),r.Skip(1).Select(I).ToArray());
            foreach (var r in Read("In")) Hits.Add(X(r[0]), new Strike { Normal=I(r[1]),Tank=I(r[2]),Delay=I(r[3]) });
            foreach (var r in Read("Damage"))
                Pull(r).Add(new Row { Ms=I(r[2]),Source=I(r[3]),Target=I(r[4]),Id=X(r[5]),Amount=I(r[6]),Kind="dmg" });
            foreach (var r in Read("Dot"))
                Pull(r).Add(new Row { Ms=I(r[2]),Source=-1,Target=I(r[3]),Amount=I(r[4]),Mask=I(r[5]),Kind="dot" });
            var masks=Read("HoT").ToLookup(r=>string.Join("/",r.Take(5)),r=>I(r[5]));
            foreach (var r in Read("Support"))
            {
                var row=new Row { Ms=I(r[2]),Source=I(r[3]),Target=I(r[4]),Kind=r[5],Id=X(r[6]),Amount=I(r[7]),Duration=I(r[8]) };
                if (row.Source<0 && row.Kind=="hot") row.Mask=masks[string.Join("/",r[0],r[1],r[2],r[4],r[7])].FirstOrDefault();
                if (row.Kind=="mit") Mitigation[row.Id]=row.Amount;
                Pull(r).Add(row);
            }
            foreach (var key in Pulls.Keys.ToArray()) Pulls[key]=Pulls[key].OrderBy(r=>r.Ms).ToList();
            var rows=Pulls.Values.SelectMany(x=>x).ToArray();
            foreach (var g in rows.Where(r=>r.Kind=="shield").GroupBy(r=>r.Id)) Shields[g.Key]=(int)g.Average(x=>x.Amount);
            var attacks=rows.Where(r=>r.Kind=="dmg" && r.Id!=0x7BFD).ToArray();
            foreach (var g in attacks.GroupBy(r=>r.Id)) ActionMean[g.Key]=(int)g.Average(x=>x.Amount);
            for (int i=0;i<8;i++)
            {
                var slot=attacks.Where(r=>r.Source==i).ToArray();
                SlotMean[i]=(int)slot.Where(x=>x.Id!=7&&x.Id!=8).Average(x=>x.Amount);
                AutoMean[i]=(int)slot.Where(x=>x.Id==7||x.Id==8).Select(x=>x.Amount).DefaultIfEmpty(ActionMean[7]).Average();
                DotMean[i]=(int)rows.Where(x=>x.Kind=="dot"&&(x.Mask&(1<<i))!=0)
                    .Select(x=>Share(x.Amount,x.Mask,1<<i)).DefaultIfEmpty(0).Average();
            }
        }
        // ACT 24:0 has no reliable split by caster. Equal shares are an approximation.
        internal static int Share(int amount,int mask,int wanted)
        {
            int count=0, included=0;
            for(int i=0;i<8;i++) if((mask&(1<<i))!=0) { count++; if((wanted&(1<<i))!=0) included++; }
            return count==0 ? 0 : amount*included/count;
        }
        internal static int Manual(int slot,uint id,uint reported,bool periodic)
        {
            if (reported==0) return 0;
            if (periodic) return DotMean[slot]>0 ? DotMean[slot] : (int)reported;
            if (id==7||id==8) return AutoMean[slot];
            // This host normally emits a 10000 display effect. Use observed mean per skill;
            // unsupported job actions use that role's mean; retain target falloff.
            int basis=ActionMean.TryGetValue(id,out var value)?value:SlotMean[slot];
            return (int)((long)basis*Math.Min(10000u,reported)/10000);
        }
    }
}
