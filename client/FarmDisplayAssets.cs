using System;
using System.Collections.Generic;
using UnityEngine;

namespace FarmChunkClient
{
    // Game-owned assets only; no texture bundles or runtime creature instantiation.
    internal sealed class FarmDisplayAssets
    {
        private sealed class Asset { internal string Token; internal Sprite Icon; }
        private readonly Dictionary<string,Asset> cache=new Dictionary<string,Asset>();
        private ZNetScene scene;
        internal void Clear() { cache.Clear();scene=null; }
        private static string Raw(string name,bool creature,out string state)
        {
            state="";
            if(creature)
                foreach(var prefix in new[]{"tame ","young ","wild "})
                    if(name.StartsWith(prefix,StringComparison.Ordinal))
                    { state=prefix.Trim();return name.Substring(prefix.Length); }
            return name;
        }
        private static Sprite Trophy(GameObject prefab)
        {
            if(prefab==null) return null;
            var drops=prefab.GetComponent<CharacterDrop>();
            if(drops!=null && drops.m_drops!=null)
                foreach(var d in drops.m_drops)
                    if(d!=null && d.m_prefab!=null && d.m_prefab.name.StartsWith("Trophy",StringComparison.OrdinalIgnoreCase))
                    {
                        var item=d.m_prefab.GetComponent<ItemDrop>();
                        if(item!=null) return item.m_itemData.GetIcon();
                    }
            return null;
        }
        private Asset Get(string raw,bool creature)
        {
            if(scene!=ZNetScene.instance) {cache.Clear();scene=ZNetScene.instance;}
            var key=(creature?"C:":"I:")+raw;
            if(cache.TryGetValue(key,out var asset)) return asset;
            asset=new Asset();
            try
            {
                var prefab=scene!=null?scene.GetPrefab(raw):null;
                if(prefab==null && !creature && ObjectDB.instance!=null) prefab=ObjectDB.instance.GetItemPrefab(raw);
                if(prefab==null) return asset;
                if(creature)
                {
                    var c=prefab.GetComponent<Character>();
                    if(c!=null) asset.Token=c.m_name;
                    asset.Icon=Trophy(prefab);
                    if(asset.Icon==null)
                    {
                        var grow=prefab.GetComponent("Growup");
                        var field=grow!=null?HarmonyLib.AccessTools.Field(grow.GetType(),"m_grownPrefab"):null;
                        asset.Icon=Trophy(field?.GetValue(grow) as GameObject);
                    }
                }
                else
                {
                    var item=prefab.GetComponent<ItemDrop>();
                    if(item!=null) {asset.Token=item.m_itemData.m_shared.m_name;asset.Icon=item.m_itemData.GetIcon();}
                }
                cache[key]=asset;
            }
            catch(Exception) {cache[key]=asset;}
            return asset;
        }
        internal string Name(string name,bool creature,bool localize)
        {
            string raw=Raw(name,creature,out var state), display=raw;
            if(localize)
            {
                try
                {
                    var token=Get(raw,creature).Token;
                    if(!string.IsNullOrEmpty(token) && Localization.instance!=null)
                    {
                        var translated=Localization.instance.Localize(token);
                        if(!string.IsNullOrEmpty(translated)&&!translated.StartsWith("$")&&!translated.StartsWith("[")) display=translated;
                    }
                }
                catch(Exception) { }
            }
            return state.Length==0?display:display+" ("+ClientUi.T("state."+state)+")";
        }
        internal Sprite Icon(string name,bool creature) => Get(Raw(name,creature,out _),creature).Icon;
        private Asset GetStation(string raw)
        {
            if(scene!=ZNetScene.instance){cache.Clear();scene=ZNetScene.instance;}
            var key="P:"+raw;
            if(cache.TryGetValue(key,out var asset))return asset;
            asset=new Asset();
            try
            {
                var prefab=scene!=null?scene.GetPrefab(raw):null;
                var piece=prefab!=null?prefab.GetComponent<Piece>():null;
                if(piece!=null)
                {
                    asset.Token=piece.m_name;
                    asset.Icon=piece.m_icon;
                }
                cache[key]=asset;
            }
            catch(Exception){cache[key]=asset;}
            return asset;
        }
        internal string StationName(string raw,bool localize)
        {
            if(!localize)return raw;
            try
            {
                var token=GetStation(raw).Token;
                if(!string.IsNullOrEmpty(token)&&Localization.instance!=null)
                {
                    var translated=Localization.instance.Localize(token);
                    if(!string.IsNullOrEmpty(translated)&&!translated.StartsWith("$")&&!translated.StartsWith("["))return translated;
                }
            }
            catch(Exception){}
            return raw;
        }
        internal Sprite StationIcon(string raw)=>GetStation(raw).Icon;
        internal static bool CanDrawIcon(Sprite sprite)
        {
            if(sprite==null) return false;
            try
            {
                if(sprite.packed && sprite.packingRotation!=SpritePackingRotation.None) return false;
                var rect=sprite.textureRect;
                return sprite.texture!=null && rect.width>0 && rect.height>0;
            }
            catch(Exception) { return false; }
        }
    }
}

