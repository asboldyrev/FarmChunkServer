using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using BepInEx.Configuration;
using BepInEx.Logging;
using HearthUI;
using UnityEngine;

namespace FarmChunkClient
{
    // Hearth UI is a native IMGUI renderer. No HTML, CSS, JS, browser or network font loading.
    internal static class HearthUi
    {
        internal enum LabelLanguage { Auto, English, Russian, German }
        private static ConfigEntry<Theme> theme;
        private static ConfigEntry<Density> density;
        private static ConfigEntry<LabelLanguage> language;
        private static ConfigEntry<int> scale,opacity;
        private static ConfigEntry<bool> blend;
        private static ManualLogSource log;
        private static readonly Dictionary<string,Color> colors=new Dictionary<string,Color>();
        private static readonly Dictionary<string,GUIStyle> styles=new Dictionary<string,GUIStyle>();
        private static readonly Dictionary<string,GUIStyle> masks=new Dictionary<string,GUIStyle>();
        private static readonly Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();
        private static readonly Dictionary<string,Font> fonts=new Dictionary<string,Font>();
        private static readonly List<Font> ownedFonts=new List<Font>();
        private static readonly HashSet<string> reportedMissing=new HashSet<string>();
        private static AssetBundle fontBundle;
        private static Font[] bundleFonts=new Font[0];
        private static readonly Dictionary<GUIStyle,GUIStyle> fallbackStyles=new Dictionary<GUIStyle,GUIStyle>();
        private static readonly Dictionary<Font,Dictionary<char,bool>> coverage=new Dictionary<Font,Dictionary<char,bool>>();
        private static bool fontBundleChecked;
        private static string[] installed;
        private static float languageRefresh;
        private static string gameLanguage="English";
        private static readonly System.Reflection.MethodInfo GameLanguageMethod =
            HarmonyLib.AccessTools.Method(typeof(Localization),"GetSelectedLanguage",Type.EmptyTypes);

        internal static void Bind(ConfigFile config,ManualLogSource logger)
        {
            log=logger;
            theme=config.Bind("Interface","Theme",Theme.Day,"Hearth UI day or night theme. Day is the default.");
            density=config.Bind("Interface","Density",Density.Regular,"Regular or Compact; type sizes remain the same.");
            language=config.Bind("Interface","LabelLanguage",LabelLanguage.Auto,"Auto follows the game. English, Russian or German labels; other languages fall back to English.");
            scale=config.Bind("Interface","InterfaceScale",100,new ConfigDescription("Global panel scale in percent.",new AcceptableValueRange<int>(75,200)));
            opacity=config.Bind("Panel","PanelOpacity",0,new ConfigDescription("0 follows the theme (Day 94%, Night 92%). Explicit values clamp to Day 94% or Night 50% minimum.",new AcceptableValueRange<int>(0,100)));
            blend=config.Bind("Interface","VanillaBlendFont",false,"Optional Averia Serif Libre display/body font; falls back to the Hearth family and game font.");
            log.LogInfo("Hearth UI "+HearthTokens.Version+" native interface initialized.");
        }
        internal static Theme CurrentTheme => theme==null?Theme.Day:theme.Value;
        internal static Density CurrentDensity => density==null?Density.Regular:density.Value;
        internal static float Scale => (scale==null?100:scale.Value)/100f;
        internal static float PanelAlpha => HearthTokens.PanelAlpha(CurrentTheme,opacity==null?0:opacity.Value);
        internal static float M(string key)=>HearthTokens.Measure(CurrentDensity,key);
        internal static float S(string key)=>HearthTokens.Size(key);
        internal static float PadX=>M("pad-x");
        internal static float PadY=>M("pad-y");
        internal static float Gap=>M("gap");
        internal static float RowH=>M("row-h");
        internal static float RowGap=>M("row-gap");
        internal static float RowStep=>RowH+RowGap;
        internal static float ControlH=>M("ctl-h");
        internal static float Icon=>M("icon");

        internal static string T(string key,params object[] args)
        {
            string lang=language==null?"Auto":language.Value.ToString();
            if(lang=="Auto")
            {
                if(Time.realtimeSinceStartup>=languageRefresh)
                {
                    languageRefresh=Time.realtimeSinceStartup+1f;
                    try
                    {
                        var loc=Localization.instance;
                        string selected=GameLanguageMethod==null?null:GameLanguageMethod.Invoke(GameLanguageMethod.IsStatic?null:loc,null) as string;
                        gameLanguage=string.IsNullOrEmpty(selected)?PlayerPrefs.GetString("language","English"):selected;
                    }
                    catch(Exception) { gameLanguage=PlayerPrefs.GetString("language","English"); }
                }
                lang=gameLanguage;
            }
            return HearthLabels.Get(key,lang,args);
        }

