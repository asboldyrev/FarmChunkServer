using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.Rendering;
using ValheimModCore;
using H = FarmChunkClient.ClientUi;

namespace FarmChunkClient
{
    [BepInPlugin("local.valheim.farmchunkclient", "FarmChunkClient", "0.8.0")]
    [BepInDependency(ModCore.Guid, ModCore.Version)]
    public sealed class ZoneOverlay : BaseUnityPlugin
    {
        private enum Display { Ground, Walls, Corners }
        private ConfigEntry<KeyboardShortcut> toggle,compassKey;
        private ModRegistration registration;
        private ConfigEntry<bool> boundaries;
        private ZonePanel panel;
        private ServerStatsPanel stats;
        private ConfigEntry<Display> mode;
        private ConfigEntry<int> radius;
        private ConfigEntry<float> height, width;
        private ConfigEntry<bool> coordinates;
        private ConfigEntry<Color> color;
        private readonly List<LineRenderer> lines = new List<LineRenderer>();
        private GameObject root;
        private Material material;
        private float next;
        private Vector2s current;
        private bool failed;

        private void Awake()
        {
            if (Application.isBatchMode) { enabled = false; return; }
            if(!ModCore.Ready){enabled=false;Logger.LogError("ValheimModCore not ready");return;}
            // New key, intentionally not the old F6 binding. No shortcut by default.
            toggle = Config.Bind("Keys","Toggle boundaries",new KeyboardShortcut(KeyCode.None),"Optional shortcut to toggle world boundaries.");
            compassKey = Config.Bind("Keys","Toggle compass",new KeyboardShortcut(KeyCode.None),"Optional shortcut to toggle the chunk compass HUD independently of world boundaries.");
            boundaries = Config.Bind("Display","Show boundaries",false,"Show world-space chunk boundaries.");
            mode = Config.Bind("Display", "Mode", Display.Ground);
            radius = Config.Bind("Display", "Grid radius", 0, new ConfigDescription("0 = current zone only; 1 = 3x3; 2 = 5x5.", new AcceptableValueRange<int>(0, 2)));
            height = Config.Bind("Display", "Wall height", 8f, new ConfigDescription("Height of posts and wall outlines in metres.", new AcceptableValueRange<float>(1f, 30f)));
            width = Config.Bind("Display", "Line width", 0.13f, new ConfigDescription("World-space line width in metres.", new AcceptableValueRange<float>(0.03f, 0.5f)));
            coordinates = Config.Bind("Display", "Show chunk HUD", true,"Show the compass and sector information independently of world boundaries.");
            color = Config.Bind("Display", "Color", new Color(0.25f, 1f, 0.65f, 0.9f));
            panel = new ZonePanel(Config, Logger);
            stats = new ServerStatsPanel(Config, Logger);
            registration=ModCore.RegisterMod("local.valheim.farmchunkclient","FarmChunk");
            var section=registration.AddSection(()=>H.L("Chunk display","Отображение чанков","Zonenanzeige"));
            section.AddToggle(boundaries,()=>H.L("Show boundaries in world","Показывать границы в мире","Grenzen in der Welt"));
            section.AddToggle(coordinates,()=>H.L("Show chunk HUD","Показывать панель чанка","Zonen-HUD anzeigen"));
            section.AddChoice(mode,()=>H.L("Boundary type","Тип границ","Grenztyp"),new[]{Display.Ground,Display.Walls,Display.Corners},m=>H.T("mode."+m.ToString().ToLowerInvariant()));
            section.AddChoice(radius,()=>H.L("Grid size","Размер сетки","Gittergröße"),new[]{0,1,2},r=>(r*2+1)+" × "+(r*2+1));
            section.AddSlider(height,()=>H.L("Wall height","Высота стен","Wandhöhe"),1f,30f,v=>v.ToString("0.0")+" m");
            section.AddSlider(width,()=>H.L("Line width","Толщина линий","Linienbreite"),.03f,.5f,v=>v.ToString("0.00")+" m");
            var keys=registration.AddSection(()=>H.L("Hotkeys","Горячие клавиши","Tastenkürzel"));
            keys.AddHotkey("boundaries",toggle,()=>H.L("Toggle boundaries","Переключить границы","Grenzen umschalten"),()=>boundaries.Value=!boundaries.Value);
            keys.AddHotkey("compass",compassKey,()=>H.L("Toggle chunk compass","Переключить компас чанка","Zonenkompass umschalten"),()=>coordinates.Value=!coordinates.Value);
            panel.Register(registration);
            stats.Register(registration,keys);
            boundaries.SettingChanged+=(s,e)=>next=0;
            radius.SettingChanged+=(s,e)=>next=0;
            mode.SettingChanged+=(s,e)=>next=0;
            width.SettingChanged+=(s,e)=>next=0;
            height.SettingChanged+=(s,e)=>next=0;
            color.SettingChanged+=(s,e)=>next=0;
            Logger.LogInfo("FarmChunkClient 0.8.0 ready; settings via ValheimModCore.");
        }

