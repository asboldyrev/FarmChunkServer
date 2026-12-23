using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

namespace FarmChunkClient
{
    internal sealed class ServerStatsPanel
    {
        private const string Request="FCS_StatsRequest_v1", Response="FCS_StatsResponse_v1";
        private const int Protocol=1;
        private enum PanelMode { Detailed, Compact }
        private enum PanelPosition { Left, Right }
        private readonly ConfigEntry<PanelPosition> position;
        private readonly ConfigEntry<int> horizontalOffset, verticalOffset;
        private readonly ConfigEntry<bool> icons, localized, mapPins;
        private readonly HashSet<string> collapsed=new HashSet<string>();
        private readonly FarmDisplayAssets assets=new FarmDisplayAssets();
        private readonly FarmMapPins map=new FarmMapPins();
        private readonly ConfigEntry<bool> integration, showEmpty, sortItems;
        private readonly ConfigEntry<PanelMode> panelMode;
        private FarmStatsSnapshot snapshot;
        private readonly ConfigEntry<KeyboardShortcut> key;
        private readonly ManualLogSource log;
        private ZNet world;
        private ZRpc rpc;
        private bool visible,attempted,supported,disabled,pending,failed;
        private float sent,lastReply,next;
        private int nonce;
        private string body="";
        private Vector2 scroll;
        private GUIStyle heading,text,muted,bold,right,section,metric,metricLabel;
        private static readonly Color Gold=new Color(.97f,.84f,.53f);
        private static readonly Color Green=new Color(.68f,.9f,.65f);
        private static readonly Color Blue=new Color(.64f,.83f,.98f);
        private static readonly Color Gray=new Color(.77f,.81f,.79f);
        private static readonly Color CardBg=new Color(.12f,.15f,.14f,1f);
        internal ServerStatsPanel(ConfigFile config,ManualLogSource logger)
        {
            log=logger;
            integration=config.Bind("Server integration","Enabled",true,"Enable optional stats discovery on first opening the F2 panel. False sends no requests.");
            panelMode=config.Bind("Server integration","Panel mode",PanelMode.Detailed,"Detailed shows all fields; Compact omits ownership and instance metrics.");
            showEmpty=config.Bind("Server integration","Show empty sections",true,"Show empty creature, spawner and ground item sections; false hides them.");
            sortItems=config.Bind("Server integration","Sort ground items by count",true,"Sort both creatures and items by descending quantity; false sorts their displayed names alphabetically. Existing key retained.");
            localized=config.Bind("Server integration","Localized names",true,"Use game-language item and creature names when available.");
            icons=config.Bind("Server integration","Show icons",true,"Use item icons and creature trophy icons when available.");
            mapPins=config.Bind("Server integration","Show farms on map",true,"Temporary centre pins on the large map. Discovery may occur on first opening the map.");
            position=config.Bind("Server integration","Panel position",PanelPosition.Right,"Left or right side of the screen.");
            horizontalOffset=config.Bind("Server integration","Panel horizontal offset",18,new ConfigDescription("Distance from side edge.",new AcceptableValueRange<int>(0,500)));
            verticalOffset=config.Bind("Server integration","Panel vertical offset",90,new ConfigDescription("Distance from top edge.",new AcceptableValueRange<int>(0,500)));
            key=config.Bind("Keys","Server statistics",new KeyboardShortcut(KeyCode.F2),"Toggle the extra server farm panel alongside vanilla F2.");
        }
        private void Reset(ZNet net,ZRpc connection)
        {
            map.Clear();assets.Clear();collapsed.Clear();
            world=net;rpc=connection;visible=false;
            attempted=supported=disabled=pending=failed=false;
            sent=lastReply=next=0;body="";snapshot=null;scroll=Vector2.zero;
            if(rpc!=null)
            {
                try { rpc.Register<ZPackage>(Response,Receive); }
                catch(Exception e) { failed=true;log.LogWarning("Optional server statistics: "+e.Message); }
            }
        }
        internal void Update()
        {
            try
            {
                var net=ZNet.instance;
                if(net==null || Player.m_localPlayer==null || ZNet.GetConnectionStatus()!=ZNet.ConnectionStatus.Connected)
                {
                    if(world!=null || rpc!=null || visible) Reset(null,null);
                    return;
                }
                ZRpc connection=null;
                if(integration.Value && !net.IsServer())
                    foreach(var peer in net.GetPeers())
                        if(peer.IsReady() && peer.m_rpc!=null) { connection=peer.m_rpc;break; }
                if(world!=net || rpc!=connection) Reset(net,connection);
                if(Chat.instance==null || !Chat.instance.HasFocus())
                {
                    if(key.Value.IsDown()) {visible=!visible;scroll=Vector2.zero;}
                    if(Input.GetKeyDown(KeyCode.Escape)) visible=false;
                }
                bool onMap=mapPins.Value && FarmMapPins.LargeOpen();
                if(!integration.Value || !onMap || !supported || failed || disabled) map.Clear();
                else map.Sync(snapshot);
                if(!integration.Value || (!visible && !onMap) || rpc==null || disabled || failed) return;
                float now=Time.realtimeSinceStartup;
                if(pending && now-sent>=4f) { pending=false; supported=false; }
                // One discovery per connection. Only confirmed servers get periodic requests.
                if(!pending && (!attempted || supported && now>=next))
                {
                    attempted=true;pending=true;sent=now;next=now+10f;
                    var package=new ZPackage();
                    package.Write(Protocol);package.Write(++nonce);
                    rpc.Invoke(Request,package);
                }
            }
            catch(Exception e)
            {
                if(!failed) log.LogWarning("Optional server statistics: "+e.Message);
                failed=true;pending=false;
            }
        }
        private void Receive(ZRpc sender,ZPackage result)
        {
            if(sender!=rpc || !integration.Value || !attempted) return;
            try
            {
                if(result.ReadInt()!=Protocol || result.ReadInt()!=nonce) return;
                bool allowed=result.ReadBool();
                string value=result.ReadString();
                if(value.Length>24000) return;
                pending=false;disabled=!allowed;supported=allowed;
                body=allowed?value:"";
                FarmStatsSnapshot.TryParse(body,out snapshot);
                if(snapshot!=null)
                {
                    // 0.2.0 has no trailing names field. End-of-package is expected there.
                    try
                    {
                        snapshot.ApplyNames(result.ReadString());
                        snapshot.ApplyTaming(result.ReadString());
                    }
                    catch(System.IO.EndOfStreamException) {} catch(System.IO.IOException) {} catch(ArgumentException) {}
                }
                lastReply=Time.realtimeSinceStartup;
            }
            catch(Exception e) { if(!failed) log.LogWarning("Optional server statistics response: "+e.Message);failed=true;pending=false; }
        }
        private static void Fill(Rect r,Color color)
        {
            var old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;
        }
        private void Styles()
        {
            if(heading!=null) return;
            heading=new GUIStyle(GUI.skin.label){fontSize=18,fontStyle=FontStyle.Bold,richText=false};
            heading.normal.textColor=Gold;
            text=new GUIStyle(GUI.skin.label){fontSize=14,wordWrap=true,richText=false};
            text.normal.textColor=Color.white;
            muted=new GUIStyle(text){fontSize=12};muted.normal.textColor=Gray;
            bold=new GUIStyle(text){fontStyle=FontStyle.Bold,wordWrap=false};bold.normal.textColor=Color.white;
            right=new GUIStyle(bold){alignment=TextAnchor.MiddleRight};right.normal.textColor=Gold;
            section=new GUIStyle(bold){fontSize=12};section.normal.textColor=Gray;
            metric=new GUIStyle(bold){fontSize=18,alignment=TextAnchor.MiddleCenter};
            metricLabel=new GUIStyle(muted){alignment=TextAnchor.MiddleCenter,wordWrap=false};
        }
        private void Label(Rect rect,string value,GUIStyle style,Color color)
        {
            var old=style.normal.textColor;style.normal.textColor=color;GUI.Label(rect,value,style);style.normal.textColor=old;
        }
        private void Metric(Rect r,string name,string value)
        {
            Fill(r,new Color(.16f,.19f,.17f,1f));
            GUI.Label(new Rect(r.x,r.y+4,r.width,18),name,metricLabel);
            GUI.Label(new Rect(r.x,r.y+23,r.width,24),value,metric);
        }
        private void Pair(float x,ref float y,float w,string name,string value,Sprite icon=null,bool reserveIcon=false)
        {
            Fill(new Rect(x,y,w,23),new Color(.17f,.20f,.18f,1f));
            float valueW=Mathf.Min(102,w*.36f);
            float indent=reserveIcon?29f:6f;
            if(icon!=null) FarmDisplayAssets.DrawIcon(new Rect(x+4,y+1,21,21),icon);
            GUI.Label(new Rect(x+indent,y+1,w-valueW-indent-6,21),name,text);
            GUI.Label(new Rect(x+w-valueW-6,y+1,valueW,21),value,right);
            y+=25;
        }
        private static string CreatureName(string name)
        {
            if(name.StartsWith("tame ",StringComparison.Ordinal)) return name.Substring(5)+" (tamed)";
            if(name.StartsWith("young ",StringComparison.Ordinal)) return name.Substring(6)+" (young)";
            if(name.StartsWith("wild ",StringComparison.Ordinal)) return name.Substring(5)+" (wild)";
            return name;
        }
        private float SectionHeight(int n,int extra)
        {
            if(n==0 && extra==0 && !showEmpty.Value) return 0;
            return 25+25*Math.Max(1,n)+(extra>0?19:0);
        }
        private bool ShowTaming(FarmStatsSnapshot.Farm f) =>
            f.HasTamingData && (f.Taming.Count>0 || f.MoreTaming>0 ||
                (showEmpty.Value && f.Mode.Split(',').Any(m=>m.Trim().Equals("Tame",StringComparison.OrdinalIgnoreCase))));
        private float TamingHeight(FarmStatsSnapshot.Farm f) => ShowTaming(f)
            ? 25+25*Math.Max(1,f.Taming.Count)+(f.MoreTaming>0?19:0) : 0;
        private void DrawTaming(float x,ref float y,float w,FarmStatsSnapshot.Farm f)
        {
            if(!ShowTaming(f)) return;
            y+=5;
            GUI.Label(new Rect(x+2,y,w-4,19),"TAMING PROGRESS (WILD SUBSET)",section);
            y+=20;
            var entries=f.Taming.OrderByDescending(e=>e.Percent)
                .ThenBy(e=>assets.Name(e.Name,true,localized.Value),StringComparer.CurrentCultureIgnoreCase).ToArray();
            if(entries.Length==0) Pair(x,ref y,w,"No started tames","—");
            else
            {
                var rowIcons=icons.Value?entries.Select(e=>assets.Icon(e.Name,true)).ToArray():null;
                bool reserve=rowIcons!=null && rowIcons.Any(FarmDisplayAssets.CanDrawIcon);
                for(int i=0;i<entries.Length;i++)
                {
                    var e=entries[i];
                    string label=assets.Name(e.Name,true,localized.Value);
                    string value=e.Percent+"%"+(e.Count>1?" ×"+e.Count:"");
                    Pair(x,ref y,w,label,value,reserve?rowIcons[i]:null,reserve);
                }
            }
            if(f.MoreTaming>0)
            {
                GUI.Label(new Rect(x+4,y,w-8,19),"+"+f.MoreTaming+" more animals (server limit)",muted);
                y+=19;
            }
        }
        private float FarmHeight(FarmStatsSnapshot.Farm f)
        {
            if(collapsed.Contains(f.Sector)) return 48;
            return 48+(panelMode.Value==PanelMode.Detailed?100:25)
                +SectionHeight(f.Creatures.Count,f.MoreCreatures)
                +TamingHeight(f)
                +SectionHeight((f.Nests>0?1:0)+(f.Geysers>0?1:0),0)
                +SectionHeight(f.Items.Count,f.MoreItems)+10;
        }
        private void Section(float x,ref float y,float w,string title,System.Collections.Generic.IEnumerable<FarmStatsSnapshot.Entry> list,int more,bool creatures,bool itemSection=false)
        {
            var entries=System.Linq.Enumerable.ToList(list);
            if(entries.Count==0 && more==0 && !showEmpty.Value) return;
            y+=5;
            GUI.Label(new Rect(x+2,y,w-4,19),title,section);
            y+=20;
            if(entries.Count==0) Pair(x,ref y,w,"None","—");
            else
            {
                bool assetRow=creatures||itemSection;
                // Decide the icon column once for this section, not separately for each row.
                // With icons disabled or no drawable icons, every row uses the normal left padding.
                var rowIcons=assetRow&&icons.Value?entries.Select(e=>assets.Icon(e.Name,creatures)).ToArray():null;
                bool reserveIcon=rowIcons!=null && rowIcons.Any(FarmDisplayAssets.CanDrawIcon);
                for(int i=0;i<entries.Count;i++)
                {
                    var e=entries[i];
                    string name=assetRow?assets.Name(e.Name,creatures,localized.Value):e.Name;
                    var icon=reserveIcon?rowIcons[i]:null;
                    Pair(x,ref y,w,name,"×"+e.Count,icon,reserveIcon);
                }
            }
            if(more>0)
            {
                GUI.Label(new Rect(x+4,y,w-8,19),"+"+more+" more types (server limit)",muted);
                y+=19;
            }
        }
        private void DrawFarm(FarmStatsSnapshot.Farm f,float y,float width)
        {
            float h=FarmHeight(f);
            Fill(new Rect(0,y,width,h),CardBg);
            Color accent=f.Mode.IndexOf("Spawner",StringComparison.OrdinalIgnoreCase)>=0?Gold:
                f.Mode.IndexOf("Breed",StringComparison.OrdinalIgnoreCase)>=0?Green:Blue;
            Fill(new Rect(0,y,3,h),accent);
            float x=10,w=width-20;
            string sector="Sector "+f.Sector;
            bool folded=collapsed.Contains(f.Sector);
            string title=string.IsNullOrEmpty(f.Name)?f.Mode.ToUpperInvariant():f.Name;
            Label(new Rect(x,y+8,w-36,21),title,bold,accent);
            GUI.Label(new Rect(x,y+26,w-36,19),string.IsNullOrEmpty(f.Name)?sector:f.Mode.ToUpperInvariant()+" · "+sector,muted);
            if(GUI.Button(new Rect(x+w-30,y+10,30,26),folded?"+":"−"))
            {if(folded) collapsed.Remove(f.Sector);else collapsed.Add(f.Sector);}
            if(folded) return;
            y+=48;
            if(panelMode.Value==PanelMode.Detailed)
            {
                Pair(x,ref y,w,"Loaded",f.Loaded=="yes"?"Yes":"Pending");
                Pair(x,ref y,w,"Objects",f.Objects.ToString());
                Pair(x,ref y,w,"Server-owned",f.Owned.ToString());
                Pair(x,ref y,w,"Instantiated",f.Instances.ToString());
            }
            else Pair(x,ref y,w,"Objects",f.Objects.ToString());
            Section(x,ref y,w,"CREATURES",Sorted(f.Creatures,true),f.MoreCreatures,true);
            DrawTaming(x,ref y,w,f);
            var spawners=new System.Collections.Generic.List<FarmStatsSnapshot.Entry>();
            if(f.Nests>0) spawners.Add(new FarmStatsSnapshot.Entry{Name="Greydwarf nests",Count=f.Nests});
            if(f.Geysers>0) spawners.Add(new FarmStatsSnapshot.Entry{Name="Surtling geysers",Count=f.Geysers});
            Section(x,ref y,w,"SPAWNERS PRESENT",spawners,0,false);
            Section(x,ref y,w,"GROUND ITEMS (UNITS)",Sorted(f.Items,false),f.MoreItems,false,true);
        }

