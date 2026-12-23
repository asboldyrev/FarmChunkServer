using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FarmChunk.NativeUI
{
    // Source-linked library: it is independent of FarmChunk, networking and BepInEx.
    // The host chooses one IUiTheme. All components consume that same contract.
    internal sealed class Ui
    {
        internal readonly IUiTheme Theme;
        internal Metrics M { get; private set; }
        internal Ui(IUiTheme theme,bool compact){Theme=theme;M=theme.Measure(compact);}
        internal void Density(bool compact)=>M=Theme.Measure(compact);
        internal Color C(Tone tone)=>Theme.Color(tone);
        internal static RectTransform Node(Transform parent,string name)
        {
            var go=new GameObject(name,typeof(RectTransform));
            var r=(RectTransform)go.transform;
            if(parent!=null) r.SetParent(parent,false);
            r.localScale=Vector3.one;return r;
        }
        internal static void Stretch(RectTransform r,float l=0,float b=0,float right=0,float top=0)
        {r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(l,b);r.offsetMax=new Vector2(-right,-top);}
        internal static void Place(RectTransform r,Vector2 anchor,Vector2 pivot,float x,float y,float w,float h)
        {r.anchorMin=r.anchorMax=anchor;r.pivot=pivot;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);}
        internal static LayoutElement Size(RectTransform r,float w=-1,float h=-1,float flexW=-1,float flexH=-1)
        {
            var e=r.GetComponent<LayoutElement>()??r.gameObject.AddComponent<LayoutElement>();
            if(w>=0){e.minWidth=w;e.preferredWidth=w;}
            if(h>=0){e.minHeight=h;e.preferredHeight=h;}
            if(flexW>=0)e.flexibleWidth=flexW;
            if(flexH>=0)e.flexibleHeight=flexH;
            return e;
        }
        internal static void Flexible(RectTransform r)
        {var e=Size(r,flexW:1);e.minWidth=0;e.preferredWidth=0;}
        internal static void Clear(RectTransform r)
        {
            if(r==null)return;
            for(int i=r.childCount-1;i>=0;i--)
            {
                var child=r.GetChild(i);child.gameObject.SetActive(false);child.SetParent(null,false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
        }
        internal Image Paint(RectTransform r,Surface surface,float alpha=1f,bool raycast=false)
        {
            var img=r.GetComponent<Image>()??r.gameObject.AddComponent<Image>();
            img.sprite=Theme.Art(surface);img.type=surface==Surface.Fill||surface==Surface.Marker?Image.Type.Simple:Image.Type.Sliced;
            img.color=new Color(1,1,1,alpha);img.raycastTarget=raycast;return img;
        }
        internal RectTransform Panel(Transform parent,string name,Surface surface,float alpha=1f,bool raycast=false)
        {var r=Node(parent,name);Paint(r,surface,alpha,raycast);return r;}
        internal RectTransform Stack(Transform parent,string name,int pad=0,int gap=-1)
        {
            var r=Node(parent,name);Vertical(r,pad,gap);return r;
        }
        internal VerticalLayoutGroup Vertical(RectTransform r,int pad=0,int gap=-1)
        {
            var g=r.gameObject.AddComponent<VerticalLayoutGroup>();
            g.padding=new RectOffset(pad,pad,pad,pad);g.spacing=gap<0?M.Gap:gap;
            g.childAlignment=TextAnchor.UpperLeft;g.childControlWidth=g.childControlHeight=true;
            g.childForceExpandWidth=true;g.childForceExpandHeight=false;return g;
        }
        internal RectTransform Row(Transform parent,string name,int gap=-1,int pad=0)
        {
            var r=Node(parent,name);Horizontal(r,gap,pad);return r;
        }
        internal HorizontalLayoutGroup Horizontal(RectTransform r,int gap=-1,int pad=0)
        {
            var g=r.gameObject.AddComponent<HorizontalLayoutGroup>();
            g.padding=new RectOffset(pad,pad,pad,pad);g.spacing=gap<0?M.Gap:gap;
            g.childAlignment=TextAnchor.MiddleLeft;g.childControlWidth=g.childControlHeight=true;
            g.childForceExpandWidth=false;g.childForceExpandHeight=false;return g;
        }
        internal TextMeshProUGUI Text(Transform parent,string text,TextRole role=TextRole.Body,Tone tone=Tone.Ink,
            TextAlignmentOptions align=TextAlignmentOptions.MidlineLeft,bool wrap=true,bool strong=false)
        {
            var r=Node(parent,"Text");var t=r.gameObject.AddComponent<TextMeshProUGUI>();
            var font=Theme.Font(role);if(font!=null)t.font=font;
            t.fontSize=role==TextRole.Title?M.Title:role==TextRole.Caption?M.Caption:M.Body;
            t.color=C(tone);t.alignment=align;t.enableWordWrapping=wrap;
            t.overflowMode=wrap?TextOverflowModes.Overflow:TextOverflowModes.Ellipsis;
            t.richText=false;t.raycastTarget=false;t.fontStyle=strong?FontStyles.Bold:FontStyles.Normal;
            t.text=text??"";return t;
        }
        internal static void Set(TextMeshProUGUI t,string value)
        {if(t!=null && t.text!=value)t.text=value;}
        internal RectTransform Rule(Transform parent,Tone tone=Tone.Border)
        {
            var r=Node(parent,"Divider");var img=r.gameObject.AddComponent<Image>();
            img.color=C(tone);img.raycastTarget=false;Size(r,h:1,flexW:1);return r;
        }
        internal Button Button(Transform parent,string label,Action action,bool selected=false)
        {
            var r=Panel(parent,"Button "+label,Surface.Button,1,true);
            var b=r.gameObject.AddComponent<Button>();b.targetGraphic=r.GetComponent<Image>();
            var colors=b.colors;colors.normalColor=selected?C(Tone.Hover):Color.white;
            colors.highlightedColor=C(Tone.Hover);colors.selectedColor=C(Tone.Focus);
            colors.pressedColor=C(Tone.Pressed);colors.disabledColor=new Color(.65f,.65f,.65f,1);
            colors.colorMultiplier=1;colors.fadeDuration=.10f;b.colors=colors;
            var text=Text(r,label,TextRole.Body,selected?Tone.Accent:Tone.Ink,TextAlignmentOptions.Center,true,true);
            var group=Vertical(r,0,0);group.padding=new RectOffset(8,8,4,4);
            var element=Size(r,flexW:1);element.minHeight=M.Control;
            // Let the layout group grow for translated or wrapped button labels.
            b.onClick.AddListener(()=>action());return b;
        }
        internal void Icon(Transform parent,Sprite sprite,bool reserve)
        {
            if(!reserve)return;
            var r=Node(parent,"Icon slot");Size(r,M.Icon,M.Icon);
            if(sprite==null)return;
            var img=r.gameObject.AddComponent<Image>();img.sprite=sprite;img.preserveAspect=true;img.raycastTarget=false;
        }
        internal void Progress(Transform parent,int percent)
        {
            var track=Panel(parent,"Progress",Surface.Track);Size(track,h:8,flexW:1);
            var fill=Panel(track,"Fill",Surface.Fill);
            fill.anchorMin=Vector2.zero;fill.anchorMax=new Vector2(Mathf.Clamp01(percent/100f),1);
            fill.offsetMin=new Vector2(1,1);fill.offsetMax=new Vector2(-1,-1);
            fill.gameObject.SetActive(percent>0);
        }
        internal sealed class Scrolling
        {
            internal RectTransform Root,Content,Viewport;
            internal ScrollRect Scroll;
        }
        internal Scrolling ScrollArea(Transform parent)
        {
            var root=Node(parent,"Scroll");Size(root,h:0,flexH:1);
            var scroll=root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=30;
            var view=Node(root,"Viewport");Stretch(view);
            var transparent=view.gameObject.AddComponent<Image>();transparent.color=new Color(0,0,0,0);transparent.raycastTarget=true;
            view.gameObject.AddComponent<RectMask2D>();
            var content=Stack(view,"Content",0);
            content.anchorMin=new Vector2(0,1);content.anchorMax=new Vector2(1,1);content.pivot=new Vector2(0,1);
            content.anchoredPosition=Vector2.zero;content.sizeDelta=Vector2.zero;
            var fitter=content.gameObject.AddComponent<ContentSizeFitter>();fitter.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            var bar=Panel(root,"Scrollbar",Surface.Track,1,true);
            bar.anchorMin=new Vector2(1,0);bar.anchorMax=new Vector2(1,1);bar.pivot=new Vector2(1,.5f);bar.sizeDelta=new Vector2(10,0);bar.anchoredPosition=Vector2.zero;
            var slide=Node(bar,"Sliding area");Stretch(slide,1,2,1,2);
            var thumb=Panel(slide,"Handle",Surface.Fill,1,true);Stretch(thumb);
            var sb=bar.gameObject.AddComponent<Scrollbar>();sb.handleRect=thumb;sb.targetGraphic=thumb.GetComponent<Image>();sb.direction=Scrollbar.Direction.BottomToTop;
            scroll.viewport=view;scroll.content=content;scroll.verticalScrollbar=sb;
            scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;scroll.verticalScrollbarSpacing=4;
            return new Scrolling{Root=root,Content=content,Viewport=view,Scroll=scroll};
        }
    }
    internal sealed class UiCanvas : IDisposable
    {
        internal readonly RectTransform Root;
        private readonly CanvasScaler scaler;
        internal UiCanvas(string name,int order,bool interactive)
        {
            Root=Ui.Node(null,name);
            var canvas=Root.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=order;
            scaler=Root.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;scaler.matchWidthOrHeight=1;
            if(interactive)Root.gameObject.AddComponent<GraphicRaycaster>();
            UnityEngine.Object.DontDestroyOnLoad(Root.gameObject);
            Root.gameObject.SetActive(false);
        }
        internal float Scale(float requested)
        {
            float s=Mathf.Clamp(requested,.75f,2f);
            scaler.referenceResolution=new Vector2(1920/s,1080/s);
            return Mathf.Max(.01f,Screen.height/1080f*s);
        }
        internal void Visible(bool value){if(Root!=null&&Root.gameObject.activeSelf!=value)Root.gameObject.SetActive(value);}
        public void Dispose(){if(Root!=null){Root.gameObject.SetActive(false);UnityEngine.Object.Destroy(Root.gameObject);}}
    }
}
