using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;
using H = FarmChunkClient.HearthUi;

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
        private readonly H.PanelFocus focus=new H.PanelFocus();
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
            map.Clear();assets.Clear();collapsed.Clear();focus.Reset();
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
                    if(key.Value.IsDown()) {visible=!visible;scroll=Vector2.zero;focus.Reset();}
                    if(Input.GetKeyDown(KeyCode.Escape)) {visible=false;focus.Reset();}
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
        private static float SectionHead => 22+H.Gap;
        private static float FarmHead => 42+2*H.PadY;
        private static float MoreHeight => 20+H.RowGap;
        private static float TamingRowStep => H.RowStep+H.S("bar-h")+H.RowGap+4;
        private static float MetricHeight => 45+2*H.PadY;

        private static void Metric(Rect r,string name,string value,string state=null)
        {
            H.Tile(r,"surface-3",state=="warn"?"warn":"line-hairline");
            H.Label(new Rect(r.x+H.PadX,r.y+H.PadY,r.width-2*H.PadX,17),name,H.Style("display","caption","ink-3"));
            H.Label(new Rect(r.x+H.PadX,r.y+H.PadY+20,r.width-2*H.PadX,25),value,H.Style("data","h3",state??"ink-1",TextAnchor.MiddleLeft,true));
        }
        private void Pair(float x,ref float y,float w,string name,string value,Sprite icon=null,bool reserveIcon=false,string ink="ink-1",int? percent=null)
        {
            float h=H.RowH+(percent.HasValue?H.S("bar-h")+H.RowGap+4:0);
            H.Tile(new Rect(x,y,w,h),"surface-3","line-hairline");
            var number=H.Style("data","body",ink,TextAnchor.MiddleRight,true);
            float valueW=Mathf.Min(w*.44f,Mathf.Max(52,number.CalcSize(new GUIContent(value)).x+4));
            float indent=H.PadX+(reserveIcon?H.Icon+H.Gap:0);
            if(icon!=null && FarmDisplayAssets.CanDrawIcon(icon))
                FarmDisplayAssets.DrawIcon(new Rect(x+H.PadX,y+(H.RowH-H.Icon)/2,H.Icon,H.Icon),icon);
            H.Label(new Rect(x+indent,y,w-valueW-indent-H.PadX-H.Gap,H.RowH),name,H.Style("text","body"));
            H.Label(new Rect(x+w-valueW-H.PadX,y,valueW,H.RowH),value,number);
            if(percent.HasValue)
                H.Progress(new Rect(x+H.PadX,y+H.RowH,w-2*H.PadX,H.S("bar-h")),percent.Value);
            y+=h+H.RowGap;
        }
        private float SectionHeight(int n,int extra)
        {
            if(n==0 && extra==0 && !showEmpty.Value) return 0;
            return SectionHead+H.RowStep*Math.Max(1,n)+(extra>0?MoreHeight:0);
        }
        private bool ShowTaming(FarmStatsSnapshot.Farm f) =>
            f.HasTamingData && (f.Taming.Count>0 || f.MoreTaming>0 ||
                (showEmpty.Value && f.Mode.Split(',').Any(m=>m.Trim().Equals("Tame",StringComparison.OrdinalIgnoreCase))));
        private float TamingHeight(FarmStatsSnapshot.Farm f) => ShowTaming(f)
            ? SectionHead+18+Math.Max(1,f.Taming.Count)*(f.Taming.Count==0?H.RowStep:TamingRowStep)+(f.MoreTaming>0?MoreHeight:0) : 0;
        private void Heading(float x,ref float y,float w,string title)
        {
            y+=H.Gap;
            H.Label(new Rect(x,y,w,20),title,H.Style("display","body","ink-2"));
            H.Rule(new Rect(x,y+21,w,1));
            y+=22;
        }
        private void More(float x,ref float y,float w,string value)
        {
            H.Label(new Rect(x+H.PadX,y,w-2*H.PadX,20),value,H.Style("text","caption","ink-3"));
            y+=MoreHeight;
        }
        private void DrawTaming(float x,ref float y,float w,FarmStatsSnapshot.Farm f)
        {
            if(!ShowTaming(f)) return;
            Heading(x,ref y,w,H.T("taming"));
            H.Label(new Rect(x+H.PadX,y,w-2*H.PadX,18),H.T("taming.note"),H.Style("text","caption","ink-3"));
            y+=18;
            var entries=f.Taming.OrderByDescending(e=>e.Percent)
                .ThenBy(e=>assets.Name(e.Name,true,localized.Value),StringComparer.CurrentCultureIgnoreCase).ToArray();
            if(entries.Length==0) Pair(x,ref y,w,H.T("taming.empty"),"—",ink:"ink-3");
            else
            {
                var rowIcons=icons.Value?entries.Select(e=>assets.Icon(e.Name,true)).ToArray():null;
                bool reserve=rowIcons!=null && rowIcons.Any(FarmDisplayAssets.CanDrawIcon);
                for(int n=0;n<entries.Length;n++)
                {
                    var e=entries[n];
                    string label=assets.Name(e.Name,true,localized.Value);
                    string value=e.Percent+"%"+(e.Count>1?" ×"+e.Count:"");
                    Pair(x,ref y,w,label,value,reserve?rowIcons[n]:null,reserve,"accent-ink",e.Percent);
                }
            }
            if(f.MoreTaming>0) More(x,ref y,w,H.T("taming.more",f.MoreTaming));
        }
        private float FarmHeight(FarmStatsSnapshot.Farm f)
        {
            if(collapsed.Contains(f.Sector)) return FarmHead;
            return FarmHead+(panelMode.Value==PanelMode.Detailed?4:1)*H.RowStep
                +SectionHeight(f.Creatures.Count,f.MoreCreatures)
                +TamingHeight(f)
                +SectionHeight((f.Nests>0?1:0)+(f.Geysers>0?1:0),0)
                +SectionHeight(f.Items.Count,f.MoreItems)+H.PadY;
        }
        private void Section(float x,ref float y,float w,string title,IEnumerable<FarmStatsSnapshot.Entry> list,int more,bool creatures,bool itemSection=false)
        {
            var entries=list.ToList();
            if(entries.Count==0 && more==0 && !showEmpty.Value) return;
            Heading(x,ref y,w,title);
            if(entries.Count==0) Pair(x,ref y,w,H.T("none"),"—",ink:"ink-3");
            else
            {
                bool assetRow=creatures||itemSection;
                var rowIcons=assetRow&&icons.Value?entries.Select(e=>assets.Icon(e.Name,creatures)).ToArray():null;
                bool reserveIcon=rowIcons!=null && rowIcons.Any(FarmDisplayAssets.CanDrawIcon);
                for(int n=0;n<entries.Count;n++)
                {
                    var e=entries[n];
                    string name=assetRow?assets.Name(e.Name,creatures,localized.Value):e.Name;
                    Pair(x,ref y,w,name,"×"+e.Count,reserveIcon?rowIcons[n]:null,reserveIcon);
                }
            }
            if(more>0) More(x,ref y,w,H.T("types.more",more));
        }
        private void DrawFarm(FarmStatsSnapshot.Farm f,float y,float width)
        {
            float h=FarmHeight(f);
            H.Tile(new Rect(0,y,width,h),"surface-2","line-control");
            float x=H.PadX,w=width-2*x;
            string sector=H.T("sector")+" "+f.Sector;
            bool folded=collapsed.Contains(f.Sector);
            string title=string.IsNullOrEmpty(f.Name)?f.Mode.ToUpperInvariant():f.Name;
            float b=Mathf.Max(H.S("min-target"),H.ControlH);
            H.Label(new Rect(x,y+H.PadY,w-b-H.Gap,22),title,H.Style("display","h4","accent-ink"));
            H.Label(new Rect(x,y+H.PadY+22,w-b-H.Gap,18),string.IsNullOrEmpty(f.Name)?sector:f.Mode.ToUpperInvariant()+" · "+sector,H.Style("data","caption","ink-3"));
            if(H.Button(new Rect(x+w-b,y+(FarmHead-b)/2,b,b),"farm:"+f.Sector,folded?"+":"−",H.T(folded?"expand":"collapse"),focus))
            {if(folded) collapsed.Remove(f.Sector);else collapsed.Add(f.Sector);}
            if(folded) return;
            y+=FarmHead;
            H.Rule(new Rect(x,y-2,w,1));
            if(panelMode.Value==PanelMode.Detailed)
            {
                Pair(x,ref y,w,H.T("loaded"),H.T(f.Loaded=="yes"?"yes":"pending"),ink:f.Loaded=="yes"?"ok":"warn");
                Pair(x,ref y,w,H.T("objects"),f.Objects.ToString());
                Pair(x,ref y,w,H.T("owned"),f.Owned.ToString());
                Pair(x,ref y,w,H.T("instances"),f.Instances.ToString());
            }
            else Pair(x,ref y,w,H.T("objects"),f.Objects.ToString());
            Section(x,ref y,w,H.T("creatures"),Sorted(f.Creatures,true),f.MoreCreatures,true);
            DrawTaming(x,ref y,w,f);
            var spawners=new List<FarmStatsSnapshot.Entry>();
            if(f.Nests>0) spawners.Add(new FarmStatsSnapshot.Entry{Name=H.T("nests"),Count=f.Nests});
            if(f.Geysers>0) spawners.Add(new FarmStatsSnapshot.Entry{Name=H.T("geysers"),Count=f.Geysers});
            Section(x,ref y,w,H.T("spawners"),spawners,0,false);
            Section(x,ref y,w,H.T("items"),Sorted(f.Items,false),f.MoreItems,false,true);
        }
        private IEnumerable<FarmStatsSnapshot.Entry> Sorted(List<FarmStatsSnapshot.Entry> entries,bool creature)
        {
            Func<FarmStatsSnapshot.Entry,string> name=e=>assets.Name(e.Name,creature,localized.Value);
            return sortItems.Value
                ?entries.OrderByDescending(e=>e.Count).ThenBy(name,StringComparer.CurrentCultureIgnoreCase)
                :entries.OrderBy(name,StringComparer.CurrentCultureIgnoreCase);
        }
        private string Status(out string ink)
        {
            ink="ink-3";
            if(!integration.Value) return H.T("status.disabled");
            if(world!=null && world.IsServer()) return H.T("status.local");
            if(failed) {ink="danger";return H.T("status.error");}
            if(disabled) {ink="warn";return H.T("status.denied");}
            if(pending && string.IsNullOrEmpty(body)) {ink="info";return H.T("status.loading");}
            if(!supported) return H.T("status.unsupported");
            ink="ok";
            return H.T("status.connected",Mathf.Max(0,Mathf.FloorToInt(Time.realtimeSinceStartup-lastReply)));
        }
        private string[] ToolbarLabels()=>new[]{
            H.T(panelMode.Value==PanelMode.Detailed?"detailed":"compact"),
            H.T(showEmpty.Value?"empty.show":"empty.hide"),
            H.T(sortItems.Value?"sort.count":"sort.name")
        };
        private int ToolbarCols(float w,string[] labels)
        {
            var style=H.Style("display","body");
            for(int cols=3;cols>=1;cols--)
            {
                float bw=(w-(cols-1)*H.Gap)/cols;
                if(labels.All(s=>style.CalcSize(new GUIContent(s)).x+16<=bw)) return cols;
            }
            return 1;
        }
        private float ToolbarHeight(int cols)=>(float)Math.Ceiling(3d/cols)*(H.ControlH+H.Gap);
        private void Toolbar(float w,ref float y,string[] labels,int cols)
        {
            float bw=(w-(cols-1)*H.Gap)/cols;
            string[] ids={"mode","empty","sort"};
            for(int n=0;n<3;n++)
            {
                int row=n/cols,col=n%cols;
                var r=new Rect(col*(bw+H.Gap),y+row*(H.ControlH+H.Gap),bw,H.ControlH);
                if(H.Button(r,ids[n],labels[n],labels[n],focus,n==0?panelMode.Value==PanelMode.Detailed:n==1?showEmpty.Value:sortItems.Value))
                {
                    if(n==0) panelMode.Value=panelMode.Value==PanelMode.Detailed?PanelMode.Compact:PanelMode.Detailed;
                    else if(n==1) showEmpty.Value=!showEmpty.Value;
                    else sortItems.Value=!sortItems.Value;
                    scroll=Vector2.zero;
                }
            }
            y+=ToolbarHeight(cols);
        }
        internal void Draw()
        {
            if(!visible || Player.m_localPlayer==null) return;
            float w=H.S("window-w");
            // Prefer a ladder width and preserve the requested type scale; the body scrolls.
            if(Screen.width< (w+16)*H.Scale) w=H.S("window-w-narrow");
            float factor=Mathf.Min(H.Scale,(Screen.width-16f)/w);
            if(factor<=0f) return;
            float top=Mathf.Clamp(verticalOffset.Value,8,Mathf.Max(8,Screen.height-180*factor));
            float h=Mathf.Min(H.S("content-max"),(Screen.height-top-12f)/factor);
            if(h<130) return;
            float offset=Mathf.Clamp(horizontalOffset.Value,8,Mathf.Max(8,Screen.width-w*factor-8));
            float left=position.Value==PanelPosition.Left?offset:Screen.width-w*factor-offset;
            var old=GUI.color;var content=GUI.contentColor;var bg=GUI.backgroundColor;var matrix=GUI.matrix;
            try
            {
                GUI.matrix=Matrix4x4.TRS(new Vector3(left,top,0),Quaternion.identity,new Vector3(factor,factor,1));
                GUI.color=GUI.contentColor=GUI.backgroundColor=Color.white;
                focus.Begin();
                H.Window(new Rect(0,0,w,h));
                float pad=H.PadX+4;
                H.Label(new Rect(pad,pad,w-2*pad,24),H.T("title"),H.Style("display","h4","accent-ink"));
                string status=Status(out var ink);
                var statusStyle=H.Style("text","small",ink,TextAnchor.UpperLeft,false,true);
                float sh=Mathf.Max(20,statusStyle.CalcHeight(new GUIContent(status),w-2*pad)+4);
                H.Label(new Rect(pad,pad+28,w-2*pad,sh),status,statusStyle,false);
                float start=pad+28+sh+H.Gap;
                H.Rule(new Rect(pad,start-3,w-2*pad,1));
                if(!supported || string.IsNullOrEmpty(body)) return;
                var area=new Rect(pad,start,w-2*pad,h-start-pad);
                if(area.height<30) return;
                float cw=Mathf.Max(20,area.width-20);
                if(snapshot==null)
                {
                    var raw=H.Style("data","small","ink-1",TextAnchor.UpperLeft,false,true);
                    float ch=Mathf.Max(area.height-4,raw.CalcHeight(new GUIContent(body),cw-8)+40);
                    scroll=GUI.BeginScrollView(area,scroll,new Rect(0,0,cw,ch),false,true);
                    try
                    {
                        H.Label(new Rect(4,4,cw-8,25),H.T("status.raw"),H.Style("display","body","warn"));
                        H.Label(new Rect(4,32,cw-8,ch-32),body,raw,false);
                    }
                    finally {GUI.EndScrollView();}
                    return;
                }
                var labels=ToolbarLabels();
                int cols=ToolbarCols(cw,labels);
                float contentH=MetricHeight+H.Gap+ToolbarHeight(cols)+H.Gap;
                foreach(var f in snapshot.Farms) contentH+=FarmHeight(f)+H.Gap;
                if(snapshot.Farms.Count==0) contentH+=H.RowH+H.Gap;
                contentH=Mathf.Max(area.height-4,contentH);
                scroll=GUI.BeginScrollView(area,scroll,new Rect(0,0,cw,contentH),false,true);
                try
                {
                    float y=0;
                    float mw=(cw-2*H.Gap)/3;
                    Metric(new Rect(0,y,mw,MetricHeight),H.T("active"),snapshot.Active+" / "+snapshot.Limit);
                    Metric(new Rect(mw+H.Gap,y,mw,MetricHeight),H.T("waiting"),snapshot.Waiting.ToString(),snapshot.Waiting>0?"warn":null);
                    Metric(new Rect(2*(mw+H.Gap),y,mw,MetricHeight),H.T("players"),snapshot.Players.ToString());
                    y+=MetricHeight+H.Gap;
                    Toolbar(cw,ref y,labels,cols);
                    y+=H.Gap;
                    if(snapshot.Farms.Count==0)
                    {
                        H.Tile(new Rect(0,y,cw,H.RowH),"surface-1","line-hairline");
                        H.Label(new Rect(H.PadX,y,cw-2*H.PadX,H.RowH),H.T("farms.empty"),H.Style("text","body","ink-3"));
                    }
                    foreach(var f in snapshot.Farms)
                    {
                        float farmH=FarmHeight(f);
                        DrawFarm(f,y,cw);
                        y+=farmH+H.Gap;
                    }
                }
                finally {GUI.EndScrollView();}
                H.Tooltip(w,h);
            }
            finally
            {
                focus.End();GUI.matrix=matrix;GUI.color=old;GUI.contentColor=content;GUI.backgroundColor=bg;
            }
        }
        internal void Dispose() {map.Clear();assets.Clear();focus.Reset();visible=false;rpc=null;world=null;}
    }
}
