using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using FarmChunk.Shared;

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
        internal sealed class TamingEntry
        {
            internal string Name;
            internal int Percent, Count;
        }
        internal sealed class ProductionEntry
        {
            internal string Name;
            internal ProductionStatus Status;
            internal int Count;
            internal long? Queue, Output;
            internal double? Fuel;
            internal int? Min, Max;
        }
        internal sealed class Farm
        {
            internal string Sector, Mode, Loaded, Name="";
            internal int X,Z;
            internal int Objects, Owned, Instances, Nests, Geysers, MoreCreatures, MoreItems;
            internal readonly List<Entry> Creatures = new List<Entry>();
            internal readonly List<Entry> Items = new List<Entry>();
            internal bool HasProductionData;
            internal long MoreProduction;
            internal readonly List<ProductionEntry> Production = new List<ProductionEntry>();
            internal bool HasMode(string mode)=>Mode.Split(',').Any(m=>m.Trim().Equals(mode,StringComparison.OrdinalIgnoreCase));
            internal bool HasTamingData;
            internal long MoreTaming;
            internal readonly List<TamingEntry> Taming = new List<TamingEntry>();
        }
        // Equality of the complete decoded view, including the optional
        // extensions. A new RPC response is not by itself a reason to rebuild UI.
        internal static bool SameContent(FarmStatsSnapshot a,FarmStatsSnapshot b)=>Compare(a,b,false);
        internal static bool SameLayout(FarmStatsSnapshot a,FarmStatsSnapshot b)=>a!=null&&b!=null&&Compare(a,b,true);
        private static bool Compare(FarmStatsSnapshot a,FarmStatsSnapshot b,bool ignorePercent)
        {
            if(ReferenceEquals(a,b))return true;
            if(a==null||b==null||a.Active!=b.Active||a.Limit!=b.Limit||a.Waiting!=b.Waiting||
                a.Players!=b.Players||a.Farms.Count!=b.Farms.Count)return false;
            for(int i=0;i<a.Farms.Count;i++)
            {
                var x=a.Farms[i];var y=b.Farms[i];
                if(x.X!=y.X||x.Z!=y.Z||x.Sector!=y.Sector||x.Mode!=y.Mode||x.Loaded!=y.Loaded||x.Name!=y.Name||
                    x.Objects!=y.Objects||x.Owned!=y.Owned||x.Instances!=y.Instances||x.Nests!=y.Nests||x.Geysers!=y.Geysers||
                    x.MoreCreatures!=y.MoreCreatures||x.MoreItems!=y.MoreItems||x.HasTamingData!=y.HasTamingData||
                    x.MoreTaming!=y.MoreTaming||!SameEntries(x.Creatures,y.Creatures)||!SameEntries(x.Items,y.Items)||
                    x.Taming.Count!=y.Taming.Count||x.HasProductionData!=y.HasProductionData||
                    x.MoreProduction!=y.MoreProduction||!SameProduction(x.Production,y.Production))return false;
                for(int n=0;n<x.Taming.Count;n++)
                {
                    var p=x.Taming[n];var q=y.Taming[n];
                    if(p.Name!=q.Name||(!ignorePercent&&p.Percent!=q.Percent)||p.Count!=q.Count)return false;
                }
            }
            return true;
        }
        private static bool SameProduction(List<ProductionEntry> a,List<ProductionEntry> b)
        {
            if(a.Count!=b.Count)return false;
            for(int i=0;i<a.Count;i++)
            {
                var x=a[i];var y=b[i];
                if(x.Name!=y.Name||x.Status!=y.Status||x.Count!=y.Count||x.Queue!=y.Queue||
                    x.Fuel!=y.Fuel||x.Output!=y.Output||x.Min!=y.Min||x.Max!=y.Max)return false;
            }
            return true;
        }
        private static bool SameEntries(List<Entry> a,List<Entry> b)
        {
            if(a.Count!=b.Count)return false;
            for(int i=0;i<a.Count;i++)if(a[i].Name!=b[i].Name||a[i].Count!=b[i].Count)return false;
            return true;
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
        // Optional field from 0.4.0. A missing field on old servers is not "zero progress".
        internal void ApplyTaming(string payload)
        {
            if(payload==null || payload.Length>64000) return;
            foreach(var farm in Farms)
            {
                farm.HasTamingData=true; farm.MoreTaming=0; farm.Taming.Clear();
            }
            foreach(var line in payload.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries))
            {
                var parts=line.Split('\t');
                if(parts.Length!=4) continue;
                var farm=Farms.FirstOrDefault(f=>parts[0]==f.X+","+f.Z);
                if(farm==null || !int.TryParse(parts[2],NumberStyles.Integer,CultureInfo.InvariantCulture,out var percent)) continue;
                if(parts[1]=="-" && percent==-1)
                {
                    if(long.TryParse(parts[3],NumberStyles.None,CultureInfo.InvariantCulture,out var omitted) && omitted>0)
                        farm.MoreTaming=omitted;
                    continue;
                }
                if(percent<0 || percent>99 || farm.Taming.Count>=16 ||
                    !int.TryParse(parts[3],NumberStyles.None,CultureInfo.InvariantCulture,out var count) || count<=0) continue;
                try
                {
                    var bytes=Convert.FromBase64String(parts[1]);
                    if(bytes.Length==0 || bytes.Length>96) continue;
                    var name=new System.Text.UTF8Encoding(false,true).GetString(bytes);
                    if(name.Any(c=>char.IsControl(c)||c=='<'||c=='>')) continue;
                    if(farm.Taming.Any(e=>e.Name==name && e.Percent==percent)) continue;
                    farm.Taming.Add(new TamingEntry{Name=name,Percent=percent,Count=count});
                }
                catch(FormatException) { }
                catch(System.Text.DecoderFallbackException) { }
            }
        }
        // A missing extension means an older server; a present empty one means no production in FARM zones.
        internal void ApplyProduction(string payload)
        {
            if(payload==null||payload.Length>128000)return;
            foreach(var farm in Farms)
            {
                farm.HasProductionData=farm.HasMode("Farm");farm.MoreProduction=0;farm.Production.Clear();
            }
            foreach(var line in payload.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries))
            {
                var parts=line.Split('\t');
                if(parts.Length!=9&&parts.Length!=4)continue;
                var farm=Farms.FirstOrDefault(f=>f.HasProductionData&&parts[0]==f.X+","+f.Z);
                if(farm==null)continue;
                if(parts.Length==4&&parts[1]=="-"&&parts[2]=="-")
                {
                    if(long.TryParse(parts[3],NumberStyles.None,CultureInfo.InvariantCulture,out var omitted)&&omitted>0)
                        farm.MoreProduction=omitted;
                    continue;
                }
                if(parts.Length!=9||farm.Production.Count>=32||
                    !Enum.TryParse<ProductionStatus>(parts[2],out var status)||status.ToString()!=parts[2]||
                    !Enum.IsDefined(typeof(ProductionStatus),status)||
                    !int.TryParse(parts[3],NumberStyles.None,CultureInfo.InvariantCulture,out var count)||count<=0||
                    !Quantity(parts[4],out var queue)||!FuelAmount(parts[5],out var fuel)||!Quantity(parts[6],out var output)||
                    !Quantity(parts[7],out var min)||!Quantity(parts[8],out var max)||
                    min.HasValue!=max.HasValue||min>99||max>99||min>max)continue;
                try
                {
                    var bytes=Convert.FromBase64String(parts[1]);
                    if(bytes.Length==0||bytes.Length>96)continue;
                    var name=new System.Text.UTF8Encoding(false,true).GetString(bytes);
                    if(name.Any(c=>char.IsControl(c)||c=='<'||c=='>')||
                        farm.Production.Any(e=>e.Name==name&&e.Status==status))continue;
                    farm.Production.Add(new ProductionEntry{Name=name,Status=status,Count=count,Queue=queue,
                        Fuel=fuel,Output=output,Min=(int?)min,Max=(int?)max});
                }
                catch(FormatException) { }
                catch(System.Text.DecoderFallbackException) { }
            }
        }
        private static bool Quantity(string text,out long? result)
        {
            result=null;if(text=="-")return true;
            if(!long.TryParse(text,NumberStyles.None,CultureInfo.InvariantCulture,out var amount))return false;
            result=amount;return true;
        }
        private static bool FuelAmount(string text,out double? result)
        {
            result=null;if(text=="-")return true;
            if(!double.TryParse(text,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var amount)||
                double.IsNaN(amount)||double.IsInfinity(amount)||amount<0)return false;
            result=amount;return true;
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

