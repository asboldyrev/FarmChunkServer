using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace FarmChunk.NativeUI
{
    // New themes implement this contract. The client never detects another mod,
    // knows asset names of another mod, or selects an unimplemented theme.
    internal interface IUiTheme : IDisposable
    {
        string Id { get; }
        Metrics Measure(bool compact);
        Color Color(Tone tone);
        Sprite Art(Surface surface);
        TMP_FontAsset Font(TextRole role);
        int WindowWidth { get; }
        int WindowMaxHeight { get; }
        int HudWidth { get; }
        float PanelAlpha(int value);
    }

    internal sealed class ValheimTheme : IUiTheme
    {
        private readonly Dictionary<Tone,Color> colors=new Dictionary<Tone,Color>();
        private readonly Dictionary<Surface,Sprite> sprites=new Dictionary<Surface,Sprite>();
        private readonly List<Texture2D> textures=new List<Texture2D>();
        private TMP_FontAsset body,title;
        public string Id=>ValheimDesign.Id;
        public Metrics Measure(bool compact)=>ValheimDesign.Density(compact);
        public int WindowWidth=>ValheimDesign.WindowWidth;
        public int WindowMaxHeight=>ValheimDesign.WindowMaxHeight;
        public int HudWidth=>ValheimDesign.HudWidth;
        public float PanelAlpha(int value)=>ValheimDesign.PanelAlpha(value);
        public Color Color(Tone tone)
        {
            if(!colors.TryGetValue(tone,out var c))
            {
                if(!ColorUtility.TryParseHtmlString(ValheimDesign.Hex(tone),out c)) c=UnityEngine.Color.white;
                colors[tone]=c;
            }
            return c;
        }
        // Reuse fonts already loaded by the game. No bundled game art or external fonts.
        // Prefer a body face with Cyrillic coverage; never mutate or destroy game assets.
        private static bool Covers(TMP_FontAsset f)
        {
            if(f==null) return false;
            try {return f.HasCharacter('A')&&f.HasCharacter('Я')&&f.HasCharacter('0');}
            catch {return false;}
        }
        public TMP_FontAsset Font(TextRole role)
        {
            if(body==null)
            {
                var all=Resources.FindObjectsOfTypeAll<TMP_FontAsset>().Where(f=>f!=null).ToArray();
                var good=all.Where(Covers).ToArray();
                body=good.FirstOrDefault(f=>f.name.IndexOf("averia",StringComparison.OrdinalIgnoreCase)>=0)
                    ??good.FirstOrDefault(f=>f.name.IndexOf("liberation",StringComparison.OrdinalIgnoreCase)>=0)
                    ??good.FirstOrDefault()??TMP_Settings.defaultFontAsset??all.FirstOrDefault();
                title=good.FirstOrDefault(f=>f.name.IndexOf("norse",StringComparison.OrdinalIgnoreCase)>=0)??body;
            }
            return role==TextRole.Title?title:body;
        }
        private Color Blend(Color a,Color b,float t)=>UnityEngine.Color.Lerp(a,b,t);
        // Original procedural 9-slice textures: restrained warm wood/metal tones,
        // subtle grain and a double edge. No extracted/copied third-party artwork.
        public Sprite Art(Surface surface)
        {
            if(sprites.TryGetValue(surface,out var cached)) return cached;
            const int n=48;
            var t=new Texture2D(n,n,TextureFormat.RGBA32,false);
            t.name="FarmChunk Native "+surface;t.hideFlags=HideFlags.HideAndDontSave;
            t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Bilinear;
            var data=new Color[n*n];
            for(int y=0;y<n;y++) for(int x=0;x<n;x++)
            {
                int edge=Math.Min(Math.Min(x,n-1-x),Math.Min(y,n-1-y));
                float grain=((x*29+y*17+x*y*3)%23)/22f;
                Color c;
                if(surface==Surface.Marker)
                {
                    float yy=(y-4)/39f,xx=Mathf.Abs(x-(n-1)*.5f);
                    bool inside=yy>=0&&yy<=1&&xx<=(1-yy)*19&&!(yy<.26f&&xx<( .26f-yy)*23);
                    c=inside?Color(Tone.Accent):UnityEngine.Color.clear;
                }
                else if(surface==Surface.Fill) c=Color(Tone.Accent);
                else
                {
                    Tone fill=surface==Surface.Window?Tone.Surface:surface==Surface.Card?Tone.Well:
                        surface==Surface.Track?Tone.Well:surface==Surface.Button?Tone.Row:Tone.RowAlternate;
                    c=Blend(Color(fill),Color(Tone.Border),grain*.035f);
                    if(surface==Surface.Window)
                    {
                        if(edge==0) c=Color(Tone.Well);
                        else if(edge==1||edge==3) c=Color(Tone.Border);
                        else if(edge==2) c=Blend(Color(Tone.Border),Color(Tone.Accent),.32f);
                        else if(edge<6) c=Color(Tone.Well);
                        // Small corner accents, made from the same material.
                        if(edge==4&&(Math.Min(x,n-1-x)<9||Math.Min(y,n-1-y)<9)) c=Color(Tone.Border);
                    }
                    else if(surface==Surface.Button||surface==Surface.Track||surface==Surface.Card)
                    {
                        if(edge==0) c=Blend(Color(Tone.Border),Color(Tone.Well),.35f);
                        else if(edge==1&&surface==Surface.Button) c=Blend(Color(Tone.Border),Color(Tone.Accent),.12f);
                    }
                }
                data[y*n+x]=c;
            }
            t.SetPixels(data);t.Apply(false,true);textures.Add(t);
            var border=surface==Surface.Marker||surface==Surface.Fill?Vector4.zero:new Vector4(8,8,8,8);
            var s=Sprite.Create(t,new Rect(0,0,n,n),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,border);
            s.name=t.name;s.hideFlags=HideFlags.HideAndDontSave;sprites[surface]=s;return s;
        }
        public void Dispose()
        {
            foreach(var s in sprites.Values) if(s!=null) UnityEngine.Object.Destroy(s);
            foreach(var t in textures) if(t!=null) UnityEngine.Object.Destroy(t);
            sprites.Clear();textures.Clear();colors.Clear();body=title=null;
        }
    }
}
