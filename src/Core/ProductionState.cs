using System;

namespace FarmChunk.Shared
{
    // Stable names in the optional v1 production extension, not translated wire text.
    internal enum ProductionStatus
    {
        Unknown, Pending, Working, Queued, Empty, NoFuel, NoInputOrFuel,
        NoRoof, SmokeBlocked, NoWind, Blocked, Full, Ready, Fermenting,
        Exposed, NoRoot, RootDepleted, NoFire, Burnt, NoSpace, WrongBiome
    }

    internal static class ProductionRules
    {
        // Only claim a machine is working when all relevant live checks succeeded.
        internal static ProductionStatus Smelter(bool needsInput, int? queue, bool needsFuel, double? fuel,
            bool? roofOk, bool? smokeOk, bool? powerOk, bool live)
        {
            if(needsInput && queue.HasValue && queue.Value==0)
            {
                if(needsFuel && fuel.HasValue && fuel.Value<=0) return ProductionStatus.NoInputOrFuel;
                return ProductionStatus.Empty;
            }
            if(needsFuel && fuel.HasValue && fuel.Value<=0) return ProductionStatus.NoFuel;
            if((needsInput&&!queue.HasValue)||(needsFuel&&!fuel.HasValue)) return ProductionStatus.Unknown;
            if(!live) return ProductionStatus.Queued;
            if(roofOk==false) return ProductionStatus.NoRoof;
            if(smokeOk==false) return ProductionStatus.SmokeBlocked;
            if(powerOk==false) return ProductionStatus.NoWind;
            return roofOk==true&&smokeOk==true&&powerOk==true?ProductionStatus.Working:ProductionStatus.Unknown;
        }

        internal static int? Percent(double? elapsed,double? duration)
        {
            if(!elapsed.HasValue||!duration.HasValue||duration.Value<=0||
                double.IsNaN(elapsed.Value)||double.IsInfinity(elapsed.Value)||
                double.IsNaN(duration.Value)||double.IsInfinity(duration.Value)||elapsed.Value<0) return null;
            return (int)Math.Min(99,Math.Max(0,Math.Floor(elapsed.Value/duration.Value*100)));
        }
    }
}
