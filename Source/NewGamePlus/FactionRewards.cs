using RimWorld;
using Verse;

namespace Boundir.NewGamePlus
{
    public class FactionRewardOverride : IExposable
    {
        public FactionDef faction;
        public bool goodwill = true;
        public bool honor = true;

        public void ExposeData()
        {
            Scribe_Defs.Look(ref faction, "faction");
            Scribe_Values.Look(ref goodwill, "goodwill", true);
            Scribe_Values.Look(ref honor, "honor", true);
        }
    }

    public static class FactionRewards
    {
        public static void SetFactionPreferences(Faction __result)
        {
            if (__result == null)
            {
                return;
            }

            FactionRewardOverride custom = PersistentStore.Profile.FactionRewardFor(__result.def);
            __result.allowGoodwillRewards = custom?.goodwill ?? PersistentStore.General.allowGoodwillRewards;
            __result.allowRoyalFavorRewards = custom?.honor ?? PersistentStore.General.allowRoyalFavorRewards;
        }
    }
}
