using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;
using FarmChunk.NativeUI;
using TMPro;
using UnityEngine.UI;
using H = FarmChunkClient.ClientUi;

namespace FarmChunkClient
{
    internal sealed class ZonePanel
    {
        internal enum Style { Compact, ZoneScouter }
        private readonly ConfigEntry<Style> style;
        private readonly ConfigEntry<float> markerSize;
        private readonly ConfigEntry<bool> vanillaMarker, showY, decimalHeight;
        private float seaLevel;
        private bool seaLevelKnown;
        private static readonly System.Reflection.FieldInfo WaterLevelField = HarmonyLib.AccessTools.Field(typeof(ZoneSystem), "m_waterLevel");
        private UnityEngine.UI.Image mapMarker;
        private Minimap lastMap;
        private float nextMarkerLookup;
        private readonly ConfigEntry<int> top;
        private readonly ConfigEntry<bool> showGrid, showCounts, showNearest, showMode;
        private readonly ManualLogSource log;
        private readonly Dictionary<Vector2s,int> counts = new Dictionary<Vector2s,int>();
        private readonly List<ZDO> scratch = new List<ZDO>();
        private Vector3 pos, center, forward;
        private Vector2s zone;
        private int radius;
        private string mode;
        private float refresh;
        private bool countFailed, ready;
        private ZDOMan lastManager;
        internal ZonePanel(ConfigFile config, ManualLogSource logger)
        {
            log = logger;
            style = config.Bind("Panel","Style",Style.Compact,"Compact or ZoneScouter.");
            top = config.Bind("Panel","Top offset",20,new ConfigDescription("Distance from screen top in pixels.",new AcceptableValueRange<int>(0,400)));
            showGrid = config.Bind("Panel","Show sector grid",true,"Show neighbouring sector cells in ZoneScouter style.");
            showCounts = config.Bind("Panel","Show ZDO counts",true,"Show locally known ZDO counts, not authoritative server totals.");
            showNearest = config.Bind("Panel","Highlight nearest edge",true,"Highlight nearest boundary in Compact style.");
            markerSize = config.Bind("Panel","Player marker size",20f,new ConfigDescription("Arrow size in panel pixels.",new AcceptableValueRange<float>(10f,32f)));
            vanillaMarker = config.Bind("Panel","Use vanilla player marker",true,"Reuse the minimap player arrow when available; otherwise draw a yellow arrow.");
            showY = config.Bind("Panel","Show Y coordinate",true,"Show absolute world Y below sea-relative height in Compact style.");
            decimalHeight = config.Bind("Panel","Show height decimal",true,"Show one decimal place for height and Y; false rounds to whole metres.");
            showMode = config.Bind("Panel","Show display mode",true,"Show render mode and grid size in Compact style.");
        }

        internal void Cycle()
        {
            style.Value = style.Value == Style.Compact ? Style.ZoneScouter : Style.Compact;
            refresh = 0f;
        }

        internal void Reset()
        {
            ready = false;
            canvas?.Visible(false);
            counts.Clear();
            refresh = 0f;
        }

        internal void Update(Player player, Vector2s nextZone, int nextRadius, string nextMode)
        {
            pos = player.transform.position;
            // The marker follows the camera heading, independently of character facing.
            var camera = Camera.main;
            var direction = camera != null ? camera.transform.forward : player.transform.forward;
            direction.y = 0f;
            if (direction.sqrMagnitude > .000001f) forward = direction.normalized;
            else if (forward.sqrMagnitude < .000001f) forward = player.transform.forward;
            seaLevelKnown = false;
            if (ZoneSystem.instance != null && WaterLevelField != null)
            {
                try
                {
                    if (WaterLevelField.GetValue(ZoneSystem.instance) is float water && !float.IsNaN(water) && !float.IsInfinity(water))
                    { seaLevel = water; seaLevelKnown = true; }
                }
                catch (Exception) { /* unavailable in this game version; do not invent sea level */ }
            }
            if (!ready || !zone.Equals(nextZone) || radius != nextRadius) refresh = 0f;
            zone = nextZone;
            center = ZoneSystem.GetZonePos(zone);
            radius = nextRadius;
            mode = nextMode;
            ready = true;
            if (lastManager != ZDOMan.instance)
            {
                lastManager = ZDOMan.instance;
                countFailed = false;
                refresh = 0f;
                counts.Clear();
            }
            if (style.Value != Style.ZoneScouter || !showCounts.Value || countFailed || lastManager == null) return;
            if (Time.unscaledTime < refresh) return;
            refresh = Time.unscaledTime + 1f;
            try
            {
                counts.Clear();
                int r = showGrid.Value ? radius : 0;
                for (int x=-r;x<=r;x++)
                for (int z=-r;z<=r;z++)
                {
                    var sector = new Vector2s(zone.x+x,zone.y+z);
                    scratch.Clear();
                    lastManager.FindSectorObjects(sector,new SimulationDistance(0,0),scratch);
                    int n=0;
                    foreach (var obj in scratch)
                        if (obj != null && obj.GetSector().Equals(sector)) n++;
                    counts[sector]=n;
                }
            }
            catch(Exception e)
            {
                counts.Clear();
                countFailed=true;
                log.LogWarning("Panel ZDO counts unavailable: "+e.Message);
            }
        }

