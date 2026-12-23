using System;

namespace FarmChunk.NativeUI
{
    // A renderer and a theme share semantic roles, not a game's farm model.
    internal enum Tone { Surface, Well, Row, RowAlternate, Border, Accent, Ink, Muted, Success, Warning, Danger, Focus, Hover, Pressed }
    internal enum Surface { Window, Card, Row, Button, Track, Fill, Marker }
    internal enum TextRole { Title, Body, Data, Caption }
    internal struct Metrics
    {
        internal readonly int Padding, Gap, Row, Control, Icon, Body, Caption, Title;
        internal Metrics(int padding,int gap,int row,int control,int icon,int body,int caption,int title)
        { Padding=padding;Gap=gap;Row=row;Control=control;Icon=icon;Body=body;Caption=caption;Title=title; }
    }

    // Pure design specification; no Unity types and no mod-specific labels.
    internal static class ValheimDesign
    {
        internal const string Id="valheim-native";
        internal const string Version="1.0.0";
        internal const int WindowWidth=500, WindowMaxHeight=820, HudWidth=440;
        internal static Metrics Density(bool compact) => compact
            ? new Metrics(8,4,27,30,18,16,13,22)
            : new Metrics(12,7,32,36,21,16,13,22);
        internal static float PanelAlpha(int value) => value<=0?.94f:Math.Max(.80f,Math.Min(1f,value/100f));
        internal static string Hex(Tone tone)
        {
            switch(tone)
            {
                case Tone.Surface:return "#25211B";
                case Tone.Well:return "#171611";
                case Tone.Row:return "#302A21";
                case Tone.RowAlternate:return "#2A251E";
                case Tone.Border:return "#88704A";
                case Tone.Accent:return "#E5BC78";
                case Tone.Ink:return "#F2E8D6";
                case Tone.Muted:return "#C4B49A";
                case Tone.Success:return "#A9CF91";
                case Tone.Warning:return "#E8B86F";
                case Tone.Danger:return "#F2A198";
                case Tone.Focus:return "#EBC989";
                case Tone.Hover:return "#E8D9B6";
                case Tone.Pressed:return "#B7A183";
                default:throw new ArgumentOutOfRangeException(nameof(tone));
            }
        }
    }
}
