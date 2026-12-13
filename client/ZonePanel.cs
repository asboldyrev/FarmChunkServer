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
        private readonly ConfigEntry<float> scale, opacity;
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
            top = config.Bind("Panel","Top offset",20,new ConfigDescription("Distance from screen top in pixels.",new AcceptableValueRange<int>(0,400)));
            showGrid = config.Bind("Panel","Show sector grid",true,"Show neighbouring sector cells in ZoneScouter style.");
            showCounts = config.Bind("Panel","Show ZDO counts",true,"Show locally known ZDO counts, not authoritative server totals.");
            showNearest = config.Bind("Panel","Highlight nearest edge",true,"Highlight nearest boundary in Compact style.");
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
            forward = player.transform.forward;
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
                float w=style.Value==Style.Compact ? 304f : Mathf.Max(290f,(radius*2+1)*78f+20f);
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

        private static void Line(Vector2 a,Vector2 b,float thickness,Color c)
        {
            var saved=GUI.matrix;
            try
            {
                Vector2 d=b-a;
                GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,a);
                Fill(new Rect(a.x,a.y-thickness/2f,d.magnitude,thickness),c);
            }
            finally { GUI.matrix=saved; }
        }

        private void Compact(float w)
        {
            float h=showMode.Value?174:154;
            Back(w,h);
            Text(new Rect(0,3,w,21),$"Sector {zone.x}, {zone.y}",Gold,strong);
            float west=Mathf.Clamp(pos.x-center.x+32,0,64);
            float south=Mathf.Clamp(pos.z-center.z+32,0,64);
            float east=64-west,north=64-south;
            float nearest=Mathf.Min(Mathf.Min(west,east),Mathf.Min(south,north));
            Color Edge(float d)=>showNearest.Value && Mathf.Abs(d-nearest)<.001f?Gold:White;
            const float size=86;
            float x=(w-size)/2f,y=45;
            Fill(new Rect(x,y,size,size),new Color(.3f,.4f,.3f,.24f));
            Fill(new Rect(x,y,size,2),Edge(north));
            Fill(new Rect(x,y+size-2,size,2),Edge(south));
            Fill(new Rect(x,y,2,size),Edge(west));
            Fill(new Rect(x+size-2,y,2,size),Edge(east));
            Fill(new Rect(x+size/2,y,1,size),new Color(1,1,1,.14f));
            Fill(new Rect(x,y+size/2,size,1),new Color(1,1,1,.14f));
            Text(new Rect(x-22,y-20,size+44,19),$"N  {north:0.0} m",Edge(north),strong);
            Text(new Rect(1,y+size/2-11,x-4,22),$"W  {west:0.0} m",Edge(west),normal);
            Text(new Rect(x+size+3,y+size/2-11,x-4,22),$"E  {east:0.0} m",Edge(east),normal);
            Text(new Rect(x-22,y+size+1,size+44,19),$"S  {south:0.0} m",Edge(south),strong);
            var p=new Vector2(x+Mathf.Clamp(west/64*size,4,size-4),y+Mathf.Clamp(north/64*size,4,size-4));
            var d=new Vector2(forward.x,-forward.z).normalized;
            if(d.sqrMagnitude<.01f) d=Vector2.up*-1;
            var side=new Vector2(-d.y,d.x);
            var tip=p+d*6; var left=p-d*4+side*4; var right=p-d*4-side*4;
            Line(left,tip,2,Green); Line(tip,right,2,Green); Line(right,left,2,Green);
            if(showMode.Value) Text(new Rect(0,151,w,20),$"64 × 64 m   ·   {mode}   ·   {radius*2+1} × {radius*2+1}",White,small);
        }
    }
}
