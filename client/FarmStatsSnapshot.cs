using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace FarmChunkClient
{
    // Decoder for the existing 0.2.0 text payload. No server update or protocol change.
    internal sealed class FarmStatsSnapshot
    {
        internal int Active, Limit, Waiting, Players;
        internal readonly List<Farm> Farms = new List<Farm>();
        internal sealed class Entry
        {
            internal string Name;
            internal int Count;
        }
        internal sealed class Farm
        {
            internal string Sector, Mode, Loaded, Name="";
            internal int X,Z;
            internal int Objects, Owned, Instances, Nests, Geysers, MoreCreatures, MoreItems;
            internal readonly List<Entry> Creatures = new List<Entry>();
            internal readonly List<Entry> Items = new List<Entry>();
        }
        private static readonly Regex Header=new Regex(@"^Active zones: (\d+) / (\d+)\s+Waiting: (\d+)$");
        private static readonly Regex Online=new Regex(@"^Players online: (\d+)$");
        private static readonly Regex Sector=new Regex(@"^Sector (-?\d+,\s*-?\d+)\s+\[([^\]]+)\]$");
        private static readonly Regex Loaded=new Regex(@"^Zone loaded: (yes|pending) \| Objects: (\d+)$");
        private static readonly Regex Owners=new Regex(@"^Server-owned: (\d+) \| Instantiated: (\d+)$");
        private static readonly Regex Spawners=new Regex(@"^Spawners present: (\d+) nests, (\d+) geysers$");
        private static readonly Regex More=new Regex(@"\s+\(\+(\d+) types\)$");
        private static readonly Regex Count=new Regex(@"^(.+) (\d+)$");
        private static int Num(Match m,int i)=>int.Parse(m.Groups[i].Value,CultureInfo.InvariantCulture);
        private static Match Require(Regex pattern,string line)
        {
            var m=pattern.Match(line);
            if(!m.Success) throw new FormatException("Unexpected statistics format.");
            return m;
        }
        private static int Entries(string line,string prefix,List<Entry> target)
        {
            if(!line.StartsWith(prefix,StringComparison.Ordinal)) throw new FormatException("Unexpected section.");
            string value=line.Substring(prefix.Length);
            if(value=="none") return 0;
            var more=More.Match(value);
            int hidden=0;
            if(more.Success) { hidden=Num(more,1);value=value.Substring(0,more.Index); }
            foreach(string part in value.Split(new[]{", "},StringSplitOptions.None))
            {
                var m=Require(Count,part);
                target.Add(new Entry{Name=m.Groups[1].Value,Count=Num(m,2)});
            }
            return hidden;
        }
        internal void ApplyNames(string names)
        {
            if(string.IsNullOrEmpty(names)||names.Length>16000) return;
            foreach(var line in names.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries))
            {
                var parts=line.Split('\t');
                if(parts.Length!=2) continue;
                try
                {
                    var name=System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(parts[1]));
                    if(name.Length>64) continue;
                    name=new string(name.Select(c=>char.IsControl(c)||c=='<'||c=='>'?' ':c).ToArray()).Trim();
                    foreach(var farm in Farms)
                        if(parts[0]==farm.X+","+farm.Z) farm.Name=name;
                }
                catch(FormatException) { }
            }
        }
        internal static bool TryParse(string body,out FarmStatsSnapshot result)
        {
            result=null;
            try
            {
                if(string.IsNullOrEmpty(body)) return false;
                var lines=body.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim()).Where(x=>x.Length>0).ToArray();
                if(lines.Length<2 || (lines.Length-2)%6!=0) return false;
                var head=Require(Header,lines[0]);
                var data=new FarmStatsSnapshot{Active=Num(head,1),Limit=Num(head,2),Waiting=Num(head,3),Players=Num(Require(Online,lines[1]),1)};
                if(data.Active!=(lines.Length-2)/6 || data.Active>16) return false;
                for(int i=2;i<lines.Length;i+=6)
                {
                    var sector=Require(Sector,lines[i]);var loaded=Require(Loaded,lines[i+1]);
                    var owners=Require(Owners,lines[i+2]);var spawns=Require(Spawners,lines[i+4]);
                    var coords=sector.Groups[1].Value.Split(',');
                    var f=new Farm{X=int.Parse(coords[0],CultureInfo.InvariantCulture),Z=int.Parse(coords[1],CultureInfo.InvariantCulture),Sector=sector.Groups[1].Value,Mode=sector.Groups[2].Value,Loaded=loaded.Groups[1].Value,
                        Objects=Num(loaded,2),Owned=Num(owners,1),Instances=Num(owners,2),Nests=Num(spawns,1),Geysers=Num(spawns,2)};
                    f.MoreCreatures=Entries(lines[i+3],"Creatures: ",f.Creatures);
                    f.MoreItems=Entries(lines[i+5],"Ground item units: ",f.Items);
                    data.Farms.Add(f);
                }
                result=data;return true;
            }
            catch(FormatException) { return false; }
            catch(OverflowException) { return false; }
        }
    }
}