        private IEnumerable<FarmStatsSnapshot.Entry> Sorted(List<FarmStatsSnapshot.Entry> entries,bool creature)
        {
            Func<FarmStatsSnapshot.Entry,string> name=e=>assets.Name(e.Name,creature,localized.Value);
            return sortItems.Value
                ?entries.OrderByDescending(e=>e.Count).ThenBy(name,StringComparer.CurrentCultureIgnoreCase)
                :entries.OrderBy(name,StringComparer.CurrentCultureIgnoreCase);
        }

        internal void Draw()
        {
            if(!visible || Player.m_localPlayer==null) return;
            Styles();
            float top=Mathf.Clamp(verticalOffset.Value,0,Mathf.Max(0,Screen.height-200));
            float w=Mathf.Min(460,Screen.width*.46f),h=Mathf.Min(700,Screen.height-top-20);
            if(w<200 || h<160) return;
            float offset=Mathf.Clamp(horizontalOffset.Value,0,Mathf.Max(0,Screen.width-w));
            var rect=new Rect(position.Value==PanelPosition.Left?offset:Screen.width-w-offset,top,w,h);
            var old=GUI.color;
            try
            {
                GUI.color=Color.white;
                Fill(rect,new Color(.065f,.08f,.07f,1f));
                GUI.Label(new Rect(rect.x+12,rect.y+8,w-24,28),"FarmChunkServer",heading);
                string status;
                if(!integration.Value) status="Server integration disabled. Local tools remain available.";
                else if(world!=null && world.IsServer()) status="Local world — no dedicated farm server required.";
                else if(failed) status="Statistics unavailable. Local tools remain available.";
                else if(disabled) status="The server has disabled statistics sharing.";
                else if(pending && string.IsNullOrEmpty(body)) status="Checking for FarmChunkServer...";
                else if(!supported) status="No compatible server response. Local tools remain available.";
                else status="Connected • refreshed "+Mathf.Max(0,Mathf.FloorToInt(Time.realtimeSinceStartup-lastReply))+" s ago";
                Label(new Rect(rect.x+12,rect.y+40,w-24,35),status,muted,supported?Green:Gray);
                if(!supported || string.IsNullOrEmpty(body)) return;
                float start=80;
                if(snapshot!=null)
                {
                    float mw=(w-32)/3;
                    Metric(new Rect(rect.x+10,rect.y+start,mw,52),"Active zones",snapshot.Active+" / "+snapshot.Limit);
                    Metric(new Rect(rect.x+16+mw,rect.y+start,mw,52),"Waiting",snapshot.Waiting.ToString());
                    Metric(new Rect(rect.x+22+mw*2,rect.y+start,mw,52),"Players",snapshot.Players.ToString());
                    start+=60;
                    float bw=(w-32)/3;
                    if(GUI.Button(new Rect(rect.x+10,rect.y+start,bw,24),panelMode.Value.ToString()))
                    {panelMode.Value=panelMode.Value==PanelMode.Detailed?PanelMode.Compact:PanelMode.Detailed;scroll=Vector2.zero;}
                    if(GUI.Button(new Rect(rect.x+16+bw,rect.y+start,bw,24),showEmpty.Value?"Empty: show":"Empty: hide"))
                    {showEmpty.Value=!showEmpty.Value;scroll=Vector2.zero;}
                    if(GUI.Button(new Rect(rect.x+22+bw*2,rect.y+start,bw,24),sortItems.Value?"Sort: count":"Sort: A–Z"))
                    {sortItems.Value=!sortItems.Value;scroll=Vector2.zero;}
                    start+=32;
                }
                var area=new Rect(rect.x+10,rect.y+start,w-20,h-start-10);
                if(area.height<30) return;
                float cw=area.width-22;
                if(snapshot==null)
                {
                    // Preserve visibility of data from unknown/new servers instead of losing the raw payload.
                    float ch=Mathf.Max(area.height-4,text.CalcHeight(new GUIContent(body),cw)+35);
                    scroll=GUI.BeginScrollView(area,scroll,new Rect(0,0,cw,ch));
                    GUI.Label(new Rect(0,0,cw,28),"Unrecognized format — raw statistics",muted);
                    GUI.Label(new Rect(0,30,cw,ch-30),body,text);
                    GUI.EndScrollView();
                    return;
                }
                float contentH=0;
                foreach(var f in snapshot.Farms) contentH+=FarmHeight(f)+8;
                contentH=Mathf.Max(area.height-4,contentH);
                scroll=GUI.BeginScrollView(area,scroll,new Rect(0,0,cw,contentH));
                float y=0;
                if(snapshot.Farms.Count==0) GUI.Label(new Rect(4,4,cw-8,26),"No active farms",muted);
                foreach(var f in snapshot.Farms)
                {
                    DrawFarm(f,y,cw);
                    y+=FarmHeight(f)+8;
                }
                GUI.EndScrollView();
            }
            finally { GUI.color=old; }
        }
        internal void Dispose() { map.Clear();assets.Clear();visible=false;rpc=null;world=null; }
    }
}
