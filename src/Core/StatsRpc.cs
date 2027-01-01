using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BepInEx.Configuration;
using UnityEngine;
using FarmChunk.Shared;

namespace QuanChunkLoader.Core
{
    // Optional, read-only, direct peer RPC. Never send to unmodified clients unsolicited.
    internal sealed class StatsRpc : MonoBehaviour
    {
        private const string Request = "FCS_StatsRequest_v1";
        private const string Response = "FCS_StatsResponse_v1";
        private const int Protocol = 1;
        private static ConfigEntry<bool> share;
        private readonly Dictionary<ZRpc,float> peers = new Dictionary<ZRpc,float>();
        private readonly HashSet<ZRpc> live = new HashSet<ZRpc>();
        private readonly List<ZDO> scratch = new List<ZDO>();
        private float nextPoll, cacheUntil;
        private string cached = "", cachedNames = "", cachedTaming = "", cachedProduction = "";
        private bool warned;
        internal static void Bind(ConfigFile config)
        {
            share = config.Bind("Client integration","Share farm statistics",true,
                "Allow connected players with FarmChunkClient to request read-only farm coordinates and statistics.");
        }
        private void Update()
        {
            if (!ServerLoader.Running || ZNet.instance == null)
            {
                peers.Clear(); cacheUntil=0; cached=""; cachedNames=""; cachedTaming=""; cachedProduction=""; return;
            }
            if (Time.realtimeSinceStartup < nextPoll) return;
            nextPoll=Time.realtimeSinceStartup+1f;
            try
            {
                live.Clear();
                foreach(var peer in ZNet.instance.GetPeers())
                {
                    if(!peer.IsReady() || peer.m_rpc==null) continue;
                    var rpc=peer.m_rpc; live.Add(rpc);
                    if(peers.ContainsKey(rpc)) continue;
                    rpc.Register<ZPackage>(Request,Receive);
                    peers[rpc]=-1000f;
                }
                foreach(var rpc in peers.Keys.Where(r=>!live.Contains(r)).ToArray()) peers.Remove(rpc);
            }
            catch(Exception e) { Warn(e); }
        }
        private void Warn(Exception e)
        {
            if(warned) return;
            warned=true; Log.Warning("Optional client stats: "+e.Message);
        }
        private void Receive(ZRpc rpc,ZPackage request)
        {
            if(!ServerLoader.Running || !peers.TryGetValue(rpc,out var last)) return;
            float now=Time.realtimeSinceStartup;
            if(now-last<5f) return;
            peers[rpc]=now;
            try
            {
                if(request.ReadInt()!=Protocol) return;
                int nonce=request.ReadInt();
                var result=new ZPackage();
                result.Write(Protocol);
                result.Write(nonce);
                result.Write(share.Value);
                if(share.Value)
                {
                    if(now>=cacheUntil)
                    {
                        cached=Snapshot(out cachedTaming,out cachedProduction);
                        cachedNames=NamesSnapshot();
                        cacheUntil=now+5f;
                    }
                    result.Write(cached);
                }
                else result.Write("");
                // Optional trailing field: old clients ignore it; new clients accept old responses too.
                result.Write(share.Value?cachedNames:"");
                // Second optional field; the original six lines per farm and protocol v1 stay unchanged.
                result.Write(share.Value?cachedTaming:"");
                // Third optional trailing field: absent on servers before 0.5.0.
                result.Write(share.Value?cachedProduction:"");
                rpc.Invoke(Response,result);
            }
            catch(Exception e) { Warn(e); }
        }
        private static void Add(Dictionary<string,int> data,string name,int n=1)
        {
            data.TryGetValue(name,out var old);
            data[name]=(int)Math.Min(int.MaxValue,(long)old+n);
        }
        private static string Counts(Dictionary<string,int> d,int limit)
        {
            if(d.Count==0) return "none";
            var text=string.Join(", ",d.OrderByDescending(x=>x.Value).ThenBy(x=>x.Key).Take(limit).Select(x=>x.Key+" "+x.Value));
            return text+(d.Count>limit?" (+"+(d.Count-limit)+" types)":"");
        }
        private static string NamesSnapshot()
        {
            var sb=new StringBuilder();
            foreach(var zone in Observers.Forced)
            {
                var name=FarmSigns.FarmName(zone);
                if(name.Length>0) sb.Append(zone.x).Append(',').Append(zone.y).Append('\t').Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(name))).AppendLine();
            }
            return sb.ToString();
        }
        // Up to 16 progress groups per sector. An omitted-count record keeps the limit visible.
        // The text uses base64 prefab names so separators cannot break the optional extension.
        private static void AppendTaming(StringBuilder sb,Vector2s zone,Dictionary<string,int> progress)
        {
            var groups=progress.OrderByDescending(x=>x.Value).ThenBy(x=>x.Key,StringComparer.Ordinal).ToArray();
            foreach(var group in groups.Take(16))
                sb.Append(zone.x).Append(',').Append(zone.y).Append('\t').Append(group.Key).Append('\t').Append(group.Value).AppendLine();
            if(groups.Length>16)
                sb.Append(zone.x).Append(',').Append(zone.y).Append("\t-\t-1\t")
                    .Append(groups.Skip(16).Sum(x=>(long)x.Value)).AppendLine();
        }
        private string Snapshot(out string taming,out string production)
        {
            var sb=new StringBuilder();
            var tamingText=new StringBuilder();
            var productionText=new StringBuilder();
            sb.AppendLine("Active zones: "+Observers.Forced.Count+" / "+FarmSigns.MaxZones+"    Waiting: "+FarmSigns.WaitingZones);
            sb.AppendLine("Players online: "+ZNet.instance.GetNrOfPlayers());
            var session=ZDOMan.GetSessionID();
            foreach(var zone in Observers.Forced.OrderBy(z=>z.x).ThenBy(z=>z.y))
            {
                scratch.Clear();
                ZDOMan.instance.FindSectorObjects(zone,new SimulationDistance(0,0),scratch);
                int total=0,owned=0,instances=0,nests=0,geysers=0;
                var animals=new Dictionary<string,int>();
                var drops=new Dictionary<string,int>();
                var progress=new Dictionary<string,int>();
                bool farm=FarmSigns.HasFarm(zone);
                var stations=new Dictionary<Tuple<string,ProductionStatus>,ProductionStats.Group>();
                foreach(var zdo in scratch)
                {
                    if(zdo==null || !zdo.Persistent || !zdo.GetSector().Equals(zone)) continue;
                    var kind=ObjectKinds.Of(zdo);
                    if(kind==Kind.Player) continue;
                    total++;
                    if(zdo.GetOwner()==session) owned++;
                    var instance=ZNetScene.instance.FindInstance(zdo);
                    if(instance!=null) instances++;
                    var prefab=ZNetScene.instance.GetPrefab(zdo.GetPrefab());
                    if(prefab==null) continue;
                    string name=prefab.name;
                    if(farm && kind==Kind.Station && ProductionStats.TryRead(prefab,instance!=null?instance.gameObject:null,zdo.GetOwner()==session,out var reading))
                        ProductionStats.Add(stations,name,reading);
                    if(name=="Spawner_GreydwarfNest") nests++;
                    if(name=="Spawner_imp_respawn") geysers++;
                    if(kind==Kind.Creature)
                    {
                        var category=prefab.GetComponent("Growup")!=null?"young ":ObjectKinds.IsTame(zdo)?"tame ":"wild ";
                        Add(animals,category+name);
                        if(ObjectKinds.TryTamingProgress(zdo,out var percent) && Encoding.UTF8.GetByteCount(name)<=96)
                            Add(progress,Convert.ToBase64String(Encoding.UTF8.GetBytes(name))+"\t"+percent);
                    }
                    if(kind==Kind.Item)
                    {
                        int stack=Math.Max(1,zdo.GetInt("stack".GetStableHashCode(),1));
                        Add(drops,name,stack);
                    }
                }
                sb.AppendLine();
                sb.AppendLine("Sector "+zone.x+", "+zone.y+"  ["+FarmSigns.ModeName(zone)+"]");
                sb.AppendLine("Zone loaded: "+(ZoneSystem.instance.IsZoneLoaded(zone)?"yes":"pending")+" | Objects: "+total);
                sb.AppendLine("Server-owned: "+owned+" | Instantiated: "+instances);
                sb.AppendLine("Creatures: "+Counts(animals,12));
                sb.AppendLine("Spawners present: "+nests+" nests, "+geysers+" geysers");
                sb.AppendLine("Ground item units: "+Counts(drops,16));
                AppendTaming(tamingText,zone,progress);
                if(farm)ProductionStats.Append(productionText,zone,stations);
            }
            taming=tamingText.ToString();
            production=productionText.ToString();
            var value=sb.ToString();
            return value.Length>24000?value.Substring(0,24000):value;
        }
    }
}

