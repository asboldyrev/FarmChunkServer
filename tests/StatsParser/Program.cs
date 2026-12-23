using System;
using FarmChunkClient;
using HearthUI;
using QuanChunkLoader.Core;
internal static class Program
{
    private static void Check(bool ok,string name)
    { if(!ok) throw new Exception("Test failed: "+name); Console.WriteLine("PASS "+name); }
    private static void Main()
    {
        const string snapshot="Active zones: 2 / 4    Waiting: 0\nPlayers online: 1\n\nSector -6, -6  [Breed]\nZone loaded: yes | Objects: 237\nServer-owned: 237 | Instantiated: 237\nCreatures: tame Hen 5, tame Boar 2, young Chicken 1\nSpawners present: 0 nests, 0 geysers\nGround item units: ChickenEgg 6, BeechSeeds 1, Feathers 1\n\nSector 27, 27  [Farm, Spawner]\nZone loaded: pending | Objects: 240\nServer-owned: 240 | Instantiated: 239\nCreatures: none\nSpawners present: 0 nests, 3 geysers\nGround item units: Coal 101, SurtlingCore 92 (+2 types)\n";
        Check(FarmStatsSnapshot.TryParse(snapshot,out var data),"0.2.0 text compatibility");
        Check(data.Active==2 && data.Farms[0].X==-6 && data.Farms[0].Z==-6 && data.Farms[0].Creatures.Count==3,"coordinates and creature counts");
        Check(data.Farms[1].MoreItems==2 && data.Farms[1].Geysers==3 && data.Farms[1].Mode=="Farm, Spawner","omitted items and combined modes");
        Check(data.Farms[0].Name=="","old server name fallback");
        var name="Ферма кабанов";
        data.ApplyNames("-6,-6\t"+Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(name))+"\n27,27\t%%%\n");
        Check(data.Farms[0].Name==name && data.Farms[1].Name=="","UTF8 names and invalid record");
        Check(FarmStatsSnapshot.TryParse("Active zones: 0 / 4    Waiting: 0\nPlayers online: 1\n",out var empty)&&empty.Farms.Count==0,"empty farm list");
        Check(!FarmStatsSnapshot.TryParse("invalid",out _),"invalid payload");
        Check(!data.Farms[0].HasTamingData && data.Farms[0].Taming.Count==0,"old server has no taming extension");
        var prefab=Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("Asksvin"));
        data.ApplyTaming("-6,-6\t"+prefab+"\t35\t2\n-6,-6\t"+prefab+"\t70\t1\n-6,-6\t-\t-1\t3\n27,27\t%%%\t44\t1\n27,27\t"+prefab+"\t100\t1\n1,2\t"+prefab+"\t22\t1\n");
        Check(data.Farms[0].HasTamingData && data.Farms[0].Taming.Count==2 && data.Farms[0].Taming[0].Name=="Asksvin" && data.Farms[0].Taming[0].Percent==35 && data.Farms[0].Taming[0].Count==2,"per-progress groups");
        Check(data.Farms[0].MoreTaming==3 && data.Farms[1].Taming.Count==0,"omitted animals and invalid progress records");
        data.ApplyTaming("");
        Check(data.Farms[0].HasTamingData && data.Farms[0].Taming.Count==0 && data.Farms[0].MoreTaming==0,"empty new-server progress clears previous data");
        Check(!TamingProgress.TryPercent(1800,-1,out _) && !TamingProgress.TryPercent(1800,1800,out _),"missing and not-started timers");
        Check(TamingProgress.TryPercent(1800,1797,out var first) && first==0,"first successful tick is eligible");
        Check(TamingProgress.TryPercent(1800,900,out var half) && half==50,"half progress");
        Check(TamingProgress.TryPercent(1800,0,out var done) && done==99,"not 100 before tamed flag");
        Check(!TamingProgress.TryPercent(0,0,out _) && !TamingProgress.TryPercent(1800,float.NaN,out _) && !TamingProgress.TryPercent(1800,1801,out _),"invalid durations and timers");
        Check(HearthTokens.Version=="1.0.12","Hearth token version");
        Check(HearthTokens.Color(Theme.Day,"surface-2")=="#F2EFE9" && HearthTokens.Color(Theme.Night,"surface-2")=="#1E2629","Hearth two palettes");
        Check(Math.Abs(HearthTokens.PanelAlpha(Theme.Day,0)-.94f)<.0001f && Math.Abs(HearthTokens.PanelAlpha(Theme.Day,10)-.94f)<.0001f,"day panel opacity floor");
        Check(Math.Abs(HearthTokens.PanelAlpha(Theme.Night,0)-.92f)<.0001f && Math.Abs(HearthTokens.PanelAlpha(Theme.Night,10)-.50f)<.0001f && Math.Abs(HearthTokens.PanelAlpha(Theme.Night,100)-1f)<.0001f,"night panel alpha");
        Check(HearthTokens.Measure(Density.Regular,"row-h")==30 && HearthTokens.Measure(Density.Compact,"row-h")==24 && HearthTokens.FontSize("body")==15 && HearthTokens.FontSize("caption")==12,"density does not shrink typography");
        Check(HearthLabels.Complete(),"label dictionary complete");
        Check(HearthLabels.Get("title","Russian")=="Статистика ферм" && HearthLabels.Get("title","de-DE")=="Farmstatistik" && HearthLabels.Get("title","Polish")=="Farm statistics","label language and fallback");
        Check(HearthLabels.Get("status.connected","ru",12).Contains("12") && HearthLabels.Get("nonexistent","de")=="","formatted labels and no visible missing keys");
    }
}
