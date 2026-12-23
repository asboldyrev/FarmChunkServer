using System;
using BepInEx.Configuration;
using FarmChunk.NativeUI;
using UnityEngine;

namespace FarmChunkClient
{
    // Composition root: one real theme, no dependency detection or theme selector.
    internal static class ClientUi
    {
        private enum LabelLanguage { Auto, English, Russian, German }
        private enum Density { Regular, Compact }
        private static ConfigEntry<Density> density;
        private static ConfigEntry<LabelLanguage> language;
        private static ConfigEntry<int> scale,opacity;
        private static IUiTheme theme;
        private static Ui ui;
        private static string gameLanguage="English";
        private static float refresh;
        private static readonly System.Reflection.MethodInfo GameLanguageMethod =
            HarmonyLib.AccessTools.Method(typeof(Localization),"GetSelectedLanguage",Type.EmptyTypes);

        internal static void Bind(ConfigFile config)
        {
            density=config.Bind("Interface","Density",Density.Regular,"Spacing density, not font size.");
            language=config.Bind("Interface","LabelLanguage",LabelLanguage.Auto,"Game language; English, Russian, German labels, English fallback.");
            scale=config.Bind("Interface","InterfaceScale",100,new ConfigDescription("Interface scale in percent at 1080p.",new AcceptableValueRange<int>(75,200)));
            opacity=config.Bind("Panel","PanelOpacity",0,new ConfigDescription("0 uses the theme default. Explicit values clamp to 80–100 percent.",new AcceptableValueRange<int>(0,100)));
            theme=new ValheimTheme();
            ui=new Ui(theme,density.Value==Density.Compact);
        }
        internal static Ui UI {get {ui.Density(density.Value==Density.Compact);return ui;}}
        internal static float Scale=>scale.Value/100f;
        internal static float Alpha=>theme.PanelAlpha(opacity.Value);
        internal static string Revision=>density.Value+"|"+Language()+"|"+opacity.Value;
        private static string Language()
        {
            if(language.Value!=LabelLanguage.Auto)return language.Value.ToString();
            if(Time.realtimeSinceStartup>=refresh)
            {
                refresh=Time.realtimeSinceStartup+1;
                try
                {
                    var loc=Localization.instance;
                    var value=GameLanguageMethod==null?null:GameLanguageMethod.Invoke(GameLanguageMethod.IsStatic?null:loc,null) as string;
                    gameLanguage=string.IsNullOrEmpty(value)?PlayerPrefs.GetString("language","English"):value;
                }
                catch {gameLanguage=PlayerPrefs.GetString("language","English");}
            }
            return gameLanguage;
        }
        internal static string T(string key,params object[] args)=>ClientLabels.Get(key,Language(),args);
        internal static void Dispose(){theme?.Dispose();theme=null;ui=null;refresh=0;}
    }
}
