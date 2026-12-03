using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using RimWorld;
using Verse;

namespace Boundir.NewGamePlus
{
    public static class PolicyTransfer
    {
        private static bool IsIdeologyFoodPolicy(FoodPolicy policy)
        {
            if (!ModsConfig.IdeologyActive)
            {
                return false;
            }

            string label = policy.label;
            return label == "FoodRestrictionVegetarian".Translate()
                || label == "FoodRestrictionCarnivore".Translate()
                || label == "FoodRestrictionCannibal".Translate()
                || label == "FoodRestrictionInsectMeat".Translate();
        }

        // Mirrors OutfitDatabase.MakeNewOutfit, plus the mod's hit point default.
        public static ApparelPolicy MakeFreshApparelPolicy(int id, string label)
        {
            ApparelPolicy policy = new ApparelPolicy(id, label);
            policy.filter.SetAllow(ThingCategoryDefOf.Apparel, allow: true);
            policy.filter.AllowedHitPointsPercents = PersistentStore.General.outfitsHitpoints;
            return policy;
        }

        // Mirrors FoodRestrictionDatabase.MakeNewFoodRestriction.
        public static FoodPolicy MakeFreshFoodPolicy(int id, string label)
        {
            FoodPolicy policy = new FoodPolicy(id, label);
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefs.Where(x => x.GetStatValueAbstract(StatDefOf.Nutrition) > 0f))
            {
                policy.filter.SetAllow(def, allow: true);
            }

            if (ModsConfig.IdeologyActive)
            {
                policy.filter.SetAllow(SpecialThingFilterDefOf.AllowVegetarian, allow: true);
                policy.filter.SetAllow(SpecialThingFilterDefOf.AllowCarnivore, allow: true);
                policy.filter.SetAllow(SpecialThingFilterDefOf.AllowCannibal, allow: true);
                policy.filter.SetAllow(SpecialThingFilterDefOf.AllowInsectMeat, allow: true);
            }

            if (ModsConfig.BiotechActive)
            {
                policy.filter.SetAllow(ThingDefOf.HemogenPack, allow: false);
            }

            return policy;
        }

        private static List<ThingDef> ApparelDomain()
        {
            return MakeFreshApparelPolicy(0, "").filter.AllowedThingDefs.ToList();
        }

        private static List<ThingDef> FoodDomain()
        {
            return MakeFreshFoodPolicy(0, "").filter.AllowedThingDefs.ToList();
        }

        private static List<ThingDef> ReadingDomain()
        {
            return DefDatabase<ThingDef>.AllDefs.Where(d => d.thingClass.SameOrSubclassOf<Book>()).ToList();
        }

