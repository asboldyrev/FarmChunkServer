using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using FarmChunk.Shared;
using HarmonyLib;
using UnityEngine;

namespace QuanChunkLoader.Core
{
    // Read-only observation of existing production pieces. Never create objects, invoke
    // update/RPC methods or change ZDO data. Missing APIs or live state degrade to unknown.
    internal static class ProductionStats
    {
        internal const int MaxGroups=32;
        internal sealed class Reading
        {
            internal ProductionStatus Status=ProductionStatus.Unknown;
            internal int? Queue, Output, Progress;
            internal double? Fuel;
        }
        internal sealed class Group
        {
            internal string Name;
            internal ProductionStatus Status;
            internal int Count;
            internal long? Queue, Output;
            internal double? Fuel;
            internal int? Min, Max;
            internal void Add(Reading reading)
            {
                if(Count==0)
                {
                    Queue=reading.Queue;Output=reading.Output;Fuel=reading.Fuel;
                    Min=Max=reading.Progress;
                }
                else
                {
                    Queue+=reading.Queue;Output+=reading.Output;Fuel+=reading.Fuel;
                    Min=Min.HasValue&&reading.Progress.HasValue?Math.Min(Min.Value,reading.Progress.Value):(int?)null;
                    Max=Max.HasValue&&reading.Progress.HasValue?Math.Max(Max.Value,reading.Progress.Value):(int?)null;
                }
                Count++;
            }
        }
        // Cache lookups (including missing optional fields/methods) for this process.
        private static readonly Dictionary<Tuple<Type,string>,FieldInfo> Fields=new Dictionary<Tuple<Type,string>,FieldInfo>();
        private static readonly Dictionary<Tuple<Type,string>,MethodInfo> Methods=new Dictionary<Tuple<Type,string>,MethodInfo>();

        private static bool TryField(object target,string name,out object value)
        {
            value=null;if(target==null)return false;
            var key=Tuple.Create(target.GetType(),name);
            if(!Fields.TryGetValue(key,out var f)) Fields[key]=f=AccessTools.Field(key.Item1,name);
            if(f==null)return false;
            value=f.GetValue(target);return true;
        }
        private static object Field(object target,string name)=>TryField(target,name,out var value)?value:null;
        private static object Call(object target,string name)
        {
            if(target==null)return null;
            var key=Tuple.Create(target.GetType(),name);
            if(!Methods.TryGetValue(key,out var m))Methods[key]=m=AccessTools.Method(key.Item1,name,Type.EmptyTypes);
            return m?.Invoke(target,null);
        }
        private static double? Number(object value)
        {
            double n;
            if(value is int i)n=i;
            else if(value is float f)n=f;
            else if(value is double d)n=d;
            else return null;
            return double.IsNaN(n)||double.IsInfinity(n)||n<0?null:(double?)n;
        }
        private static int? Integer(object value)=>value is int i&&i>=0?(int?)i:null;
        private static bool? Bool(object value)=>value is bool b?(bool?)b:null;
        private static bool? Invert(bool? b)=>b.HasValue?!b.Value:(bool?)null;
        private static void SetPending(Reading r)=>r.Status=ProductionStatus.Pending;