        internal static Color C(string token,float alpha=1f)
        {
            var hex=HearthTokens.Color(CurrentTheme,token);
            if(!colors.TryGetValue(hex,out var color))
            {
                if(!ColorUtility.TryParseHtmlString(hex,out color)) color=Color.white;
                colors[hex]=color;
            }
            color.a=alpha;
            return color;
        }

        // Unity Font assets, then installed OS fonts. The game skin is the safe fallback.
        // An optional native Unity AssetBundle named hearth-fonts can be installed next to this DLL.
        private static string Family(string role)
        {
            if(blend!=null && blend.Value && role!="data") return HearthTokens.VanillaBlendFont;
            return role=="display"?HearthTokens.DisplayFont:role=="data"?HearthTokens.DataFont:HearthTokens.TextFont;
        }
        private static string Normalize(string value) => new string((value??"").Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
        private static string BundleAlias(string family)
        {
            if(family==HearthTokens.DisplayFont) return "HearthDisplay";
            if(family==HearthTokens.DataFont) return "HearthData";
            if(family==HearthTokens.VanillaBlendFont) return "HearthBlend";
            if(family==HearthTokens.TextFont) return "HearthText";
            return family;
        }
        private static void EnsureFontBundle()
        {
            if(fontBundleChecked) return;
            fontBundleChecked=true;
            try
            {
                var folder=Path.GetDirectoryName(typeof(ZoneOverlay).Assembly.Location);
                string platform=Application.platform==RuntimePlatform.LinuxPlayer?"linux":
                    Application.platform==RuntimePlatform.WindowsPlayer?"windows":
                    Application.platform==RuntimePlatform.OSXPlayer?"macos":"";
                string specific=Path.Combine(folder,"hearth-fonts-"+platform);
                string generic=Path.Combine(folder,"hearth-fonts");
                string path=File.Exists(specific)?specific:File.Exists(generic)?generic:null;
                if(path!=null)
                {
                    fontBundle=AssetBundle.LoadFromFile(path);
                    if(fontBundle!=null)
                    {
                        bundleFonts=fontBundle.LoadAllAssets<Font>();
                        log?.LogInfo("Hearth native font bundle loaded: "+Path.GetFileName(path));
                    }
                }
            }
            catch(Exception e) { log?.LogWarning("Hearth native font bundle unavailable: "+e.Message); }
        }
        private static Font BundleFamily(string family,bool bold)
        {
            EnsureFontBundle();
            string alias=Normalize(BundleAlias(family)),original=Normalize(family);
            string suffix=bold?"bold":"regular";
            return bundleFonts.FirstOrDefault(f=>
                Normalize(f.name)==alias+suffix || Normalize(f.name)==original+suffix ||
                (!bold && (Normalize(f.name)==alias || Normalize(f.name)==original)));
        }
        private static Font LoadFamily(string family)
        {
            if(fonts.TryGetValue(family,out var cached)) return cached;
            Font found=BundleFamily(family,false);
            if(found==null)
            {
                try
                {
                    if(installed==null) installed=Font.GetOSInstalledFontNames()??new string[0];
                    string match=installed.FirstOrDefault(n=>string.Equals(n,family,StringComparison.OrdinalIgnoreCase));
                    if(match==null) match=installed.FirstOrDefault(n=>string.Equals(n,family+" Regular",StringComparison.OrdinalIgnoreCase));
                    if(match!=null)
                    {
                        found=Font.CreateDynamicFontFromOSFont(match,16);
                        if(found!=null) ownedFonts.Add(found);
                    }
                }
                catch(Exception e) { log?.LogWarning("Hearth installed font lookup: "+e.Message); }
            }
            if(found==null && reportedMissing.Add(family)) log?.LogInfo("Hearth font not available: "+family+"; using native fallback.");
            fonts[family]=found;
            return found;
        }
        private static Font FontFor(string role,bool strong,out bool nativeBold)
        {
            nativeBold=false;
            string family=Family(role);
            var f=strong?BundleFamily(family,true):null;
            if(f!=null) {nativeBold=true;return f;}
            f=LoadFamily(family);
            if(f==null && role!="data") f=LoadFamily(role=="display"?HearthTokens.DisplayFont:HearthTokens.TextFont);
            if(f==null && role=="display") f=LoadFamily(HearthTokens.TextFont);
            return f!=null?f:GUI.skin.label.font!=null?GUI.skin.label.font:GUI.skin.font;
        }
        private static bool Covers(Font font,string value)
        {
            if(font==null) return false;
            if(!coverage.TryGetValue(font,out var chars))
                coverage[font]=chars=new Dictionary<char,bool>();
            foreach(char c in value??"")
            {
                if(c<128 || char.IsControl(c) || char.IsWhiteSpace(c)) continue;
                if(!chars.TryGetValue(c,out var has))
                {
                    try {has=font.HasCharacter(c);} catch(Exception) {has=false;}
                    if(chars.Count<4096) chars[c]=has;
                }
                if(!has) return false;
            }
            return true;
        }
        private static GUIStyle ForText(GUIStyle style,string value)
        {
            if(style.font==null || Covers(style.font,value)) return style;
            var fallback=LoadFamily(HearthTokens.TextFont);
            if(!Covers(fallback,value)) fallback=GUI.skin.label.font!=null?GUI.skin.label.font:GUI.skin.font;
            if(fallback==null || fallback==style.font) return style;
            if(fallbackStyles.TryGetValue(style,out var result) && result.font==fallback) return result;
            result=new GUIStyle(style){font=fallback};fallbackStyles[style]=result;
            return result;
        }

        internal static GUIStyle Style(string role="text",string size="body",string ink="ink-1",TextAnchor anchor=TextAnchor.MiddleLeft,bool strong=false,bool wrap=false)
        {
            string key=CurrentTheme+"|"+Family(role)+"|"+role+"|"+size+"|"+ink+"|"+anchor+"|"+strong+"|"+wrap;
            if(styles.TryGetValue(key,out var result)) return result;
            var selectedFont=FontFor(role,strong,out var nativeBold);
            result=new GUIStyle(GUI.skin.label)
            {
                font=selectedFont, fontSize=HearthTokens.FontSize(size), alignment=anchor,
                fontStyle=strong&&!nativeBold?FontStyle.Bold:FontStyle.Normal, richText=false,
                wordWrap=wrap, clipping=TextClipping.Clip,
                padding=new RectOffset(0,0,0,0), margin=new RectOffset(0,0,0,0),
                stretchWidth=false, stretchHeight=false
            };
            result.normal.background=null;
            foreach(var state in new[]{result.normal,result.hover,result.active,result.focused,result.onNormal,result.onHover,result.onActive,result.onFocused})
                state.textColor=C(ink);
            styles[key]=result;
            return result;
        }
        private static Texture2D Texture(string fill,string border,int radius,int stroke)
        {
            string key=CurrentTheme+"|"+fill+"|"+border+"|"+radius+"|"+stroke;
            if(textures.TryGetValue(key,out var t)) return t;
            const int n=16;
            t=new Texture2D(n,n,TextureFormat.RGBA32,false);
            t.name="HearthUI "+key;t.hideFlags=HideFlags.HideAndDontSave;
            t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;
            Color a=fill==null?Color.clear:fill=="mask"?Color.white:C(fill);
            Color b=border==null?Color.clear:border=="mask"?Color.white:C(border);
            var pixels=new Color[n*n];
            for(int y=0;y<n;y++) for(int x=0;x<n;x++)
            {
                float dx=Mathf.Max(Mathf.Abs(x+.5f-n/2f)-(n/2f-radius),0f);
                float dy=Mathf.Max(Mathf.Abs(y+.5f-n/2f)-(n/2f-radius),0f);
                float distance=Mathf.Sqrt(dx*dx+dy*dy)-radius;
                float edge=Mathf.Min(Mathf.Min(x+.5f,n-x-.5f),Mathf.Min(y+.5f,n-y-.5f));
                float inside=Mathf.Clamp01(.5f-distance);
                float inner=stroke==0?1f:Mathf.Clamp01(Mathf.Min(edge,distance<0?-distance:0f)-stroke+.5f);
                if(radius==0) inside=1f;
                if(radius==0 && stroke>0) inner=Mathf.Clamp01(edge-stroke+.5f);
                var color=Color.Lerp(b,a,inner);color.a*=inside;pixels[y*n+x]=color;
            }
            t.SetPixels(pixels);t.Apply(false,true);textures[key]=t;return t;
        }
        private static GUIStyle Mask(int radius,int stroke)
        {
            string key=radius+"|"+stroke;
            if(masks.TryGetValue(key,out var style)) return style;
            var t=Texture(stroke==0?"mask":null,stroke>0?"mask":null,radius,stroke);
            int b=Math.Max(radius,stroke)+1;
            style=new GUIStyle(GUIStyle.none){border=new RectOffset(b,b,b,b)};
            style.normal.background=t;masks[key]=style;return style;
        }
        private static void Tint(Rect r,Color color,int radius,int stroke)
        {
            if(r.width<=0 || r.height<=0) return;
            var old=GUI.color;var bg=GUI.backgroundColor;
            GUI.color=color;GUI.backgroundColor=Color.white;
            GUI.Box(r,GUIContent.none,Mask(radius,stroke));
            GUI.color=old;GUI.backgroundColor=bg;
        }
        internal static void Surface(Rect r,string token="surface-3",float alpha=1f,int radius=3) => Tint(r,C(token,alpha),radius,0);
        internal static void Outline(Rect r,string token="line-hairline",int width=1,int radius=3) => Tint(r,C(token),radius,width);
        internal static void Window(Rect r)
        {
            // Short shadow, not a second translucent panel behind the text.
            Tint(new Rect(r.x+1,r.y+2,r.width,r.height),new Color(0,0,0,.28f),4,0);
            Surface(r,"surface-2",PanelAlpha,4);
            Outline(r,"line-strong",(int)S("border-frame"),4);
        }
        internal static void Tile(Rect r,string fill="surface-3",string border="line-hairline")
        {
            Surface(r,fill);Outline(r,border);
        }
        internal static void Rule(Rect r,string token="line-hairline")
        {
            var old=GUI.color;GUI.color=C(token);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;
        }
        internal static string Fit(string value,GUIStyle style,float width)
        {
            value=value??"";
            if(width<=0) return "";
            if(style.CalcSize(new GUIContent(value)).x<=width) return value;
            const string ellipsis="…";
            if(style.CalcSize(new GUIContent(ellipsis)).x>width) return "";
            int lo=0,hi=value.Length;
            while(lo<hi)
            {
                int mid=(lo+hi+1)/2;
                if(style.CalcSize(new GUIContent(value.Substring(0,mid)+ellipsis)).x<=width) lo=mid; else hi=mid-1;
            }
            if(lo>0 && lo<value.Length && char.IsHighSurrogate(value[lo-1])) lo--;
            return value.Substring(0,lo)+ellipsis;
        }
        internal static void Label(Rect r,string value,GUIStyle style,bool truncate=true)
        {
            if(r.width<=0 || r.height<=0) return;
            style=ForText(style,value);
            string shown=truncate?Fit(value,style,r.width):value;
            GUI.Label(r,new GUIContent(shown,shown!=value?value:""),style);
        }
        internal static void HudLabel(Rect r,string value,GUIStyle style)
        {
            // For text directly over the world only: 2 px outline + 1 px shadow.
            var old=style.normal.textColor;
            style.normal.textColor=C("hud-halo");
            foreach(var v in new[]{new Vector2(-2,0),new Vector2(2,0),new Vector2(0,-2),new Vector2(0,2),new Vector2(-1,-1),new Vector2(1,-1),new Vector2(-1,1),new Vector2(1,2)})
                GUI.Label(new Rect(r.x+v.x,r.y+v.y,r.width,r.height),value,style);
            style.normal.textColor=C("hud-ink");GUI.Label(r,value,style);style.normal.textColor=old;
        }
        private static GUIStyle ButtonStyle(bool selected)
        {
            string key="button|"+CurrentTheme+"|"+Family("display")+"|"+selected;
            if(styles.TryGetValue(key,out var style)) return style;
            style=new GUIStyle(Style("display","body","ink-1",TextAnchor.MiddleCenter))
            {
                border=new RectOffset(4,4,4,4),
                padding=new RectOffset(6,6,0,0)
            };
            style.normal.background=Texture(selected?"surface-active":"surface-3",selected?"line-strong":"line-control",2,2);
            style.hover.background=Texture("surface-hover","line-control",2,2);
            style.active.background=Texture("surface-active","line-strong",2,2);
            style.focused.background=style.normal.background;
            style.onNormal.background=style.normal.background;
            style.onHover.background=style.hover.background;
            style.onActive.background=style.active.background;
            style.onFocused.background=style.normal.background;
            styles[key]=style;return style;
        }
        internal static bool Button(Rect r,string id,string label,string tooltip,PanelFocus focus,bool selected=false)
        {
            var style=ForText(ButtonStyle(selected),label);
            string shown=Fit(label,style,r.width-12);
            GUI.SetNextControlName(id);
            bool clicked=GUI.Button(r,new GUIContent(shown,string.IsNullOrEmpty(tooltip)?label:tooltip),style);
            if(focus!=null)
            {
                focus.Register(id,clicked);
                if(focus.IsFocused(id)) Outline(new Rect(r.x-1,r.y-1,r.width+2,r.height+2),"focus-ring",2,2);
                return clicked||focus.Activate(id);
            }
            return clicked;
        }
        internal static void Progress(Rect r,int percent)
        {
            Tile(r,"surface-1","line-hairline");
            float width=Mathf.Max(0,(r.width-2)*Mathf.Clamp(percent,0,100)/100f);
            if(width>0) Surface(new Rect(r.x+1,r.y+1,width,Mathf.Max(0,r.height-2)),"accent",1,2);
        }
        internal static void Tooltip(float width,float height)
        {
            if(Event.current.type!=EventType.Repaint || string.IsNullOrEmpty(GUI.tooltip)) return;
            string value=GUI.tooltip;
            var style=Style("text","small","ink-1",TextAnchor.MiddleLeft,false,true);
            float w=Mathf.Min(width-8,Mathf.Clamp(style.CalcSize(new GUIContent(value)).x+16,100,320));
            if(w<40) return;
            float h=Mathf.Max(26,style.CalcHeight(new GUIContent(value),w-16)+12);
            var pos=Event.current.mousePosition;
            var r=new Rect(Mathf.Clamp(pos.x+12,4,Mathf.Max(4,width-w-4)),Mathf.Clamp(pos.y+18,4,Mathf.Max(4,height-h-4)),w,h);
            Tile(r,"surface-2","line-control");
            Label(new Rect(r.x+8,r.y+6,w-16,h-12),value,style,false);
        }

        // Native buttons remain pointer-driven; Tab / Shift+Tab / Enter / Space add
        // panel-local keyboard focus when the game cursor is available.
        internal sealed class PanelFocus
        {
            private List<string> last=new List<string>(), current=new List<string>();
            private string focused,activate;
            internal void Reset(){last.Clear();current.Clear();focused=activate=null;}
            internal void Begin()
            {
                current.Clear();activate=null;
                var e=Event.current;
                if(e.type!=EventType.KeyDown || !Cursor.visible || (Chat.instance!=null && Chat.instance.HasFocus())) return;
                if(e.keyCode==KeyCode.Tab && last.Count>0)
                {
                    int i=last.IndexOf(focused);
                    i=e.shift?(i<=0?last.Count-1:i-1):(i+1)%last.Count;
                    focused=last[i];e.Use();
                }
                else if((e.keyCode==KeyCode.Return||e.keyCode==KeyCode.KeypadEnter||e.keyCode==KeyCode.Space) && focused!=null && last.Contains(focused))
                {
                    activate=focused;e.Use();
                }
            }
            internal void Register(string id,bool clicked)
            {
                current.Add(id);if(clicked) focused=id;
            }
            internal bool IsFocused(string id)=>focused==id;
            internal bool Activate(string id)=>activate==id;
            internal void End()
            {
                var old=last;last=current;current=old;
                if(focused!=null&&!last.Contains(focused)) focused=null;
            }
        }

        internal static void Dispose()
        {
            styles.Clear();masks.Clear();colors.Clear();fallbackStyles.Clear();coverage.Clear();
            foreach(var t in textures.Values) if(t!=null) UnityEngine.Object.Destroy(t);
            textures.Clear();
            foreach(var f in ownedFonts) if(f!=null) UnityEngine.Object.Destroy(f);
            ownedFonts.Clear();fonts.Clear();reportedMissing.Clear();installed=null;
            if(fontBundle!=null) fontBundle.Unload(true);
            fontBundle=null;bundleFonts=new Font[0];fontBundleChecked=false;languageRefresh=0;
        }
    }
}
