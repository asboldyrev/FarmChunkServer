using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.Rendering;

namespace FarmChunkClient
{
    [BepInPlugin("local.valheim.farmchunkclient", "FarmChunkClient", "0.6.0")]
    public sealed class ZoneOverlay : BaseUnityPlugin
    {
        private enum Display { Ground, Walls, Corners }
        private ConfigEntry<KeyboardShortcut> toggle, cycle, grid, panelKey;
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
        private bool visible;
        private float next;
        private Vector2s current;
        private string label = "";
        private bool failed;

        private void Awake()
        {
            if (Application.isBatchMode) { enabled = false; return; }
            ClientUi.Bind(Config);
            toggle = Config.Bind("Keys", "Toggle", new KeyboardShortcut(KeyCode.F6), "Show or hide zone boundaries.");
            cycle = Config.Bind("Keys", "Cycle mode", new KeyboardShortcut(KeyCode.F7), "Cycle ground lines, wall outlines, corner posts.");
            grid = Config.Bind("Keys", "Cycle grid", new KeyboardShortcut(KeyCode.F8), "Cycle 1x1, 3x3, 5x5 zones.");
            mode = Config.Bind("Display", "Mode", Display.Ground);
            radius = Config.Bind("Display", "Grid radius", 0, new ConfigDescription("0 = current zone only; 1 = 3x3; 2 = 5x5.", new AcceptableValueRange<int>(0, 2)));
            height = Config.Bind("Display", "Wall height", 8f, new ConfigDescription("Height of posts and wall outlines in metres.", new AcceptableValueRange<float>(1f, 30f)));
            width = Config.Bind("Display", "Line width", 0.13f, new ConfigDescription("World-space line width in metres.", new AcceptableValueRange<float>(0.03f, 0.5f)));
            coordinates = Config.Bind("Display", "Show coordinates", true);
            color = Config.Bind("Display", "Color", new Color(0.25f, 1f, 0.65f, 0.9f));
            panelKey = Config.Bind("Keys", "Cycle panel", new KeyboardShortcut(KeyCode.F9), "Switch Compact and ZoneScouter panels.");
            panel = new ZonePanel(Config, Logger);
            stats = new ServerStatsPanel(Config, Logger);
            Logger.LogInfo("FarmChunkClient 0.6.0 loaded. F6 boundaries, F7 display, F8 grid, F9 panel.");
        }

        private void Update()
        {
            stats?.Update();
            var player = Player.m_localPlayer;
            if (player == null || ZoneSystem.instance == null)
            {
                Hide(); return;
            }
            if (Chat.instance != null && Chat.instance.HasFocus()) return;
            if (toggle.Value.IsDown()) { visible = !visible; next = 0f; }
            if (cycle.Value.IsDown() && visible) { mode.Value = (Display)(((int)mode.Value + 1) % 3); next = 0f; }
            if (grid.Value.IsDown() && visible) { radius.Value = (radius.Value + 1) % 3; next = 0f; }
            if (panelKey.Value.IsDown()) panel.Cycle();
            if (!visible || failed) { Hide(); return; }
            try
            {
                var pos = player.transform.position;
                var zone = ZoneSystem.GetZone(pos);
                if (!zone.Equals(current)) next = 0f;
                current = zone;
                panel.Update(player, zone, radius.Value, mode.Value.ToString());
                var center = ZoneSystem.GetZonePos(zone);
                label = $"Zone {zone.x}, {zone.y} | {mode.Value} | {radius.Value * 2 + 1}x{radius.Value * 2 + 1}\nW {pos.x - center.x + 32f:0.0} m   E {center.x + 32f - pos.x:0.0} m   S {pos.z - center.z + 32f:0.0} m   N {center.z + 32f - pos.z:0.0} m";
                if (Time.unscaledTime < next) return;
                next = Time.unscaledTime + 1f;
                Rebuild();
            }
            catch (Exception ex) { failed = true; Hide(); Logger.LogError(ex); }
        }

        private void Hide() { if (root != null) root.SetActive(false); next = 0f; label = ""; panel?.Reset(); }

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
                panel?.Render(visible&&!failed&&coordinates.Value&&!string.IsNullOrEmpty(label)&&Player.m_localPlayer!=null);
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
            ClientUi.Dispose();
        }
    }
}
