using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FarmChunkClient
{
    internal sealed class FarmMapPins
    {
        private Minimap map;
        private readonly List<Minimap.PinData> pins=new List<Minimap.PinData>();
        private string signature="";
        private static readonly System.Reflection.FieldInfo ModeField=HarmonyLib.AccessTools.Field(typeof(Minimap),"m_mode");
        internal static bool LargeOpen()
        {
            try {return Minimap.instance!=null && ModeField!=null && ModeField.GetValue(Minimap.instance) is Minimap.MapMode mode && mode==Minimap.MapMode.Large;}
            catch(Exception){return false;}
        }
        internal void Clear()
        {
            if(map!=null) foreach(var pin in pins) {try {map.RemovePin(pin);}catch(Exception){}}
            pins.Clear();signature="";map=null;
        }
        internal void Sync(FarmStatsSnapshot data)
        {
            if(data==null || !LargeOpen()) {Clear();return;}
            var current=Minimap.instance;
            string key=string.Join("|",data.Farms.Select(f=>f.X+","+f.Z+":"+f.Mode+":"+f.Name));
            if(map==current && signature==key) return;
            Clear();
            map=current;
            try
            {
                foreach(var f in data.Farms)
                {
                    if(f.X < -1000 || f.X > 1000 || f.Z < -1000 || f.Z > 1000) continue;
                    var center=ZoneSystem.GetZonePos(new Vector2s(f.X,f.Z));
                    string label=(string.IsNullOrEmpty(f.Name)?f.Mode.ToUpperInvariant():f.Name)+" ["+f.X+","+f.Z+"]";
                    var pin=map.AddPin(center,Minimap.PinType.Icon3,label,false,false);
                    if(pin!=null) pins.Add(pin);
                }
                signature=key;
            }
            catch(Exception) {Clear();}
        }
    }
}
