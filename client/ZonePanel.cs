using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;
using H = FarmChunkClient.HearthUi;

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
        private Texture2D fallbackMarker;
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

        internal void Draw()
        {
            if(!ready || Event.current.type!=EventType.Repaint) return;
            var matrix=GUI.matrix;var oldColor=GUI.color;var content=GUI.contentColor;var bg=GUI.backgroundColor;
            try
            {
                float w=style.Value==Style.Compact?H.S("window-w-wide"):radius>=2?H.S("window-w-wide"):H.S("window-w");
                float h=style.Value==Style.Compact?CompactHeight():ClassicHeight();
                float factor=Mathf.Min(H.Scale,(Screen.width-16f)/w);
                factor=Mathf.Min(factor,(Screen.height-16f)/h);
                if(factor<=0f) return;
                float topOffset=Mathf.Clamp(top.Value,8,Mathf.Max(8,Screen.height-h*factor-8));
                GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-w*factor)/2f,topOffset,0),Quaternion.identity,new Vector3(factor,factor,1));
                GUI.color=GUI.contentColor=GUI.backgroundColor=Color.white;
                H.Window(new Rect(0,0,w,h));
                if(style.Value==Style.Compact) Compact(w,h);else Classic(w,h);
            }
            finally {GUI.matrix=matrix;GUI.color=oldColor;GUI.contentColor=content;GUI.backgroundColor=bg;}
        }

        private static float TileHeight => 40+2*H.PadY;
        private static float DetailTileHeight => TileHeight+17;
        private static float MapSize => 128;
        private static float MapAreaHeight => MapSize+2*H.RowH+2*H.Gap;
        private float CompactHeight()
        {
            float cards=TileHeight+(showY.Value?DetailTileHeight:TileHeight)+H.Gap;
            if(showMode.Value) cards+=2*(TileHeight+H.Gap);
            return Mathf.Max(MapAreaHeight,cards)+2*(H.PadY+4);
        }
        private float ClassicHeight()
        {
            bool grid=showGrid.Value && radius>0;
            int n=2*radius+1;
            return 2*TileHeight+H.Gap+2*(H.PadY+4)+(grid?H.Gap+n*(2*H.RowH+H.RowGap):0);
        }
        private static void DataTile(Rect r,string heading,string value,string detail=null,bool active=false)
        {
            H.Tile(r,active?"surface-active":"surface-3",active?"line-strong":"line-hairline");
            float x=r.x+H.PadX,w=r.width-2*H.PadX,y=r.y+H.PadY;
            H.Label(new Rect(x,y,w,16),heading,H.Style("display","caption","ink-3"));
            H.Label(new Rect(x,y+17,w,22),value,H.Style("data","h4","ink-1",TextAnchor.MiddleLeft,true));
            if(!string.IsNullOrEmpty(detail))
                H.Label(new Rect(x,y+39,w,16),detail,H.Style("data","caption","ink-3"));
        }
        private void Classic(float w,float h)
        {
            int n=2*radius+1;
            bool grid=showGrid.Value && radius>0;
            float pad=H.PadX+4,y=H.PadY+4,inner=w-2*pad;
            float third=(inner-2*H.Gap)/3;
            DataTile(new Rect(pad,y,third,TileHeight),"X",pos.x.ToString("0"));
            DataTile(new Rect(pad+third+H.Gap,y,third,TileHeight),"Y",pos.y.ToString("0"));
            DataTile(new Rect(pad+2*(third+H.Gap),y,third,TileHeight),"Z",pos.z.ToString("0"));
            y+=TileHeight+H.Gap;
            float half=(inner-H.Gap)/2;
            DataTile(new Rect(pad,y,showCounts.Value?half:inner,TileHeight),H.T("sector"),zone.x+", "+zone.y,active:true);
            if(showCounts.Value) DataTile(new Rect(pad+half+H.Gap,y,half,TileHeight),H.T("zdo"),Count(zone));
            y+=TileHeight+H.Gap;
            if(!grid) return;
            float cell=(inner-(n-1)*H.RowGap)/n;
            // Keep the established ZoneScouter orientation: X down, Z across.
            for(int row=0;row<n;row++) for(int col=0;col<n;col++)
            {
                var sector=new Vector2s(zone.x+row-radius,zone.y+col-radius);
                bool here=sector.Equals(zone);
                var r=new Rect(pad+col*(cell+H.RowGap),y+row*(2*H.RowH+H.RowGap),cell,2*H.RowH);
                H.Tile(r,here?"surface-active":"surface-3",here?"line-strong":"line-hairline");
                if(here) H.Outline(r,"focus-ring",2,3);
                var numeric=H.Style("data","body",here?"accent-ink":"ink-1",TextAnchor.MiddleCenter,true);
                var coord=H.Style("data","caption","ink-3",TextAnchor.MiddleCenter);
                if(showCounts.Value)
                {
                    H.Label(new Rect(r.x+3,r.y,r.width-6,H.RowH),Count(sector),numeric);
                    H.Rule(new Rect(r.x+4,r.y+H.RowH,r.width-8,1));
                    H.Label(new Rect(r.x+3,r.y+H.RowH,r.width-6,H.RowH),sector.x+","+sector.y,coord);
                }
                else H.Label(new Rect(r.x+3,r.y,r.width-6,r.height),sector.x+","+sector.y,numeric);
            }
        }

        // The game owns its sprite and texture. Only our fallback texture is allocated and destroyed here.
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

        private Texture2D Fallback()
        {
            if(fallbackMarker!=null) return fallbackMarker;
            const int n=64;
            fallbackMarker=new Texture2D(n,n,TextureFormat.RGBA32,false);
            fallbackMarker.filterMode=FilterMode.Bilinear;
            fallbackMarker.wrapMode=TextureWrapMode.Clamp;
            // Upward yellow navigation arrow with a dark outline; supersample edges.
            var pixels=new Color[n*n];
            var poly=new[]{new Vector2(32,59),new Vector2(9,8),new Vector2(32,20),new Vector2(55,8)};
            for(int y=0;y<n;y++) for(int x=0;x<n;x++)
            {
                var p=new Vector2(x+.5f,y+.5f);
                bool inside=false; float distance=100f;
                for(int i=0,j=poly.Length-1;i<poly.Length;j=i++)
                {
                    var u=poly[j]; var v=poly[i]; var d=v-u;
                    if((u.y>p.y)!=(v.y>p.y) && p.x<(v.x-u.x)*(p.y-u.y)/(v.y-u.y)+u.x) inside=!inside;
                    distance=Mathf.Min(distance,(p-u-d*Mathf.Clamp01(Vector2.Dot(p-u,d)/d.sqrMagnitude)).magnitude);
                }
                float signed=inside?distance:-distance;
                float alpha=Mathf.Clamp01(signed+2.5f);
                var c=Color.Lerp(new Color(.12f,.09f,.02f),new Color(1f,.83f,.19f),Mathf.Clamp01(signed-1.5f));
                c.a=alpha; pixels[y*n+x]=c;
            }
            fallbackMarker.SetPixels(pixels);
            fallbackMarker.Apply(false,true);
            return fallbackMarker;
        }

        private void PlayerArrow(Vector2 p)
        {
            float size=markerSize.Value;
            var rect=new Rect(p.x-size/2,p.y-size/2,size,size);
            var saved=GUI.matrix; var old=GUI.color;
            try
            {
                // Rotate in panel-local space, then apply panel translation/scale. Avoid screen-space pivot helpers.
                float angle=Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg;
                GUI.matrix=saved*Matrix4x4.TRS(new Vector3(p.x,p.y,0),Quaternion.Euler(0,0,angle),Vector3.one)*Matrix4x4.Translate(new Vector3(-p.x,-p.y,0));
                GUI.color=Color.white;
                if(vanillaMarker.Value)
                {
                    try
                    {
                        var image=FindMapMarker();
                        var sprite=image!=null?image.sprite:null;
                        if(sprite!=null && sprite.texture!=null && (!sprite.packed || sprite.packingRotation==SpritePackingRotation.None))
                        {
                            var tex=sprite.texture; var r=sprite.textureRect;
                            var uv=new Rect(r.x/tex.width,r.y/tex.height,r.width/tex.width,r.height/tex.height);
                            float aspect=r.width/r.height;
                            var fit=aspect>=1?new Rect(rect.x,rect.center.y-size/aspect/2,size,size/aspect):new Rect(rect.center.x-size*aspect/2,rect.y,size*aspect,size);
                            GUI.color=image.color;
                            GUI.color=new Color(GUI.color.r,GUI.color.g,GUI.color.b,1f);
                            GUI.DrawTextureWithTexCoords(fit,tex,uv,true);
                            return;
                        }
                    }
                    catch(Exception) { /* packed/tight sprite or changed game API: use our own marker */ }
                }
                GUI.color=Color.white;
                GUI.DrawTexture(rect,Fallback());
            }
            finally { GUI.matrix=saved; GUI.color=old; }
        }

        internal void Dispose()
        {
            if(fallbackMarker!=null) UnityEngine.Object.Destroy(fallbackMarker);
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

        private void Compact(float w,float h)
        {
            float west=Mathf.Clamp(pos.x-center.x+32,0,64);
            float south=Mathf.Clamp(pos.z-center.z+32,0,64);
            float east=64-west,north=64-south;
            float nearest=Mathf.Min(Mathf.Min(west,east),Mathf.Min(south,north));
            bool IsNearest(float d)=>showNearest.Value && Mathf.Abs(d-nearest)<.001f;
            string EdgeToken(float d)=>IsNearest(d)?"accent":"line-control";
            string Ink(float d)=>IsNearest(d)?"accent-ink":"ink-1";
            string Distance(string key,float d)=>H.T("direction."+key)+" "+d.ToString("0.0")+" "+H.T("unit.m");
            float pad=H.PadX+4;
            float mapW=Mathf.Max(280,w*.57f);
            float size=MapSize;
            float x=pad+(mapW-pad-size)/2f,y=(h-size)/2f;
            H.Tile(new Rect(x,y,size,size),"surface-1","line-control");
            H.Rule(new Rect(x,y,size,2),EdgeToken(north));
            H.Rule(new Rect(x,y+size-2,size,2),EdgeToken(south));
            H.Rule(new Rect(x,y,2,size),EdgeToken(west));
            H.Rule(new Rect(x+size-2,y,2,size),EdgeToken(east));
            H.Rule(new Rect(x+size/2,y,1,size));
            H.Rule(new Rect(x,y+size/2,size,1));
            H.Label(new Rect(x-22,y-H.RowH,size+44,H.RowH),Distance("n",north),H.Style("data","body",Ink(north),TextAnchor.MiddleCenter,true));
            H.Label(new Rect(pad,y+size/2-H.RowH/2,x-pad-3,H.RowH),Distance("w",west),H.Style("data","caption",Ink(west),TextAnchor.MiddleCenter,true));
            H.Label(new Rect(x+size+3,y+size/2-H.RowH/2,mapW-x-size-3,H.RowH),Distance("e",east),H.Style("data","caption",Ink(east),TextAnchor.MiddleCenter,true));
            H.Label(new Rect(x-22,y+size,size+44,H.RowH),Distance("s",south),H.Style("data","body",Ink(south),TextAnchor.MiddleCenter,true));
            var p=new Vector2(x+west/64*size,y+north/64*size);
            PlayerArrow(p);

            float cardX=mapW+H.Gap,cardW=w-cardX-pad;
            float heightCard=showY.Value?DetailTileHeight:TileHeight;
            float total=TileHeight+heightCard+H.Gap+(showMode.Value?2*(TileHeight+H.Gap):0);
            float cy=(h-total)/2f;
            DataTile(new Rect(cardX,cy,cardW,TileHeight),H.T("sector"),zone.x+", "+zone.y);
            cy+=TileHeight+H.Gap;
            DataTile(new Rect(cardX,cy,cardW,heightCard),H.T("height"),
                seaLevelKnown?HeightNumber(pos.y-seaLevel,true)+" "+H.T("unit.m"):"—",
                showY.Value?"Y: "+HeightNumber(pos.y,false):null);
            cy+=heightCard+H.Gap;
            if(showMode.Value)
            {
                string key="mode."+(mode??"").ToLowerInvariant();
                string display=H.T(key);
                DataTile(new Rect(cardX,cy,cardW,TileHeight),H.T("grid.type"),string.IsNullOrEmpty(display)?mode:display);
                cy+=TileHeight+H.Gap;
                DataTile(new Rect(cardX,cy,cardW,TileHeight),H.T("grid.size"),$"{radius*2+1} × {radius*2+1}");
            }
        }
    }
}
