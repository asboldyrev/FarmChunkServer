using System;
using FarmChunkClient;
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
    }
}
