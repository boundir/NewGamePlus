using System;
using System.Collections.Generic;
using System.IO;
using Verse;

namespace Boundir.NewGamePlus
{
    public static class OpenFilters
    {
        private static string KnownItemsPath => Path.Combine(Path.GetDirectoryName(PersistentStore.FilePath), "KnownItems.txt");

        public static bool AllowsAtLeast(ThingFilter filter, ThingFilter fresh)
        {
            if (filter == null || fresh == null)
            {
                return false;
            }

            foreach (ThingDef def in fresh.AllowedThingDefs)
            {
                if (!filter.Allows(def))
                {
                    return false;
                }
            }

            return true;
        }

        public static void Startup()
        {
            PersistentData data = PersistentStore.Data;
            List<Profile> profiles = PersistentStore.Profiles;
            bool sharedChanged = false;
            HashSet<Profile> changedProfiles = new HashSet<Profile>();

            if (!data.openFiltersMigrated)
            {
                foreach (Profile profile in profiles)
                {
                    PolicyTransfer.ReopenOpenPoliciesOverDomain(profile);
                    changedProfiles.Add(profile);
                }

                data.openFiltersMigrated = true;
                sharedChanged = true;
            }

            List<ThingDef> current = DefDatabase<ThingDef>.AllDefsListForReading;
            HashSet<string> known = ReadKnownItems();
            bool anyNew = false;

            if (known != null)
            {
                List<ThingDef> newItems = new List<ThingDef>();
                for (int i = 0; i < current.Count; i++)
                {
                    if (!known.Contains(current[i].defName))
                    {
                        newItems.Add(current[i]);
                    }
                }

                anyNew = newItems.Count > 0;
                if (anyNew)
                {
                    // Every profile, not only the active one.
                    foreach (Profile profile in profiles)
                    {
                        if (AllowNewItems(profile, newItems))
                        {
                            changedProfiles.Add(profile);
                        }
                    }

                    if (AllowNewItemsInBills(data, newItems))
                    {
                        data.billStamp++;
                        sharedChanged = true;
                    }
                }
            }

            if (known == null || anyNew || known.Count != current.Count)
            {
                WriteKnownItems(current);
            }

            if (sharedChanged)
            {
                PersistentStore.SaveShared();
            }

            foreach (Profile profile in changedProfiles)
            {
                PersistentStore.SaveProfile(profile);
            }
        }

        private static bool AllowNewItems(Profile data, List<ThingDef> newItems)
        {
            bool changed = PolicyTransfer.AllowNewItems(data, newItems);

            foreach (StoredStorageSettings stored in data.storage)
            {
                ThingFilter fresh = stored.open ? StorageDefaults.Untouched(stored)?.filter : null;
                if (fresh == null)
                {
                    continue;
                }

                foreach (ThingDef def in newItems)
                {
                    if (fresh.Allows(def) && !stored.settings.filter.Allows(def))
                    {
                        stored.settings.filter.SetAllow(def, allow: true);
                        changed = true;
                    }
                }
            }

            return changed;
        }

        private static bool AllowNewItemsInBills(PersistentData data, List<ThingDef> newItems)
        {
            bool changed = false;
            HashSet<ThingDef> newSet = new HashSet<ThingDef>(newItems);
            foreach (BenchBillPreset bench in data.billLibrary)
            {
                changed |= AllowNewItems(bench, newItems, newSet);
            }

            foreach (ColonyBillCapture capture in data.billCaptures)
            {
                foreach (BenchBillPreset bench in capture.benches)
                {
                    changed |= AllowNewItems(bench, newItems, newSet);
                }
            }

            return changed;
        }

        private static bool AllowNewItems(BenchBillPreset bench, List<ThingDef> newItems, HashSet<ThingDef> newSet)
        {
            bool changed = false;
            foreach (BillRecord record in bench.bills)
            {
                changed |= AllowNewItems(record, newItems, newSet);
            }

            return changed;
        }

        private static bool AllowNewItems(BillRecord record, List<ThingDef> newItems, HashSet<ThingDef> newSet)
        {
            ThingFilter filter = record.ingredientFilter;
            ThingFilter fresh = record.recipe?.defaultIngredientFilter;
            if (filter == null || fresh == null)
            {
                return false;
            }

            ThingFilter limit = record.recipe.fixedIngredientFilter;

            List<ThingDef> toAllow = null;
            foreach (ThingDef def in newItems)
            {
                if (fresh.Allows(def) && (limit == null || limit.Allows(def)) && !filter.Allows(def))
                {
                    toAllow = toAllow ?? new List<ThingDef>();
                    toAllow.Add(def);
                }
            }

            if (toAllow == null)
            {
                return false;
            }

            foreach (ThingDef def in fresh.AllowedThingDefs)
            {
                if (newSet.Contains(def) || (limit != null && !limit.Allows(def)))
                {
                    continue;
                }

                if (!filter.Allows(def))
                {
                    return false;
                }
            }

            foreach (ThingDef def in toAllow)
            {
                filter.SetAllow(def, allow: true);
            }

            return true;
        }

        private static HashSet<string> ReadKnownItems()
        {
            try
            {
                string path = KnownItemsPath;
                return File.Exists(path) ? new HashSet<string>(File.ReadAllLines(path)) : null;
            }
            catch (Exception e)
            {
                Log.Warning("[NewGamePlus] Could not read the list of known items; nothing is treated as new this session. " + e.Message);
                return null;
            }
        }

        private static void WriteKnownItems(List<ThingDef> current)
        {
            try
            {
                string[] lines = new string[current.Count];
                for (int i = 0; i < current.Count; i++)
                {
                    lines[i] = current[i].defName;
                }

                File.WriteAllLines(KnownItemsPath, lines);
            }
            catch (Exception e)
            {
                Log.Warning("[NewGamePlus] Could not write the list of known items; open filters may miss items from mods installed next. " + e.Message);
            }
        }
    }
}