        internal static bool TryRead(GameObject prefab,GameObject instance,bool owned,out Reading reading)
        {
            reading=new Reading();
            // The component on a prefab is only used to recognize the type and read static capacity.
            // Live getters must never run on a prefab.
            try
            {
                if(prefab.GetComponent<Smelter>()!=null)
                {
                    var station=instance!=null?instance.GetComponent<Smelter>():null;
                    if(station==null)SetPending(reading);else SmelterState(station,owned,reading);
                }
                else if(prefab.GetComponent<Fermenter>()!=null)
                {
                    var station=instance!=null?instance.GetComponent<Fermenter>():null;
                    if(station==null)SetPending(reading);else FermenterState(station,owned,reading);
                }
                else if(prefab.GetComponent<Beehive>()!=null)
                {
                    var station=instance!=null?instance.GetComponent<Beehive>():null;
                    if(station==null)SetPending(reading);else HiveState(station,owned,reading);
                }
                else if(prefab.GetComponent<SapCollector>()!=null)
                {
                    var station=instance!=null?instance.GetComponent<SapCollector>():null;
                    if(station==null)SetPending(reading);else SapState(station,owned,reading);
                }
                else if(prefab.GetComponent<CookingStation>()!=null)
                {
                    var station=instance!=null?instance.GetComponent<CookingStation>():null;
                    if(station==null)SetPending(reading);else CookingState(station,owned,reading);
                }
                else return false;
            }
            catch(Exception)
            {
                // Optional statistics must not prevent other farms or old clients receiving their data.
                // Keep any already-read quantities but don't invent a successful production state.
                reading.Status=ProductionStatus.Unknown;
            }
            return true;
        }
        private static void SmelterState(Smelter s,bool live,Reading r)
        {
            var maxOre=Number(Field(s,"m_maxOre"));var maxFuel=Number(Field(s,"m_maxFuel"));
            if(!maxOre.HasValue||!maxFuel.HasValue)return;
            bool needsInput=maxOre.Value>0,needsFuel=maxFuel.Value>0;
            if(needsInput)r.Queue=Integer(Call(s,"GetQueueSize"));
            if(needsFuel)r.Fuel=Number(Call(s,"GetFuel"));
            bool? roof=true,smoke=true,power=true;
            if(live)
            {
                var requires=Bool(Field(s,"m_requiresRoof"));
                roof=requires==false?true:requires==true?Bool(Field(s,"m_haveRoof")):null;
                smoke=Invert(Bool(Field(s,"m_blockedSmoke")));
                if(!TryField(s,"m_windmill",out var wind))power=null;
                else if(wind is UnityEngine.Object windObject && windObject!=null)
                {
                    var actual=Number(Call(wind,"GetPowerOutput"));
                    power=actual.HasValue?actual.Value>0:(bool?)null;
                }
            }
            r.Status=ProductionRules.Smelter(needsInput,r.Queue,needsFuel,r.Fuel,roof,smoke,power,live);
            if(r.Status==ProductionStatus.Working)
                r.Progress=ProductionRules.Percent(Number(Call(s,"GetBakeTimer")),Number(Field(s,"m_secPerProduct")));
        }
        private static void FermenterState(Fermenter s,bool live,Reading r)
        {
            if(!live)
            {
                if(Call(s,"GetContentName") is string content)
                    r.Status=content.Length==0?ProductionStatus.Empty:ProductionStatus.Queued;
                return;
            }
            switch(Call(s,"GetStatus")?.ToString())
            {
                case "Empty":r.Status=ProductionStatus.Empty;break;
                case "Fermenting":
                    r.Status=ProductionStatus.Fermenting;
                    r.Progress=ProductionRules.Percent(Number(Call(s,"GetFermentationTime")),Number(Field(s,"m_fermentationDuration")));
                    break;
                case "Ready":r.Status=ProductionStatus.Ready;break;
                case "Exposed":r.Status=ProductionStatus.Exposed;break;
            }
        }
        private static void HiveState(Beehive s,bool live,Reading r)
        {
            r.Output=Integer(Call(s,"GetHoneyLevel"));
            var max=Integer(Field(s,"m_maxHoney"));
            if(!r.Output.HasValue||!max.HasValue||max.Value<=0)return;
            if(r.Output.Value>=max.Value){r.Status=ProductionStatus.Full;return;}
            if(!live)return;
            var biome=Bool(Call(s,"CheckBiome"));
            var room=Bool(Call(s,"HaveFreeSpace"));
            r.Status=biome==false?ProductionStatus.WrongBiome:room==false?ProductionStatus.NoSpace:
                biome==true&&room==true?ProductionStatus.Working:ProductionStatus.Unknown;
        }
        private static void SapState(SapCollector s,bool live,Reading r)
        {
            r.Output=Integer(Call(s,"GetLevel"));
            var max=Integer(Field(s,"m_maxLevel"));
            if(!r.Output.HasValue||!max.HasValue||max.Value<=0)return;
            if(r.Output.Value>=max.Value){r.Status=ProductionStatus.Full;return;}
            if(!live)return;
            if(!TryField(s,"m_root",out var root))return;
            if(!(root is UnityEngine.Object obj)||obj==null){r.Status=ProductionStatus.NoRoot;return;}
            var method=AccessTools.Method(root.GetType(),"CanDrain",new[]{typeof(float)});
            if(method==null)return;
            var drain=Bool(method.Invoke(root,new object[]{1f}));
            r.Status=drain==true?ProductionStatus.Working:drain==false?ProductionStatus.RootDepleted:ProductionStatus.Unknown;
        }
        private static void CookingState(CookingStation s,bool live,Reading r)
        {
            if(!(Field(s,"m_slots") is Array slots)||slots.Length>128)return;
            // Compatible with vanilla GetSlot signatures with or without the trailing cheated flag.
            var method=s.GetType().GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)
                .FirstOrDefault(m=>m.Name=="GetSlot"&&m.GetParameters().Length>=4&&m.GetParameters().Length<=5&&
                    m.GetParameters()[0].ParameterType==typeof(int)&&m.GetParameters()[1].ParameterType==typeof(string).MakeByRefType()&&
                    m.GetParameters()[2].ParameterType==typeof(float).MakeByRefType()&&m.GetParameters()[3].ParameterType.IsByRef);
            if(method==null)return;
            int unfinished=0,ready=0,burnt=0;
            for(int i=0;i<slots.Length;i++)
            {
                var args=new object[method.GetParameters().Length];args[0]=i;
                method.Invoke(s,args);
                if(!(args[1] is string item)||string.IsNullOrEmpty(item))continue;
                switch(args[3]?.ToString())
                {
                    case "NotDone":unfinished++;break;
                    case "Done":ready++;break;
                    case "Burnt":burnt++;break;
                    default:return;
                }
            }
            r.Queue=unfinished;r.Output=ready;
            var useFuel=Bool(Field(s,"m_useFuel"));
            if(useFuel==true)r.Fuel=Number(Call(s,"GetFuel"));
            if(ready>0){r.Status=ProductionStatus.Ready;return;}
            if(burnt>0){r.Status=ProductionStatus.Burnt;return;}
            if(unfinished==0){r.Status=ProductionStatus.Empty;return;}
            if(useFuel==true&&r.Fuel.HasValue&&r.Fuel.Value<=0){r.Status=ProductionStatus.NoFuel;return;}
            if(!live){r.Status=ProductionStatus.Queued;return;}
            var require=Bool(Field(s,"m_requireFire"));
            var fire=require==false?(bool?)true:require==true?Bool(Call(s,"IsFireLit")):null;
            r.Status=fire==false?ProductionStatus.NoFire:fire==true&&
                (useFuel==false||useFuel==true&&r.Fuel.HasValue)?ProductionStatus.Working:ProductionStatus.Unknown;
        }
        internal static void Add(Dictionary<Tuple<string,ProductionStatus>,Group> groups,string name,Reading reading)
        {
            var key=Tuple.Create(name,reading.Status);
            if(!groups.TryGetValue(key,out var group))groups[key]=group=new Group{Name=name,Status=reading.Status};
            group.Add(reading);
        }
        private static string Value<T>(T? value) where T:struct,IFormattable
            =>value.HasValue?value.Value.ToString(null,CultureInfo.InvariantCulture):"-";
        internal static void Append(StringBuilder sb,Vector2s zone,Dictionary<Tuple<string,ProductionStatus>,Group> groups)
        {
            var ordered=groups.Values.OrderByDescending(g=>g.Count).ThenBy(g=>g.Name,StringComparer.Ordinal).ThenBy(g=>g.Status).ToArray();
            long omitted=0;int written=0;
            foreach(var group in ordered)
            {
                var name=Encoding.UTF8.GetBytes(group.Name);
                if(name.Length==0||name.Length>96||written>=MaxGroups){omitted+=group.Count;continue;}
                written++;
                sb.Append(zone.x).Append(',').Append(zone.y).Append('\t').Append(Convert.ToBase64String(name))
                    .Append('\t').Append(group.Status).Append('\t').Append(group.Count)
                    .Append('\t').Append(Value(group.Queue)).Append('\t')
                    .Append(group.Fuel.HasValue?group.Fuel.Value.ToString("0.#",CultureInfo.InvariantCulture):"-")
                    .Append('\t').Append(Value(group.Output)).Append('\t').Append(Value(group.Min)).Append('\t').Append(Value(group.Max)).AppendLine();
            }
            if(omitted>0)sb.Append(zone.x).Append(',').Append(zone.y).Append("\t-\t-\t").Append(omitted).AppendLine();
        }
    }
}
