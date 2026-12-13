using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

namespace FarmChunkClient
{
    internal sealed class ZonePanel
    {
        internal enum Style { Compact, ZoneScouter }
        private readonly ConfigEntry<Style> style;
        private readonly ConfigEntry<float> scale, opacity, markerSize, cardOpacity;
        private readonly ConfigEntry<bool> vanillaMarker, showY, decimalHeight;
        private Texture2D roundedCard;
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
        private GUIStyle normal, strong, small;
        private static readonly Color Gold = new Color(.96f,.83f,.52f);
        private static readonly Color Blue = new Color(.65f,.83f,1f);
        private static readonly Color Green = new Color(.72f,.88f,.65f);
        private static readonly Color White = new Color(.96f,.95f,.91f);
        private static readonly Color GoldBg = new Color(.43f,.39f,.28f,.83f);
        private static readonly Color BlueBg = new Color(.28f,.39f,.47f,.83f);
        private static readonly Color GreenBg = new Color(.32f,.39f,.28f,.83f);

        internal ZonePanel(ConfigFile config, ManualLogSource logger)
        {
            log = logger;
            style = config.Bind("Panel","Style",Style.Compact,"Compact or ZoneScouter.");
            scale = config.Bind("Panel","Scale",1f,new ConfigDescription("Panel scale.",new AcceptableValueRange<float>(.6f,2f)));
            opacity = config.Bind("Panel","Background opacity",.72f,new ConfigDescription("Background opacity.",new AcceptableValueRange<float>(0f,1f)));
            cardOpacity = config.Bind("Panel","Card background opacity",1f,new ConfigDescription("Opacity of the map information cards, independent of the panel background.",new AcceptableValueRange<float>(.5f,1f)));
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
            if (!ready || Event.current.type != EventType.Repaint) return;
            if (normal == null)
            {
                normal = new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleCenter, fontSize=14, fontStyle=FontStyle.Normal };
                strong = new GUIStyle(normal) { fontStyle=FontStyle.Bold };
                small = new GUIStyle(normal) { fontSize=11 };
            }
            var matrix=GUI.matrix;
            var oldColor=GUI.color;
            var content=GUI.contentColor;
            try
            {
                float w=style.Value==Style.Compact ? 390f : Mathf.Max(290f,(radius*2+1)*78f+20f);
                float factor=Mathf.Min(scale.Value,(Screen.width-16f)/w);
                GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-w*factor)/2f,top.Value,0),Quaternion.identity,new Vector3(factor,factor,1));
                GUI.color=Color.white;
                GUI.contentColor=Color.white;
                if (style.Value==Style.Compact) Compact(w); else Classic(w);
            }
            finally { GUI.matrix=matrix; GUI.color=oldColor; GUI.contentColor=content; }
        }

        private static void Fill(Rect r, Color c)
        {
            var old=GUI.color; GUI.color=c;
            GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color=old;
        }

        private void Text(Rect r,string value,Color c,GUIStyle font)
        {
            font.normal.textColor=new Color(0,0,0,.9f);
            GUI.Label(new Rect(r.x+1,r.y+1,r.width,r.height),value,font);
            font.normal.textColor=c;
            GUI.Label(r,value,font);
        }

        private void Card(Rect r,string value,Color bg,Color fg)
        {
            Fill(r,bg);
            Text(r,value,fg,strong);
        }

        private void Back(float w,float h) => Fill(new Rect(0,0,w,h),new Color(.12f,.13f,.12f,opacity.Value));

        private void Classic(float w)
        {
            int n=2*radius+1;
            bool grid=showGrid.Value && radius>0;
            float h=grid?83+n*53:80;
            Back(w,h);
            float third=(w-28)/3f;
            Card(new Rect(8,8,third,25),$"{pos.x:0} X",GoldBg,Gold);
            Card(new Rect(14+third,8,third,25),$"{pos.y:0} Y",BlueBg,Blue);
            Card(new Rect(20+2*third,8,third,25),$"{pos.z:0} Z",GreenBg,Green);
            float half=(w-22)/2f;
            Card(new Rect(8,39,showCounts.Value?half:w-16,25),$"{zone.x},{zone.y}  Sector",GoldBg,Gold);
            if(showCounts.Value) Card(new Rect(14+half,39,half,25),Count(zone)+"  ZDOs",BlueBg,Blue);
            if(grid)
            {
                float cell=(w-16-(n-1)*5)/n;
                // Same sector ordering as the provided reference: X down, Z across.
                for(int row=0;row<n;row++)
                for(int col=0;col<n;col++)
                {
                    var sector=new Vector2s(zone.x+row-radius,zone.y+col-radius);
                    float x=8+col*(cell+5), y=71+row*53;
                    bool here=sector.Equals(zone);
                    var upper=here?GoldBg:new Color(.22f,.23f,.22f,.76f);
                    var lower=here?new Color(.40f,.38f,.27f,.95f):new Color(.40f,.41f,.39f,.8f);
                    if(showCounts.Value) Card(new Rect(x,y,cell,21),Count(sector),upper,here?Gold:White);
                    Card(new Rect(x,y+(showCounts.Value?22:0),cell,22),$"{sector.x},{sector.y}",lower,White);
                }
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
            if(roundedCard!=null) UnityEngine.Object.Destroy(roundedCard);
        }

        private Texture2D RoundedCard()
        {
            if (roundedCard != null) return roundedCard;
            const int n=48;
            const float r=8f;
            roundedCard=new Texture2D(n,n,TextureFormat.RGBA32,false);
            roundedCard.filterMode=FilterMode.Bilinear;
            roundedCard.wrapMode=TextureWrapMode.Clamp;
            var pixels=new Color[n*n];
            for(int y=0;y<n;y++) for(int x=0;x<n;x++)
            {
                float dx=Mathf.Max(Mathf.Abs(x+.5f-n/2f)-(n/2f-r),0);
                float dy=Mathf.Max(Mathf.Abs(y+.5f-n/2f)-(n/2f-r),0);
                pixels[y*n+x]=new Color(1,1,1,Mathf.Clamp01(r+.5f-Mathf.Sqrt(dx*dx+dy*dy)));
            }
            roundedCard.SetPixels(pixels);
            roundedCard.Apply(false,true);
            return roundedCard;
        }

        private void InfoCard(Rect rect,string heading,string value,string detail,Color bg,Color fg)
        {
            var old=GUI.color;
            GUI.color=new Color(bg.r*.58f,bg.g*.58f,bg.b*.58f,cardOpacity.Value);
            GUI.DrawTexture(rect,RoundedCard());
            GUI.color=old;
            Text(new Rect(rect.x,rect.y+1,rect.width,15),heading,fg,small);
            if(string.IsNullOrEmpty(detail))
                Text(new Rect(rect.x,rect.y+14,rect.width,rect.height-15),value,White,strong);
            else
            {
                Text(new Rect(rect.x,rect.y+14,rect.width,20),value,White,strong);
                Text(new Rect(rect.x,rect.y+34,rect.width,15),detail,fg,small);
            }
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

        private void Compact(float w)
        {
            float h=showMode.Value?190:142;
            Back(w,h);
            float west=Mathf.Clamp(pos.x-center.x+32,0,64);
            float south=Mathf.Clamp(pos.z-center.z+32,0,64);
            float east=64-west,north=64-south;
            float nearest=Mathf.Min(Mathf.Min(west,east),Mathf.Min(south,north));
            Color Edge(float d)=>showNearest.Value && Mathf.Abs(d-nearest)<.001f?Gold:White;
            const float size=112;
            const float mapWidth=248;
            float x=(mapWidth-size)/2f,y=(h-size)/2f;
            Fill(new Rect(x,y,size,size),new Color(.3f,.4f,.3f,.24f));
            Fill(new Rect(x,y,size,2),Edge(north));
            Fill(new Rect(x,y+size-2,size,2),Edge(south));
            Fill(new Rect(x,y,2,size),Edge(west));
            Fill(new Rect(x+size-2,y,2,size),Edge(east));
            Fill(new Rect(x+size/2,y,1,size),new Color(1,1,1,.14f));
            Fill(new Rect(x,y+size/2,size,1),new Color(1,1,1,.14f));
            Text(new Rect(x-22,y-20,size+44,19),$"N  {north:0.0} m",Edge(north),strong);
            Text(new Rect(0,y+size/2-11,x-3,22),$"W {west:0.0} m",Edge(west),small);
            Text(new Rect(x+size+3,y+size/2-11,x-3,22),$"E {east:0.0} m",Edge(east),small);
            Text(new Rect(x-22,y+size+1,size+44,19),$"S  {south:0.0} m",Edge(south),strong);
            // Keep the marker centre at its real position, including near zone borders.
            var p=new Vector2(x+west/64*size,y+north/64*size);
            PlayerArrow(p);

            float cardX=mapWidth+4,cardW=w-cardX-8;
            float heightCard=showY.Value?50:36;
            float total=36+heightCard+5+(showMode.Value?82:0);
            float cy=(h-total)/2f;
            InfoCard(new Rect(cardX,cy,cardW,36),"Sector",$"{zone.x}, {zone.y}",null,GoldBg,Gold);
            cy+=41;
            InfoCard(new Rect(cardX,cy,cardW,heightCard),"Height (sea level)",
                seaLevelKnown?HeightNumber(pos.y-seaLevel,true)+" m":"—",
                showY.Value?"Y: "+HeightNumber(pos.y,false):null,BlueBg,Blue);
            cy+=heightCard+5;
            if(showMode.Value)
            {
                InfoCard(new Rect(cardX,cy,cardW,36),"Grid type",mode,null,GreenBg,Green);
                cy+=41;
                InfoCard(new Rect(cardX,cy,cardW,36),"Grid size",$"{radius*2+1} × {radius*2+1}",null,GreenBg,Green);
            }
        }
    }
}
