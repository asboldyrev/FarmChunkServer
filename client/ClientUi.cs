using ValheimModCore;
using ValheimModCore.UI;

namespace FarmChunkClient
{
    // Thin mod-specific localization facade. The theme and shared settings live
    // exclusively in ValheimModCore.dll; do not dispose the shared theme here.
    internal static class ClientUi
    {
        internal static Ui UI=>ModCore.UI;
        internal static float Scale=>ModCore.InterfaceScale;
        internal static float Alpha=>ModCore.PanelAlpha;
        internal static string Revision=>ModCore.Revision;
        internal static string T(string key,params object[] args)=>ClientLabels.Get(key,ModCore.CurrentLanguage,args);
        internal static string L(string en,string ru,string de)=>ModCore.Translate(en,ru,de);
    }
}