        private void Update()
        {
            stats?.Update();
            var player=Player.m_localPlayer;
            if(player==null||ZoneSystem.instance==null){HideLines();panel?.Reset();return;}
            try
            {
                var zone=ZoneSystem.GetZone(player.transform.position);
                if(!zone.Equals(current))next=0;
                current=zone;
                if(coordinates.Value)panel.Update(player,zone,radius.Value,mode.Value.ToString());else panel.Reset();
                if(!boundaries.Value||failed){HideLines();return;}
                if(Time.unscaledTime<next)return;
                next=Time.unscaledTime+1f;Rebuild();
            }
            catch(Exception ex){failed=true;HideLines();Logger.LogError(ex);}
        }
        private void HideLines(){if(root!=null)root.SetActive(false);next=0;}

        private void EnsureRoot()
        {
            if (root != null) return;
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            if (shader == null) throw new InvalidOperationException("No compatible line shader.");
            material = new Material(shader);
            root = new GameObject("FarmChunkClient local overlay");
            DontDestroyOnLoad(root);
        }

        private int used;
        private void Draw(Vector3[] points, Color tint)
        {
            LineRenderer line;
            if (used == lines.Count)
            {
                var go = new GameObject("Zone edge");
                go.transform.SetParent(root.transform, false);
                line = go.AddComponent<LineRenderer>();
                line.sharedMaterial = material;
                line.useWorldSpace = true;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.numCornerVertices = 2;
                lines.Add(line);
            }
            else line = lines[used];
            used++;
            line.gameObject.SetActive(true);
            line.startWidth = line.endWidth = width.Value;
            line.startColor = line.endColor = tint;
            line.positionCount = points.Length;
            line.SetPositions(points);
        }

        // Heightmap data rather than raycasts: buildings, players and other overlays cannot distort the grid.
        private static bool Ground(float x, float z, out Vector3 p)
        {
            p = new Vector3(x, 0f, z);
            if (!ZoneSystem.instance.GetGroundHeight(p, out float y)) return false;
            p.y = y + 0.25f;
            return true;
        }

        private void Edge(float x1, float z1, float x2, float z2, Color tint)
        {
            var points = new List<Vector3>();
            const int samples = 32;
            for (int i = 0; i <= samples; i++)
            {
                float t = i / (float)samples;
                if (Ground(Mathf.Lerp(x1,x2,t), Mathf.Lerp(z1,z2,t), out var p))
                    points.Add(p);
                else { Segment(points, tint); points.Clear(); }
            }
            Segment(points, tint);
        }

        private void Segment(List<Vector3> points, Color tint)
        {
            if (points.Count < 2) return;
            Draw(points.ToArray(), tint);
            if (mode.Value == Display.Walls)
            {
                var top = points.ConvertAll(p => p + Vector3.up * height.Value);
                Draw(top.ToArray(), tint);
            }
        }

        private void Rebuild()
        {
            EnsureRoot();
            root.SetActive(true);
            used = 0;
            int r = radius.Value;
            var c = ZoneSystem.GetZonePos(current);
            float minX = c.x - 32f - 64f * r;
            float minZ = c.z - 32f - 64f * r;
            int n = 2*r+1;
            var tint = color.Value;
            var faint = new Color(tint.r,tint.g,tint.b,tint.a*0.45f);
            for (int x=0; x<=n; x++)
            for (int z=0; z<=n; z++)
            {
                float px = minX + x*64f, pz = minZ + z*64f;
                bool corner = (x==r || x==r+1) && (z==r || z==r+1);
                if (mode.Value != Display.Ground && Ground(px,pz,out var p))
                    Draw(new[]{p,p+Vector3.up*height.Value},corner?tint:faint);
                if (mode.Value == Display.Corners) continue;
                if (x<n) Edge(px,pz,px+64f,pz,(z==r||z==r+1)&&x==r?tint:faint);
                if (z<n) Edge(px,pz,px,pz+64f,(x==r||x==r+1)&&z==r?tint:faint);
            }
            for(int i=used;i<lines.Count;i++) lines[i].gameObject.SetActive(false);
        }

        private bool uiFailed;
        private void LateUpdate()
        {
            if(uiFailed)return;
            try
            {
                stats?.Render();
                panel?.Render(coordinates.Value&&Player.m_localPlayer!=null);
            }
            catch(Exception e)
            {
                // A rendering fault must not interrupt networking or 3D boundary logic.
                uiFailed=true;stats?.Dispose();panel?.Dispose();Logger.LogError("Native UI disabled: "+e);
            }
        }

        private void OnDestroy()
        {
            stats?.Dispose();
            panel?.Dispose();
            if (root != null) Destroy(root);
            if (material != null) Destroy(material);
            registration?.Dispose();
        }
    }
}

