using System;
using System.Linq;

namespace QuanChunkLoader.Core
{
    [Flags] internal enum FarmMode { None=0, Farm=1, Breed=2, Spawner=4, Tame=8 }

    internal static class FarmSignCommand
    {
        internal static FarmMode Parse(string text,out string name)
        {
            name="";
            text=(text??"").Trim();
            int end=text.IndexOf(']');
            if(end<0||(end+1<text.Length&&!char.IsWhiteSpace(text[end+1])))return FarmMode.None;
            FarmMode mode;
            switch(text.Substring(0,end+1).ToUpperInvariant())
            {
                case "[FARM]":mode=FarmMode.Farm;break;
                case "[BREED]":mode=FarmMode.Breed;break;
                case "[TAME]":mode=FarmMode.Tame;break;
                case "[TAME+BREED]":
                case "[BREED+TAME]":mode=FarmMode.Tame|FarmMode.Breed;break;
                case "[SPAWNER]":mode=FarmMode.Spawner;break;
                default:return FarmMode.None;
            }
            name=new string(text.Substring(end+1).Select(c=>char.IsControl(c)||c=='<'||c=='>'?' ':c).ToArray()).Trim();
            if(name.Length>64)name=name.Substring(0,64).Trim();
            return mode;
        }
    }
}
