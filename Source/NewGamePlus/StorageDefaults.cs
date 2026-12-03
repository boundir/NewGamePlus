using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Boundir.NewGamePlus
{
    /// <summary>
    /// The settings a storage building type, or a kind of stockpile zone, is placed with.
    /// </summary>
    public class StoredStorageSettings : IExposable
    {
        public ThingDef building;

        // The name of a StorageSettingsPreset when this is for a kind of stockpile zone; null for a building type.
        public string zone;

        public StorageSettings settings = new StorageSettings();
        public bool open;

        public bool IsZone => building == null && StorageDefaults.TryParseZone(zone, out _);

        public string LabelCap
        {
            get
            {
                if (building != null)
                {
                    return building.LabelCap;
                }

                return StorageDefaults.TryParseZone(zone, out StorageSettingsPreset preset) ? preset.PresetName().CapitalizeFirst() : zone;
            }
        }

        public void ExposeData()
        {
            Scribe_Defs.Look(ref building, "building");
            Scribe_Values.Look(ref zone, "zone");
            Scribe_Deep.Look(ref settings, "settings");
            Scribe_Values.Look(ref open, "open", false);

            if (Scribe.mode == LoadSaveMode.PostLoadInit && settings == null)
            {
                settings = new StorageSettings();
            }
        }
    }

    public static class StorageDefaults
    {
        public static readonly StorageSettingsPreset[] ZoneKinds = { StorageSettingsPreset.DefaultStockpile, StorageSettingsPreset.DumpingStockpile };

        private static readonly Dictionary<ThingDef, StorageSettings> untouched = new Dictionary<ThingDef, StorageSettings>();

        private static readonly Dictionary<StorageSettingsPreset, StorageSettings> untouchedZones = new Dictionary<StorageSettingsPreset, StorageSettings>();

        private static readonly List<ThingDef> buildings = new List<ThingDef>();

        public static List<ThingDef> Buildings => buildings;

        public static bool TryParseZone(string zone, out StorageSettingsPreset preset)
        {
            preset = StorageSettingsPreset.DefaultStockpile;
            if (zone.NullOrEmpty() || !Enum.TryParse(zone, out preset))
            {
                return false;
            }

            return Array.IndexOf(ZoneKinds, preset) >= 0;
        }

        public static void Initialize()
        {
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                StorageSettings current = def.building?.defaultStorageSettings;
                if (current?.filter == null || untouched.ContainsKey(def))
                {
                    continue;
                }

                StorageSettings copy = new StorageSettings();
                copy.CopyFrom(current);
                untouched.Add(def, copy);
                buildings.Add(def);
            }

            buildings.SortBy(def => def.label ?? def.defName);

            foreach (StorageSettingsPreset preset in ZoneKinds)
            {
                if (!untouchedZones.ContainsKey(preset))
                {
                    StorageSettings fresh = new StorageSettings();
                    fresh.SetFromPreset(preset);
                    untouchedZones.Add(preset, fresh);
                }
            }
        }

        public static StorageSettings Untouched(ThingDef building)
        {
            return untouched.TryGetValue(building, out StorageSettings settings) ? settings : null;
        }

        public static StorageSettings Untouched(StorageSettingsPreset zone)
        {
            return untouchedZones.TryGetValue(zone, out StorageSettings settings) ? settings : null;
        }

        public static StorageSettings Untouched(StoredStorageSettings stored)
        {
            if (stored.building != null)
            {
                return Untouched(stored.building);
            }

            return TryParseZone(stored.zone, out StorageSettingsPreset preset) ? Untouched(preset) : null;
        }

        public static StoredStorageSettings Store(ThingDef building)
        {
            Profile data = PersistentStore.Profile;
            StoredStorageSettings stored = data.StorageFor(building);
            if (stored != null)
            {
                return stored;
            }

            stored = new StoredStorageSettings { building = building, open = true };
            return Add(data, stored);
        }

        public static StoredStorageSettings Store(StorageSettingsPreset zone)
        {
            Profile data = PersistentStore.Profile;
            StoredStorageSettings stored = data.StorageFor(zone);
            if (stored != null)
            {
                return stored;
            }

            stored = new StoredStorageSettings { zone = zone.ToString(), open = true };
            return Add(data, stored);
        }

        private static StoredStorageSettings Add(Profile data, StoredStorageSettings stored)
        {
            StorageSettings source = Untouched(stored);
            if (source != null)
            {
                stored.settings.CopyFrom(source);
            }

            data.storage.Add(stored);
            return stored;
        }

        public static void RecomputeOpen(StoredStorageSettings stored)
        {
            StorageSettings fresh = Untouched(stored);
            stored.open = fresh != null && OpenFilters.AllowsAtLeast(stored.settings.filter, fresh.filter);
        }

        public static void Refresh()
        {
            Profile data = PersistentStore.Profile;
            foreach (KeyValuePair<ThingDef, StorageSettings> pair in untouched)
            {
                StoredStorageSettings stored = data.StorageFor(pair.Key);
                pair.Key.building.defaultStorageSettings.CopyFrom(stored != null ? stored.settings : pair.Value);
            }
        }
    }
}
