using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;
using ValheimModCore;
using ValheimModCore.UI;
using TMPro;
using UnityEngine.UI;
using FarmChunk.Shared;
using H = FarmChunkClient.ClientUi;

namespace FarmChunkClient
{
    internal sealed class ServerStatsPanel
    {
        private const string Request="FCS_StatsRequest_v1", Response="FCS_StatsResponse_v1";
        private const int Protocol=1;
        private enum PanelMode { Detailed, Compact }
        private enum PanelPosition { Left, Right }
        private readonly ConfigEntry<PanelPosition> position;
        private readonly ConfigEntry<int> horizontalOffset, verticalOffset,scale;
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
        private UiCanvas canvas;
        private RectTransform window;
        private Ui.Scrolling scrolling;
        private TextMeshProUGUI statusText;
        private FarmStatsSnapshot renderedSnapshot;
        private string renderedKey="",renderedRaw="";
        private bool dirty=true,resetScroll=true;
        private readonly Dictionary<string,List<UiComponents.ProgressControl>> tamingBars=
            new Dictionary<string,List<UiComponents.ProgressControl>>(StringComparer.Ordinal);
        internal ServerStatsPanel(ConfigFile config,ManualLogSource logger)
        {
            log=logger;
            integration=config.Bind("Server integration","Enabled",true,"Enable optional stats discovery on first opening the F2 panel. False sends no requests.");
            panelMode=config.Bind("Server integration","Panel mode",PanelMode.Detailed,"Detailed shows all fields; Compact omits ownership and instance metrics.");
            showEmpty=config.Bind("Server integration","Show empty sections",true,"Show empty creature, production, spawner and ground item sections; false hides them.");
            sortItems=config.Bind("Server integration","Sort ground items by count",true,"Sort both creatures and items by descending quantity; false sorts their displayed names alphabetically. Existing key retained.");
            localized=config.Bind("Server integration","Localized names",true,"Use game-language item and creature names when available.");
            icons=config.Bind("Server integration","Show icons",true,"Use item icons and creature trophy icons when available.");
            mapPins=config.Bind("Server integration","Show farms on map",true,"Temporary centre pins on the large map. Discovery may occur on first opening the map.");
            position=config.Bind("Server integration","Panel position",PanelPosition.Right,"Left or right side of the screen.");
            horizontalOffset=config.Bind("Server integration","Panel horizontal offset",18,new ConfigDescription("Distance from side edge.",new AcceptableValueRange<int>(0,500)));
            verticalOffset=config.Bind("Server integration","Panel vertical offset",90,new ConfigDescription("Distance from top edge.",new AcceptableValueRange<int>(0,500)));
            scale=config.Bind("Server integration","Panel scale percent",100,new ConfigDescription("Relative to Core interface scale",new AcceptableValueRange<int>(75,150)));
            key=config.Bind("Keys","Server statistics",new KeyboardShortcut(KeyCode.F2),"Optional farm panel hotkey; F2 also toggles vanilla debug UI.");
        }
        internal void Register(ModRegistration registration,SettingsSection keys)
        {
            var s=registration.AddSection(()=>H.L("Farm statistics","Статистика ферм","Farmstatistik"));
            s.AddAction(()=>H.L("Toggle farm statistics window","Открыть / закрыть статистику ферм","Farmstatistik umschalten"),Toggle);
            s.AddToggle(integration,()=>H.L("Server statistics integration","Интеграция с сервером","Serverstatistik aktivieren"));
            s.AddChoice(panelMode,()=>H.L("Detail level","Детализация","Detailstufe"),new[]{PanelMode.Detailed,PanelMode.Compact},m=>H.T(m==PanelMode.Detailed?"detailed":"compact"));
            s.AddToggle(showEmpty,()=>H.L("Show empty sections","Показывать пустые разделы","Leere Abschnitte anzeigen"));
            s.AddToggle(localized,()=>H.L("Game-language names","Названия на языке игры","Spielsprachige Namen"));
            s.AddToggle(icons,()=>H.L("Show icons","Показывать иконки","Symbole anzeigen"));
            s.AddToggle(mapPins,()=>H.L("Show farms on map","Фермы на карте","Farmen auf Karte"));
            s.AddChoice(position,()=>H.L("Panel position","Расположение панели","Fensterposition"),new[]{PanelPosition.Left,PanelPosition.Right},p=>p==PanelPosition.Left?H.L("Left","Слева","Links"):H.L("Right","Справа","Rechts"));
            s.AddSlider(scale,()=>H.L("Panel scale (relative)","Масштаб панели (относительный)","Fenstergröße (relativ)"),75,150,v=>v+"%");
            s.AddSlider(horizontalOffset,()=>H.L("Horizontal offset","Горизонтальный отступ","Horizontaler Abstand"),0,500,v=>v+" px");
            s.AddSlider(verticalOffset,()=>H.L("Vertical offset","Вертикальный отступ","Vertikaler Abstand"),0,500,v=>v+" px");
            keys.AddHotkey("statistics",key,()=>H.L("Toggle farm statistics","Статистика ферм","Farmstatistik umschalten"),Toggle);
        }
        private void Toggle(){visible=!visible;dirty=resetScroll=true;}
        private void Reset(ZNet net,ZRpc connection)
        {
            map.Clear();assets.Clear();collapsed.Clear();dirty=resetScroll=true;canvas?.Visible(false);
            world=net;rpc=connection;visible=false;
            attempted=supported=disabled=pending=failed=false;
            sent=lastReply=next=0;body="";snapshot=null;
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
                FarmStatsSnapshot.TryParse(body,out var incoming);
                if(incoming!=null)
                {
                    // 0.2.0 has no trailing names field. End-of-package is expected there.
                    try
                    {
                        incoming.ApplyNames(result.ReadString());
                        incoming.ApplyTaming(result.ReadString());
                        incoming.ApplyProduction(result.ReadString());
                    }
                    catch(System.IO.EndOfStreamException) {} catch(System.IO.IOException) {} catch(ArgumentException) {}
                }
                // Retain the current snapshot identity if no displayed data changed.
                // The freshness label still updates on every accepted response.
                if(!FarmStatsSnapshot.SameContent(snapshot,incoming))snapshot=incoming;
                lastReply=Time.realtimeSinceStartup;
            }
            catch(Exception e) { if(!failed) log.LogWarning("Optional server statistics response: "+e.Message);failed=true;pending=false; }
        }
        private Ui U=>H.UI;
        private string Status(out Tone tone)
        {
            tone=Tone.Muted;
            if(!integration.Value)return H.T("status.disabled");
            if(world!=null&&world.IsServer())return H.T("status.local");
            if(failed){tone=Tone.Danger;return H.T("status.error");}
            if(disabled){tone=Tone.Warning;return H.T("status.denied");}
            if(pending&&string.IsNullOrEmpty(body)){tone=Tone.Accent;return H.T("status.loading");}
            if(!supported)return H.T("status.unsupported");
            tone=Tone.Success;return H.T("status.connected",Mathf.Max(0,Mathf.FloorToInt(Time.realtimeSinceStartup-lastReply)));
        }
        private void Metric(Transform parent,string name,string value,Tone tone=Tone.Ink)
            =>U.Metric(parent,name,value,tone);
        private UiComponents.ProgressControl Pair(Transform parent,string name,string value,Sprite icon=null,bool reserve=false,Tone tone=Tone.Ink,int? percent=null)
        {
            var item=Ui.Node(parent,"Data row");
            var img=U.Paint(item,Surface.Row);
            // Alternating rows without a border on every entry.
            img.color=parent.childCount%2==0?new Color(.90f,.90f,.90f,1):Color.white;
            U.Vertical(item,0,3);
            var row=U.Row(item,"Value",U.M.Gap,5);
            Ui.Size(row,flexW:1).minHeight=U.M.Row;
            U.Icon(row,icon,reserve);
            var label=U.Text(row,name,TextRole.Body,Tone.Ink);
            Ui.Flexible(label.rectTransform);
            var number=U.Text(row,value,TextRole.Data,tone,TextAlignmentOptions.MidlineRight,true,true);
            var e=Ui.Size(number.rectTransform);
            e.minWidth=46;e.preferredWidth=Mathf.Min(156,Mathf.Max(46,number.GetPreferredValues(value).x+3));
            if(percent.HasValue)
            {
                var inset=U.Stack(item,"Progress inset",UiLayout.CompactPadding,0);
                return U.ProgressBar(inset,percent.Value/100f,height:18);
            }
            return null;
        }
        private void Heading(Transform parent,string label)
        {
            var head=U.Stack(parent,"Section header",0,3);
            U.Text(head,label,TextRole.Body,Tone.Accent,strong:true);
            U.Rule(head);
        }
        private void Note(Transform parent,string label)=>U.Text(parent,label,TextRole.Caption,Tone.Muted);
        private void Section(Transform parent,string title,IEnumerable<FarmStatsSnapshot.Entry> list,int more,bool creature,bool item=false)
        {
            var entries=list.ToList();
            if(entries.Count==0&&more==0&&!showEmpty.Value)return;
            Heading(parent,title);
            var rows=U.Stack(parent,"Rows",0,2);
            if(entries.Count==0)Pair(rows,H.T("none"),"—",tone:Tone.Muted);
            else
            {
                bool assetRow=creature||item;
                var rowIcons=assetRow&&icons.Value?entries.Select(e=>assets.Icon(e.Name,creature)).ToArray():null;
                bool reserve=rowIcons!=null&&rowIcons.Any(FarmDisplayAssets.CanDrawIcon);
                for(int n=0;n<entries.Count;n++)
                {
                    var e=entries[n];
                    var icon=reserve&&FarmDisplayAssets.CanDrawIcon(rowIcons[n])?rowIcons[n]:null;
                    Pair(rows,assetRow?assets.Name(e.Name,creature,localized.Value):e.Name,"×"+e.Count,icon,reserve);
                }
            }
            if(more>0)Note(parent,H.T("types.more",more));
        }
        private FarmStatsSnapshot.TamingEntry[] TamingEntries(FarmStatsSnapshot.Farm f)=>f.Taming.OrderByDescending(e=>e.Percent)
            .ThenBy(e=>assets.Name(e.Name,true,localized.Value),StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(e=>e.Name,StringComparer.Ordinal).ToArray();

        // The server reports groups, not individual animal IDs. Reuse bars only
        // while all non-progress data and the displayed group ordering match.
        private bool TryUpdateTaming(FarmStatsSnapshot previous,FarmStatsSnapshot incoming)
        {
            if(!FarmStatsSnapshot.SameLayout(previous,incoming))return false;
            var updates=new List<KeyValuePair<UiComponents.ProgressControl,int>>();
            for(int i=0;i<incoming.Farms.Count;i++)
            {
                var old=previous.Farms[i];var current=incoming.Farms[i];
                if(collapsed.Contains(current.Sector))continue;
                var before=TamingEntries(old);var after=TamingEntries(current);
                if(after.Length==0)continue;
                if(!tamingBars.TryGetValue(current.Sector,out var bars)||bars.Count!=after.Length)return false;
                for(int n=0;n<after.Length;n++)
                {
                    if(before[n].Name!=after[n].Name||before[n].Count!=after[n].Count||
                        bars[n]==null||bars[n].Root==null)return false;
                    updates.Add(new KeyValuePair<UiComponents.ProgressControl,int>(bars[n],after[n].Percent));
                }
            }
            foreach(var update in updates)update.Key.SetValue(update.Value/100f);
            return true;
        }

        private void Taming(Transform parent,FarmStatsSnapshot.Farm f)
        {
            bool show=f.HasTamingData&&(f.Taming.Count>0||f.MoreTaming>0||
                (showEmpty.Value&&f.HasMode("Tame")));
            if(!show)return;
            Heading(parent,H.T("taming"));Note(parent,H.T("taming.note"));
            var rows=U.Stack(parent,"Taming rows",0,3);
            var entries=TamingEntries(f);
            var bars=new List<UiComponents.ProgressControl>();
            tamingBars[f.Sector]=bars;
            if(entries.Length==0)Pair(rows,H.T("taming.empty"),"—",tone:Tone.Muted);
            else
            {
                var rowIcons=icons.Value?entries.Select(e=>assets.Icon(e.Name,true)).ToArray():null;
                bool reserve=rowIcons!=null&&rowIcons.Any(FarmDisplayAssets.CanDrawIcon);
                for(int n=0;n<entries.Length;n++)
                {
                    var e=entries[n];var icon=reserve&&FarmDisplayAssets.CanDrawIcon(rowIcons[n])?rowIcons[n]:null;
                    bars.Add(Pair(rows,assets.Name(e.Name,true,localized.Value),"×"+e.Count,
                        icon,reserve,Tone.Ink,e.Percent));
                }
            }
            if(f.MoreTaming>0)Note(parent,H.T("taming.more",f.MoreTaming));
        }
        private static Tone ProductionTone(ProductionStatus status)
        {
            switch(status)
            {
                case ProductionStatus.Working:
                case ProductionStatus.Fermenting:return Tone.Success;
                case ProductionStatus.Full:
                case ProductionStatus.Ready:return Tone.Accent;
                case ProductionStatus.NoFuel:
                case ProductionStatus.NoInputOrFuel:
                case ProductionStatus.NoRoof:
                case ProductionStatus.SmokeBlocked:
                case ProductionStatus.NoWind:
                case ProductionStatus.Blocked:
                case ProductionStatus.WrongBiome:
                case ProductionStatus.NoSpace:
                case ProductionStatus.Exposed:
                case ProductionStatus.NoRoot:
                case ProductionStatus.RootDepleted:
                case ProductionStatus.NoFire:
                case ProductionStatus.Burnt:return Tone.Warning;
                default:return Tone.Muted;
            }
        }
        private void Production(Transform parent,FarmStatsSnapshot.Farm f)
        {
            if(!f.HasProductionData||(!showEmpty.Value&&f.Production.Count==0&&f.MoreProduction==0))return;
            Heading(parent,H.T("production"));
            if(f.Production.Count==0)Pair(parent,H.T("none"),"—",tone:Tone.Muted);
            var groups=f.Production.GroupBy(e=>e.Name).OrderBy(g=>assets.StationName(g.Key,localized.Value),StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(g=>g.Key,StringComparer.Ordinal).ToArray();
            if(sortItems.Value)groups=groups.OrderByDescending(g=>g.Sum(e=>(long)e.Count)).ToArray();
            var rowIcons=icons.Value?groups.Select(g=>assets.StationIcon(g.Key)).ToArray():null;
            bool reserve=rowIcons!=null&&rowIcons.Any(FarmDisplayAssets.CanDrawIcon);
            for(int n=0;n<groups.Length;n++)
            {
                var group=groups[n];
                var icon=reserve&&FarmDisplayAssets.CanDrawIcon(rowIcons[n])?rowIcons[n]:null;
                var block=U.Stack(parent,"Production type",0,2);
                Pair(block,assets.StationName(group.Key,localized.Value),"×"+group.Sum(e=>(long)e.Count),icon,reserve);
                var states=U.Stack(block,"Production states",UiLayout.CompactPadding,2);
                foreach(var e in group.OrderByDescending(e=>e.Count).ThenBy(e=>e.Status))
                {
                    Pair(states,H.T("production.state."+e.Status),"×"+e.Count,tone:ProductionTone(e.Status));
                    if(panelMode.Value!=PanelMode.Detailed)continue;
                    var details=new List<string>();
                    if(e.Queue.HasValue)details.Add(H.T("production.queue",e.Queue.Value));
                    if(e.Fuel.HasValue)details.Add(H.T("production.fuel",e.Fuel.Value.ToString("0.#",System.Globalization.CultureInfo.CurrentCulture)));
                    if(e.Output.HasValue)details.Add(H.T("production.output",e.Output.Value));
                    if(e.Min.HasValue&&e.Max.HasValue)
                        details.Add(H.T("production.progress",e.Min==e.Max?e.Min+"%":e.Min+"–"+e.Max+"%"));
                    if(details.Count>0)Note(states,string.Join(" · ",details));
                }
            }
            if(f.MoreProduction>0)Note(parent,H.T("production.more",f.MoreProduction));
        }
        private IEnumerable<FarmStatsSnapshot.Entry> Sorted(List<FarmStatsSnapshot.Entry> entries,bool creature)
        {
            Func<FarmStatsSnapshot.Entry,string> name=e=>assets.Name(e.Name,creature,localized.Value);
            return sortItems.Value?entries.OrderByDescending(e=>e.Count).ThenBy(name,StringComparer.CurrentCultureIgnoreCase)
                :entries.OrderBy(name,StringComparer.CurrentCultureIgnoreCase);
        }
        private void Farm(Transform parent,FarmStatsSnapshot.Farm f)
        {
            var card=U.Panel(parent,"Farm "+f.Sector,Surface.Card);U.Vertical(card,U.M.Padding,U.M.Gap);
            var head=U.Row(card,"Farm header");
            Ui.Size(head,flexH:0).minHeight=U.M.Control;
            var titles=U.Stack(head,"Titles",0,2);Ui.Flexible(titles);
            string title=string.IsNullOrEmpty(f.Name)?f.Mode.ToUpperInvariant():f.Name;
            U.Text(titles,title,TextRole.Title,Tone.Accent);
            Note(titles,(string.IsNullOrEmpty(f.Name)?"":f.Mode.ToUpperInvariant()+" · ")+H.T("sector")+" "+f.Sector);
            bool folded=collapsed.Contains(f.Sector);
            var fold=U.StyledButton(head,folded?"+":"−",()=>
            {
                if(collapsed.Contains(f.Sector))collapsed.Remove(f.Sector);else collapsed.Add(f.Sector);
                dirty=true;
            },height:U.M.Control);
            Ui.Size((RectTransform)fold.transform,U.M.Control,U.M.Control,0,0);
            if(folded)return;
            U.Rule(card);
            var facts=U.Stack(card,"Facts",0,2);
            if(panelMode.Value==PanelMode.Detailed)
            {
                Pair(facts,H.T("loaded"),H.T(f.Loaded=="yes"?"yes":"pending"),tone:f.Loaded=="yes"?Tone.Success:Tone.Warning);
                Pair(facts,H.T("objects"),f.Objects.ToString());
                Pair(facts,H.T("owned"),f.Owned.ToString());
                Pair(facts,H.T("instances"),f.Instances.ToString());
            }
            else Pair(facts,H.T("objects"),f.Objects.ToString());
            Section(card,H.T("creatures"),Sorted(f.Creatures,true),f.MoreCreatures,true);
            Taming(card,f);
            Production(card,f);
            var spawners=new List<FarmStatsSnapshot.Entry>();
            if(f.Nests>0)spawners.Add(new FarmStatsSnapshot.Entry{Name=H.T("nests"),Count=f.Nests});
            if(f.Geysers>0)spawners.Add(new FarmStatsSnapshot.Entry{Name=H.T("geysers"),Count=f.Geysers});
            Section(card,H.T("spawners"),spawners,0,false);
            Section(card,H.T("items"),Sorted(f.Items,false),f.MoreItems,false,true);
        }
        private void Toolbar(Transform parent)
        {
            U.StyledButton(parent,H.T(sortItems.Value?"sort.count":"sort.name"),()=>{
                sortItems.Value=!sortItems.Value;dirty=true;
            },height:U.M.Control);
        }
        private void Build(float width,float maxHeight)
        {
            float previous=resetScroll||scrolling==null||!scrolling.Scroll.vertical?1:scrolling.Scroll.verticalNormalizedPosition;
            Ui.Clear(canvas.Root);scrolling=null;statusText=null;tamingBars.Clear();
            window=U.PanelStack(canvas.Root,"Farm statistics",H.Alpha,true,U.M.Padding,U.M.Gap);
            Ui.Place(window,new Vector2(1,1),new Vector2(1,1),0,0,width,maxHeight);
            var header=U.Stack(window,"Header",0,3);
            var titleRow=U.Row(header,"Title");
            Ui.Size(titleRow,flexH:0).minHeight=U.M.Control;
            var title=U.Text(titleRow,H.T("title"),TextRole.Title,Tone.Accent,strong:true);
            Ui.Flexible(title.rectTransform);
            var close=U.IconButton(titleRow,null,()=>visible=false,size:U.M.Control,fallback:"×");
            Ui.Size((RectTransform)close.transform,U.M.Control,U.M.Control,0,0);
            statusText=U.Text(header,Status(out var tone),TextRole.Caption,tone);
            U.Rule(header);
            if(supported&&!string.IsNullOrEmpty(body))
            {
                scrolling=U.ScrollArea(window);
                // Disable Unity's automatic show/hide-and-expand cycle for this
                // self-sizing window. Decide once from the completed layout.
                scrolling.Scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.Permanent;
                scrolling.Scroll.vertical=false;
                scrolling.Scroll.verticalScrollbar.gameObject.SetActive(false);
                Ui.Stretch(scrolling.Viewport);
                var content=scrolling.Content;
                if(snapshot==null)
                {
                    U.Text(content,H.T("status.raw"),TextRole.Body,Tone.Warning);
                    U.Text(content,body,TextRole.Caption);
                }
                else
                {
                    var metrics=U.Row(content,"Metrics");
                    Metric(metrics,H.T("active"),snapshot.Active+" / "+snapshot.Limit);
                    Metric(metrics,H.T("waiting"),snapshot.Waiting.ToString(),snapshot.Waiting>0?Tone.Warning:Tone.Ink);
                    Metric(metrics,H.T("players"),snapshot.Players.ToString());
                    Toolbar(content);
                    if(snapshot.Farms.Count==0)Note(content,H.T("farms.empty"));
                    foreach(var f in snapshot.Farms)Farm(content,f);
                }
            }
            // Measure at full width first, with the scrollbar disabled. If
            // content fits, it stays disabled even during later layout passes.
            Canvas.ForceUpdateCanvases();
            FitWindow(width,maxHeight);
            if(scrolling!=null)
            {
                float contentHeight=LayoutUtility.GetPreferredHeight(scrolling.Content);
                bool needsScroll=contentHeight>scrolling.Viewport.rect.height+1f;
                scrolling.Scroll.vertical=needsScroll;
                scrolling.Scroll.verticalScrollbar.gameObject.SetActive(needsScroll);
                // Reserve the bar width only for truly overflowing content.
                Ui.Stretch(scrolling.Viewport,right:needsScroll?14:0);
                if(needsScroll)FitWindow(width,maxHeight);
                Canvas.ForceUpdateCanvases();
                scrolling.Scroll.StopMovement();
                scrolling.Scroll.verticalNormalizedPosition=needsScroll?Mathf.Clamp01(previous):1;
            }
            resetScroll=false;
        }
        private void FitWindow(float width,float maxHeight)
        {
            Canvas.ForceUpdateCanvases();
            if(scrolling!=null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(scrolling.Content);
                scrolling.Root.GetComponent<LayoutElement>().preferredHeight=Mathf.Ceil(LayoutUtility.GetPreferredHeight(scrolling.Content))+2;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(window);
            float needed=Mathf.Ceil(LayoutUtility.GetPreferredHeight(window));
            window.sizeDelta=new Vector2(width,Mathf.Clamp(needed,80,maxHeight));
            Canvas.ForceUpdateCanvases();
        }
        internal void Render()
        {
            if(!visible||Player.m_localPlayer==null){canvas?.Visible(false);return;}
            if(canvas==null)canvas=new UiCanvas("FarmChunk statistics",UiLayers.Window,true);
            canvas.Visible(true);
            float factor=canvas.Scale(H.Scale*scale.Value/100f),sw=Screen.width/factor,sh=Screen.height/factor;
            float w=Mathf.Min(U.Theme.WindowWidth,sw-24);
            float top=Mathf.Clamp(verticalOffset.Value/factor,8,Mathf.Max(8,sh-140));
            float maxHeight=Mathf.Min(U.Theme.WindowMaxHeight,sh-top-12);
            if(w<220||maxHeight<80){canvas.Visible(false);return;}
            string state=H.Revision+"|"+w+"|"+maxHeight+"|"+integration.Value+"|"+supported+"|"+disabled+"|"+failed+"|"+
                (pending&&string.IsNullOrEmpty(body))+"|"+panelMode.Value+"|"+showEmpty.Value+"|"+sortItems.Value+"|"+icons.Value+"|"+localized.Value+"|"+(world!=null&&world.IsServer());
            if(window!=null&&!dirty&&renderedKey==state&&renderedSnapshot!=snapshot&&
                !Input.GetMouseButton(0)&&TryUpdateTaming(renderedSnapshot,snapshot))
            {
                renderedSnapshot=snapshot;renderedRaw=body;
            }
            if(window==null||((dirty||renderedKey!=state||renderedSnapshot!=snapshot||(snapshot==null&&renderedRaw!=body))&&!Input.GetMouseButton(0)))
            {
                Build(w,maxHeight);renderedKey=state;renderedSnapshot=snapshot;renderedRaw=body;dirty=false;
            }
            if(window==null)return;
            float edge=Mathf.Clamp(horizontalOffset.Value/factor,8,Mathf.Max(8,sw-w-8));
            bool left=position.Value==PanelPosition.Left;
            Ui.Place(window,new Vector2(left?0:1,1),new Vector2(left?0:1,1),left?edge:-edge,-top,w,window.sizeDelta.y);
            var status=Status(out var tone);Ui.Set(statusText,status);
            if(statusText!=null)statusText.color=U.C(tone);
        }
        internal void Dispose(){map.Clear();assets.Clear();canvas?.Dispose();canvas=null;visible=false;rpc=null;world=null;}
    }
}