        private static bool AllowsAllOf(ThingFilter filter, List<ThingDef> domain)
        {
            for (int i = 0; i < domain.Count; i++)
            {
                if (!filter.Allows(domain[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private static void RecomputeAllowAll<T>(StoredPolicyCategory<T> store, Func<T, ThingFilter> filterOf, List<ThingDef> domain) where T : Policy
        {
            store.allowAllIds.Clear();
            foreach (T policy in store.policies)
            {
                if (AllowsAllOf(filterOf(policy), domain))
                {
                    store.allowAllIds.Add(policy.id);
                }
            }
        }

        private static void RecomputeOpenApparel()
        {
            RecomputeAllowAll(PersistentStore.Profile.apparel, p => p.filter, ApparelDomain());
        }

        private static void RecomputeOpenFood()
        {
            RecomputeAllowAll(PersistentStore.Profile.food, p => p.filter, FoodDomain());
        }

        private static void RecomputeOpenReading()
        {
            RecomputeAllowAll(PersistentStore.Profile.reading, p => p.defFilter, ReadingDomain());
        }

        private static bool AllowInOpenPolicies<T>(StoredPolicyCategory<T> store, Func<T, ThingFilter> filterOf, List<ThingDef> items, Func<ThingDef, bool> freshAllows) where T : Policy
        {
            bool changed = false;
            foreach (T policy in store.policies)
            {
                if (!store.IsOpen(policy))
                {
                    continue;
                }

                ThingFilter filter = filterOf(policy);
                for (int i = 0; i < items.Count; i++)
                {
                    if (!filter.Allows(items[i]) && (freshAllows == null || freshAllows(items[i])))
                    {
                        filter.SetAllow(items[i], allow: true);
                        changed = true;
                    }
                }
            }

            return changed;
        }

        public static bool AllowNewItems(Profile data, List<ThingDef> newItems)
        {
            bool changed = false;

            if (data.apparel.allowAllIds.Count > 0)
            {
                ThingFilter fresh = MakeFreshApparelPolicy(0, "").filter;
                changed |= AllowInOpenPolicies(data.apparel, p => p.filter, newItems, def => fresh.Allows(def));
            }

            if (data.food.allowAllIds.Count > 0)
            {
                ThingFilter fresh = MakeFreshFoodPolicy(0, "").filter;
                changed |= AllowInOpenPolicies(data.food, p => p.filter, newItems, def => fresh.Allows(def));
            }

            if (data.reading.allowAllIds.Count > 0)
            {
                changed |= AllowInOpenPolicies(data.reading, p => p.defFilter, newItems, def => def.thingClass.SameOrSubclassOf<Book>());
            }

            return changed;
        }

        // What importing used to do for every policy that allowed everything. Runs once, for data stored before open filters tracked new items.
        public static void ReopenOpenPoliciesOverDomain(Profile data)
        {
            if (data.apparel.allowAllIds.Count > 0)
            {
                AllowInOpenPolicies(data.apparel, p => p.filter, ApparelDomain(), null);
            }

            if (data.food.allowAllIds.Count > 0)
            {
                AllowInOpenPolicies(data.food, p => p.filter, FoodDomain(), null);
            }

            if (data.reading.allowAllIds.Count > 0)
            {
                AllowInOpenPolicies(data.reading, p => p.defFilter, ReadingDomain(), null);
            }
        }

        private static T Copy<T>(T source, Func<int, string, T> create) where T : Policy
        {
            T copy = create(source.id, source.label);
            copy.CopyFrom(source);
            copy.label = source.label;
            return copy;
        }

        private static void Capture<T>(StoredPolicyCategory<T> store, List<T> dbPolicies, Func<int, string, T> create, Func<T, bool> exclude = null) where T : Policy
        {
            store.policies.Clear();
            foreach (T policy in dbPolicies)
            {
                if (exclude != null && exclude(policy))
                {
                    continue;
                }

                store.policies.Add(Copy(policy, create));
            }
        }

        public static void CaptureApparel(Game game)
        {
            Capture(PersistentStore.Profile.apparel, game.outfitDatabase.AllOutfits, (id, label) => new ApparelPolicy(id, label));
            RecomputeOpenApparel();
            PawnAssignments.Apparel.ResolveAfterCapture();
        }

        public static void CaptureFood(Game game)
        {
            Capture(PersistentStore.Profile.food, game.foodRestrictionDatabase.AllFoodRestrictions, (id, label) => new FoodPolicy(id, label), IsIdeologyFoodPolicy);
            RecomputeOpenFood();
            PawnAssignments.Food.ResolveAfterCapture();
        }

        public static void CaptureDrugs(Game game)
        {
            Capture(PersistentStore.Profile.drugs, game.drugPolicyDatabase.AllPolicies, (id, label) => new DrugPolicy(id, label));
            PawnAssignments.Drugs.ResolveAfterCapture();
        }

        public static void CaptureReading(Game game)
        {
            Capture(PersistentStore.Profile.reading, game.readingPolicyDatabase.AllReadingPolicies, (id, label) => new ReadingPolicy(id, label));
            RecomputeOpenReading();
            PawnAssignments.Reading.ResolveAfterCapture();
        }

        /// <summary>
        /// Replaces the starting policies of a freshly created game with the stored set.
        /// </summary>
        private static void Import<T>(StoredPolicyCategory<T> store, List<T> dbPolicies, Func<T> makeNew, Func<T, AcceptanceReport> tryDelete,
            Func<T, bool> keep = null) where T : Policy
        {
            if (!store.Active || dbPolicies.Count == 0)
            {
                return;
            }

            T stored = store.Default();
            T dbDefault = dbPolicies[0];
            dbDefault.CopyFrom(stored);
            dbDefault.label = stored.label;

            foreach (T policy in dbPolicies.Skip(1).ToList())
            {
                if (keep != null && keep(policy))
                {
                    continue;
                }

                AcceptanceReport report = tryDelete(policy);
                if (!report.Accepted)
                {
                    Log.Warning("[NewGamePlus] Could not remove starting policy '" + policy.label + "': " + report.Reason);
                }
            }

            for (int i = 1; i < store.policies.Count; i++)
            {
                T added = makeNew();
                added.CopyFrom(store.policies[i]);
                added.label = store.policies[i].label;
            }
        }

        public static void ImportAll(Game game)
        {
            Profile data = PersistentStore.Profile;

            Import(data.apparel, game.outfitDatabase.AllOutfits, game.outfitDatabase.MakeNewOutfit, game.outfitDatabase.TryDelete);
            Import(data.food, game.foodRestrictionDatabase.AllFoodRestrictions, game.foodRestrictionDatabase.MakeNewFoodRestriction, game.foodRestrictionDatabase.TryDelete,
                IsIdeologyFoodPolicy);
            Import(data.drugs, game.drugPolicyDatabase.AllPolicies, game.drugPolicyDatabase.MakeNewDrugPolicy, game.drugPolicyDatabase.TryDelete);
            Import(data.reading, game.readingPolicyDatabase.AllReadingPolicies, game.readingPolicyDatabase.MakeNewReadingPolicy, game.readingPolicyDatabase.TryDelete);

            if (data.food.Active)
            {
                game.foodRestrictionDatabase.CreateIdeologyFoodRestrictions();
            }
        }

        // First-time editing from the main menu starts from the vanilla starting policies.
        public static void SeedApparelIfEmpty()
        {
            if (PersistentStore.Profile.apparel.Active)
            {
                return;
            }

            try
            {
                Capture(PersistentStore.Profile.apparel, new OutfitDatabase().AllOutfits, (id, label) => new ApparelPolicy(id, label));
                RecomputeOpenApparel();
            }
            catch (Exception e)
            {
                Log.Error("[NewGamePlus] Could not seed apparel policies from vanilla: " + e);
            }
        }

        public static void SeedFoodIfEmpty()
        {
            if (PersistentStore.Profile.food.Active)
            {
                return;
            }

            try
            {
                Capture(PersistentStore.Profile.food, new FoodRestrictionDatabase().AllFoodRestrictions, (id, label) => new FoodPolicy(id, label), IsIdeologyFoodPolicy);
                RecomputeOpenFood();
            }
            catch (Exception e)
            {
                Log.Error("[NewGamePlus] Could not seed food policies from vanilla: " + e);
            }
        }

        public static void SeedDrugsIfEmpty()
        {
            if (PersistentStore.Profile.drugs.Active)
            {
                return;
            }

            try
            {
                Capture(PersistentStore.Profile.drugs, new DrugPolicyDatabase().AllPolicies, (id, label) => new DrugPolicy(id, label));
            }
            catch (Exception e)
            {
                Log.Error("[NewGamePlus] Could not seed drug policies from vanilla: " + e);
            }
        }

        public static void AfterStoredApparelEdit()
        {
            StoredPolicyCategory<ApparelPolicy> store = PersistentStore.Profile.apparel;
            store.PruneOpenIds();
            if (MatchesVanilla(store.policies, new OutfitDatabase().AllOutfits, p => FilterPolicyKey(p, p.filter))
                && OpenStateUntouched(store, p => p.filter, ApparelDomain()))
            {
                store.Clear();
            }

            PawnAssignments.SyncAfterPolicyEdit();
            PersistentStore.Save();
        }

        public static void AfterStoredFoodEdit()
        {
            StoredPolicyCategory<FoodPolicy> store = PersistentStore.Profile.food;
            List<FoodPolicy> vanilla = new FoodRestrictionDatabase().AllFoodRestrictions.Where(p => !IsIdeologyFoodPolicy(p)).ToList();
            store.PruneOpenIds();
            if (MatchesVanilla(store.policies, vanilla, p => FilterPolicyKey(p, p.filter))
                && OpenStateUntouched(store, p => p.filter, FoodDomain()))
            {
                store.Clear();
            }

            PawnAssignments.SyncAfterPolicyEdit();
            PersistentStore.Save();
        }

        public static void AfterStoredDrugsEdit()
        {
            StoredPolicyCategory<DrugPolicy> store = PersistentStore.Profile.drugs;
            if (MatchesVanilla(store.policies, new DrugPolicyDatabase().AllPolicies, DrugPolicyKey))
            {
                store.Clear();
            }

            PawnAssignments.SyncAfterPolicyEdit();
            PersistentStore.Save();
        }

        public static void AfterStoredReadingEdit()
        {
            StoredPolicyCategory<ReadingPolicy> store = PersistentStore.Profile.reading;
            store.PruneOpenIds();
            if (MatchesVanilla(store.policies, new ReadingPolicyDatabase().AllReadingPolicies,
                    p => FilterPolicyKey(p, p.defFilter) + "|" + BillRecordKey.FilterKey(p.effectFilter))
                && OpenStateUntouched(store, p => p.defFilter, ReadingDomain()))
            {
                store.Clear();
            }

            PawnAssignments.SyncAfterPolicyEdit();
            PersistentStore.Save();
        }

        private static bool OpenStateUntouched<T>(StoredPolicyCategory<T> store, Func<T, ThingFilter> filterOf, List<ThingDef> domain) where T : Policy
        {
            foreach (T policy in store.policies)
            {
                if (store.IsOpen(policy) != AllowsAllOf(filterOf(policy), domain))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool MatchesVanilla<T>(List<T> stored, List<T> vanilla, Func<T, string> key) where T : Policy
        {
            if (stored.Count != vanilla.Count)
            {
                return false;
            }

            for (int i = 0; i < stored.Count; i++)
            {
                if (key(stored[i]) != key(vanilla[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private static string FilterPolicyKey(Policy policy, ThingFilter filter)
        {
            return policy.id + "|" + policy.label + "|" + BillRecordKey.FilterKey(filter);
        }

        private static string DrugPolicyKey(DrugPolicy policy)
        {
            StringBuilder sb = new StringBuilder(128);
            sb.Append(policy.id).Append('|').Append(policy.label);
            for (int i = 0; i < policy.Count; i++)
            {
                DrugPolicyEntry entry = policy[i];
                sb.Append('|').Append(entry.drug?.defName ?? "?")
                    .Append(entry.allowedForAddiction ? '1' : '0')
                    .Append(entry.allowedForJoy ? '1' : '0')
                    .Append(entry.allowScheduled ? '1' : '0')
                    .Append(entry.takeToInventory)
                    .Append(':').Append(entry.daysFrequency.ToString("F2"))
                    .Append(':').Append(entry.onlyIfMoodBelow.ToString("F2"))
                    .Append(':').Append(entry.onlyIfJoyBelow.ToString("F2"));
            }

            return sb.ToString();
        }

        public static void SeedReadingIfEmpty()
        {
            if (PersistentStore.Profile.reading.Active)
            {
                return;
            }

            try
            {
                Capture(PersistentStore.Profile.reading, new ReadingPolicyDatabase().AllReadingPolicies, (id, label) => new ReadingPolicy(id, label));
                RecomputeOpenReading();
            }
            catch (Exception e)
            {
                Log.Error("[NewGamePlus] Could not seed reading policies from vanilla: " + e);
            }
        }
    }
}