        private string Count(Vector2s sector) => counts.TryGetValue(sector,out var n) ? n.ToString() : "—";

        private UiCanvas canvas;
        private RectTransform window,marker;
        private Image playerImage;
        private Image[] edges;
        private TextMeshProUGUI[] directions;
        private TextMeshProUGUI sectorText,heightText,absoluteText,typeText,sizeText,xText,yText,zText,countText;
        private readonly Dictionary<Vector2s,TextMeshProUGUI> gridLabels=new Dictionary<Vector2s,TextMeshProUGUI>();
        private string revision="";
        private float nextDisplay;
        private Ui U=>H.UI;

        private RectTransform Tile(Transform parent,string label,out TextMeshProUGUI value)
        {
            var tile=U.Panel(parent,"Value "+label,Surface.Card);U.Vertical(tile,6,2);Ui.Flexible(tile);
            U.Text(tile,label,TextRole.Caption,Tone.Muted);
            value=U.Text(tile,"",TextRole.Data,Tone.Ink,TextAlignmentOptions.MidlineLeft,true,true);
            return tile;
        }
        private TextMeshProUGUI At(Transform parent,float x,float y,float w,float h)
        {
            var text=U.Text(parent,"",TextRole.Caption,Tone.Ink,TextAlignmentOptions.Center,false,true);
            Ui.Place(text.rectTransform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),x,y,w,h);
            return text;
        }
        private Image Line(Transform parent,Vector2 a,Vector2 b,Vector2 min,Vector2 max)
        {
            var r=Ui.Node(parent,"Grid line");r.anchorMin=a;r.anchorMax=b;r.offsetMin=min;r.offsetMax=max;
            var img=r.gameObject.AddComponent<Image>();img.raycastTarget=false;img.color=U.C(Tone.Border);return img;
        }
        private void BuildCompact()
        {
            U.Horizontal(window,U.M.Gap,U.M.Padding+3);
            // Diagram and labels are separate from the information list. North is up.
            var map=Ui.Node(window,"Sector diagram");Ui.Size(map,236,150,0);
            var square=U.Panel(map,"Sector boundary",Surface.Track);
            Ui.Place(square,new Vector2(.5f,.5f),new Vector2(.5f,.5f),0,0,108,108);
            Line(square,new Vector2(.5f,0),new Vector2(.5f,1),new Vector2(-.5f,0),new Vector2(.5f,0));
            Line(square,new Vector2(0,.5f),new Vector2(1,.5f),new Vector2(0,-.5f),new Vector2(0,.5f));
            edges=new[]{
                Line(square,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-2),Vector2.zero),
                Line(square,new Vector2(1,0),new Vector2(1,1),new Vector2(-2,0),Vector2.zero),
                Line(square,Vector2.zero,new Vector2(1,0),Vector2.zero,new Vector2(0,2)),
                Line(square,Vector2.zero,new Vector2(0,1),Vector2.zero,new Vector2(2,0))
            };
            directions=new[]{At(map,0,65,136,20),At(map,87,0,63,38),At(map,0,-65,136,20),At(map,-87,0,63,38)};
            // E/W labels can wrap if a localized unit is wider than the slot.
            directions[1].enableWordWrapping=directions[3].enableWordWrapping=true;
            directions[1].overflowMode=directions[3].overflowMode=TextOverflowModes.Overflow;
            marker=Ui.Node(square,"Player marker");
            playerImage=U.Paint(marker,Surface.Marker);playerImage.preserveAspect=true;
            var info=U.Stack(window,"Sector values",0,3);Ui.Flexible(info);
            Tile(info,H.T("sector"),out sectorText);
            var elevation=Tile(info,H.T("height"),out heightText);
            if(showY.Value)absoluteText=U.Text(elevation,"",TextRole.Caption,Tone.Muted);
            if(showMode.Value)
            {
                var modeRow=U.Row(info,"Display",3);
                Tile(modeRow,H.T("grid.type"),out typeText);
                // The two-column list keeps enough width for translated labels;
                // grid size is below rather than in a cramped second column.
                Tile(info,H.T("grid.size"),out sizeText);
            }
        }
        private void BuildClassic()
        {
            U.Vertical(window,U.M.Padding+4);
            var coords=U.Row(window,"Coordinates");
            Tile(coords,"X",out xText);Tile(coords,"Y",out yText);Tile(coords,"Z",out zText);
            var info=U.Row(window,"Sector");
            Tile(info,H.T("sector"),out sectorText);
            if(showCounts.Value)Tile(info,H.T("zdo"),out countText);
            if(!showGrid.Value||radius==0)return;
            int n=2*radius+1;
            for(int row=0;row<n;row++)
            {
                var line=U.Row(window,"Grid row",3);
                for(int col=0;col<n;col++)
                {
                    var sector=new Vector2s(zone.x+row-radius,zone.y+col-radius);
                    bool here=sector.Equals(zone);
                    var cell=U.Panel(line,"Sector cell",here?Surface.Button:Surface.Card);Ui.Flexible(cell);U.Vertical(cell,3,2);
                    if(here)U.Rule(cell,Tone.Accent);
                    if(showCounts.Value)
                    {
                        var count=U.Text(cell,"",TextRole.Data,here?Tone.Accent:Tone.Ink,TextAlignmentOptions.Center,false,true);
                        Ui.Size(count.rectTransform,h:U.M.Row);
                        gridLabels[sector]=count;
                    }
                    var coord=U.Text(cell,sector.x+","+sector.y,TextRole.Caption,here?Tone.Accent:Tone.Muted,TextAlignmentOptions.Center,false);
                    Ui.Size(coord.rectTransform,h:20);
                }
            }
        }
        private void Build(float width)
        {
            Ui.Clear(canvas.Root);
            gridLabels.Clear();
            marker=null;playerImage=null;edges=null;directions=null;
            sectorText=heightText=absoluteText=typeText=sizeText=xText=yText=zText=countText=null;
            window=U.Panel(canvas.Root,"Zone information",Surface.Window,H.Alpha);
            Ui.Place(window,new Vector2(.5f,1),new Vector2(.5f,1),0,0,width,250);
            if(style.Value==Style.Compact)BuildCompact();else BuildClassic();
            RefreshView();
            Canvas.ForceUpdateCanvases();LayoutRebuilder.ForceRebuildLayoutImmediate(window);
            window.sizeDelta=new Vector2(width,Mathf.Max(80,LayoutUtility.GetPreferredHeight(window)));
            Canvas.ForceUpdateCanvases();
        }
        private string Distance(string key,float d)=>H.T("direction."+key)+" "+d.ToString("0.0")+" "+H.T("unit.m");
        private void RefreshView()
        {
            Ui.Set(sectorText,zone.x+", "+zone.y);
            if(style.Value==Style.ZoneScouter)
            {
                Ui.Set(xText,pos.x.ToString("0"));Ui.Set(yText,pos.y.ToString("0"));Ui.Set(zText,pos.z.ToString("0"));
                Ui.Set(countText,Count(zone));
                foreach(var e in gridLabels)Ui.Set(e.Value,Count(e.Key));
                return;
            }
            Ui.Set(heightText,seaLevelKnown?HeightNumber(pos.y-seaLevel,true)+" "+H.T("unit.m"):"—");
            Ui.Set(absoluteText,"Y: "+HeightNumber(pos.y,false));
            string display=H.T("mode."+(mode??"").ToLowerInvariant());
            Ui.Set(typeText,string.IsNullOrEmpty(display)?mode:display);
            Ui.Set(sizeText,(radius*2+1)+" × "+(radius*2+1));
            if(directions==null)return;
            float west=Mathf.Clamp(pos.x-center.x+32,0,64),south=Mathf.Clamp(pos.z-center.z+32,0,64);
            float[] distances={64-south,64-west,south,west};
            string[] keys={"n","e","s","w"};
            float nearest=Mathf.Min(Mathf.Min(distances[0],distances[1]),Mathf.Min(distances[2],distances[3]));
            for(int n=0;n<4;n++)
            {
                bool near=showNearest.Value&&Mathf.Abs(distances[n]-nearest)<.001f;
                Ui.Set(directions[n],Distance(keys[n],distances[n]));directions[n].color=U.C(near?Tone.Accent:Tone.Ink);
                edges[n].color=U.C(near?Tone.Accent:Tone.Border);
            }
        }
        private void UpdateMarker()
        {
            if(marker==null||playerImage==null)return;
            float x=Mathf.Clamp01((pos.x-center.x+32)/64),z=Mathf.Clamp01((pos.z-center.z+32)/64);
            marker.anchorMin=marker.anchorMax=new Vector2(x,z);marker.pivot=new Vector2(.5f,.5f);
            marker.anchoredPosition=Vector2.zero;marker.sizeDelta=Vector2.one*markerSize.Value;
            marker.localRotation=Quaternion.Euler(0,0,-Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg);
            var source=vanillaMarker.Value?FindMapMarker():null;
            var sprite=source!=null&&source.sprite!=null?source.sprite:U.Theme.Art(Surface.Marker);
            if(playerImage.sprite!=sprite)playerImage.sprite=sprite;
            playerImage.color=source!=null?new Color(source.color.r,source.color.g,source.color.b,1):Color.white;
        }
        internal void Render(bool visible)
        {
            if(!ready||!visible){canvas?.Visible(false);return;}
            if(canvas==null)canvas=new UiCanvas("FarmChunk zone HUD",105,false);
            canvas.Visible(true);
            float factor=canvas.Scale(H.Scale),sw=Screen.width/factor,sh=Screen.height/factor;
            float width=Mathf.Min(sw-16,style.Value==Style.ZoneScouter&&radius==2?560:U.Theme.HudWidth);
            if(width<330){canvas.Visible(false);return;}
            string state=H.Revision+"|"+style.Value+"|"+width+"|"+radius+"|"+showGrid.Value+"|"+showCounts.Value+"|"+showY.Value+"|"+showMode.Value+
                (style.Value==Style.ZoneScouter?"|"+zone.x+","+zone.y:"");
            if(window==null||revision!=state)
            {
                Build(width);revision=state;nextDisplay=0;
            }
            if(Time.unscaledTime>=nextDisplay){nextDisplay=Time.unscaledTime+.1f;RefreshView();}
            float h=window.sizeDelta.y;
            // Keep the entire overlay in bounds even at unusually high interface scales.
            float topOffset=Mathf.Clamp(top.Value/factor,8,Mathf.Max(8,sh-h-8));
            Ui.Place(window,new Vector2(.5f,1),new Vector2(.5f,1),0,-topOffset,width,h);
            UpdateMarker();
        }

        // Game-owned minimap sprite; do not mutate or destroy it.
        private UnityEngine.UI.Image FindMapMarker()
        {
            var map=Minimap.instance;
            if(lastMap!=map) { lastMap=map; mapMarker=null; nextMarkerLookup=0; }
            if(mapMarker!=null && mapMarker.sprite!=null) return mapMarker;
            if(map==null || Time.unscaledTime<nextMarkerLookup) return null;
            nextMarkerLookup=Time.unscaledTime+5f;
            foreach(var name in new[]{"m_smallPlayerMarker","m_largePlayerMarker"})
            {
                var field=HarmonyLib.AccessTools.Field(typeof(Minimap),name);
                var value=field?.GetValue(map);
                var component=value as Component;
                var go=value as GameObject;
                var image=value as UnityEngine.UI.Image;
                if(image==null && component!=null) image=component.GetComponent<UnityEngine.UI.Image>() ?? component.GetComponentInChildren<UnityEngine.UI.Image>(true);
                if(image==null && go!=null) image=go.GetComponent<UnityEngine.UI.Image>() ?? go.GetComponentInChildren<UnityEngine.UI.Image>(true);
                if(image!=null && image.sprite!=null) { mapMarker=image; return image; }
            }
            return null;
        }

        private string HeightNumber(float value,bool signed)
        {
            // Round before formatting to avoid negative zero.
            float factor=decimalHeight.Value?10f:1f;
            float rounded=Mathf.Round(value*factor)/factor;
            if(rounded==0f) rounded=0f;
            string format=decimalHeight.Value?"0.0":"0";
            return (signed && rounded>0f?"+":"")+rounded.ToString(format,System.Globalization.CultureInfo.InvariantCulture);
        }

        internal void Dispose(){canvas?.Dispose();canvas=null;}
    }
}
