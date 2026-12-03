using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Boundir.NewGamePlus
{
    public class StoredGrowerPlant : IExposable
    {
        public ThingDef building;
        public ThingDef plant;

        public void ExposeData()
        {
            Scribe_Defs.Look(ref building, "building");
            Scribe_Defs.Look(ref plant, "plant");
        }
    }

    public class StoredFarming : IExposable
    {
        public ThingDef zonePlant;
        public bool zoneAllowSow = true;
        public bool zoneAllowCut = true;

        public List<StoredGrowerPlant> growers = new List<StoredGrowerPlant>();

        public List<AutoSlaughterConfig> slaughter = new List<AutoSlaughterConfig>();

        public bool AnyZoneSetting => zonePlant != null || !zoneAllowSow || !zoneAllowCut;

        public ThingDef PlantFor(ThingDef building)
        {
            for (int i = 0; i < growers.Count; i++)
            {
                if (growers[i].building == building)
                {
                    return growers[i].plant;
                }
            }

            return null;
        }

        public void SetPlant(ThingDef building, ThingDef plant)
        {
            growers.RemoveAll(g => g.building == building);
            if (plant != null)
            {
                growers.Add(new StoredGrowerPlant { building = building, plant = plant });
            }
        }

        public AutoSlaughterConfig SlaughterFor(ThingDef animal)
        {
            for (int i = 0; i < slaughter.Count; i++)
            {
                if (slaughter[i].animal == animal)
                {
                    return slaughter[i];
                }
            }

            return null;
        }

        public void ExposeData()
        {
            Scribe_Defs.Look(ref zonePlant, "zonePlant");
            Scribe_Values.Look(ref zoneAllowSow, "zoneAllowSow", true);
            Scribe_Values.Look(ref zoneAllowCut, "zoneAllowCut", true);
            Scribe_Collections.Look(ref growers, "growers", LookMode.Deep);
            Scribe_Collections.Look(ref slaughter, "slaughter", LookMode.Deep);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                growers = growers ?? new List<StoredGrowerPlant>();
                if (growers.RemoveAll(g => g == null || g.building == null || g.plant == null) > 0)
                {
                    PersistentStore.NotifyPrunedOnLoad();
                }

                slaughter = slaughter ?? new List<AutoSlaughterConfig>();
                if (slaughter.RemoveAll(c => c == null || c.animal == null) > 0)
                {
                    PersistentStore.NotifyPrunedOnLoad();
                }
            }
        }
    }

    public static class GrowerDefaults
    {
        private static readonly Dictionary<ThingDef, ThingDef> untouched = new Dictionary<ThingDef, ThingDef>();

        private static readonly List<ThingDef> buildings = new List<ThingDef>();

        public static List<ThingDef> Buildings => buildings;

        public static void Initialize()
        {
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (def.building?.sowTag == null || def.thingClass == null || !typeof(Building_PlantGrower).IsAssignableFrom(def.thingClass)
                    || untouched.ContainsKey(def))
                {
                    continue;
                }

                untouched.Add(def, def.building.defaultPlantToGrow);
                buildings.Add(def);
            }

            buildings.SortBy(def => def.label ?? def.defName);
        }

        public static ThingDef Untouched(ThingDef building)
        {
            return untouched.TryGetValue(building, out ThingDef plant) ? plant : null;
        }

        public static bool CanStartWith(ThingDef building, ThingDef plant)
        {
            return plant?.plant != null && plant.plant.Sowable && plant.plant.sowTags.Contains(building.building.sowTag)
                && plant.plant.sowResearchPrerequisites.NullOrEmpty();
        }

        public static IEnumerable<ThingDef> PlantsFor(ThingDef building)
        {
            return DefDatabase<ThingDef>.AllDefsListForReading.Where(plant => CanStartWith(building, plant)).OrderBy(plant => plant.label);
        }

        public static void Refresh()
        {
            StoredFarming farming = PersistentStore.Profile.farming;
            foreach (KeyValuePair<ThingDef, ThingDef> pair in untouched)
            {
                ThingDef stored = farming.PlantFor(pair.Key);
                pair.Key.building.defaultPlantToGrow = CanStartWith(pair.Key, stored) ? stored : pair.Value;
            }
        }
    }

    public static class AutoSlaughterDefaults
    {
        public static bool IsUntouched(AutoSlaughterConfig config)
        {
            return config.maxTotal == AutoSlaughterConfig.NoLimit && config.maxMales == AutoSlaughterConfig.NoLimit
                && config.maxMalesYoung == AutoSlaughterConfig.NoLimit && config.maxFemales == AutoSlaughterConfig.NoLimit
                && config.maxFemalesYoung == AutoSlaughterConfig.NoLimit && !config.allowSlaughterPregnant && !config.allowSlaughterBonded;
        }

        public static void Copy(AutoSlaughterConfig from, AutoSlaughterConfig to)
        {
            to.maxTotal = from.maxTotal;
            to.maxMales = from.maxMales;
            to.maxMalesYoung = from.maxMalesYoung;
            to.maxFemales = from.maxFemales;
            to.maxFemalesYoung = from.maxFemalesYoung;
            to.allowSlaughterPregnant = from.allowSlaughterPregnant;
            to.allowSlaughterBonded = from.allowSlaughterBonded;

            to.uiMaxTotalBuffer = null;
            to.uiMaxMalesBuffer = null;
            to.uiMaxMalesYoungBuffer = null;
            to.uiMaxFemalesBuffer = null;
            to.uiMaxFemalesYoungBuffer = null;
        }

        // The animal types the game lists in its own auto-slaughter window.
        public static IEnumerable<ThingDef> Animals()
        {
            return DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def.race != null && def.race.Animal && !def.race.Dryad && !def.IsCorpse && def.GetStatValueAbstract(StatDefOf.Wildness) < 1f)
                .OrderBy(def => def.label);
        }

        /// <summary>
        /// Gives a colony map the stored limits, for the animal types still untouched there.
        /// </summary>
        public static void ApplyTo(Map map)
        {
            List<AutoSlaughterConfig> stored = PersistentStore.Profile.farming.slaughter;
            AutoSlaughterManager manager = map?.autoSlaughterManager;
            if (manager == null || stored.Count == 0)
            {
                return;
            }

            bool changed = false;
            for (int i = 0; i < stored.Count; i++)
            {
                if (IsUntouched(stored[i]))
                {
                    continue;
                }

                AutoSlaughterConfig onMap = manager.configs.Find(c => c.animal == stored[i].animal);
                if (onMap != null && IsUntouched(onMap))
                {
                    Copy(stored[i], onMap);
                    changed = true;
                }
            }

            if (changed)
            {
                manager.Notify_ConfigChanged();
            }
        }

        /// <summary>
        /// Stores the limits of every animal type that has some on this map. Other stored animal types are left alone.
        /// </summary>
        public static int CaptureFrom(Map map)
        {
            StoredFarming farming = PersistentStore.Profile.farming;
            AutoSlaughterManager manager = map?.autoSlaughterManager;
            if (manager == null)
            {
                return 0;
            }

            int captured = 0;
            foreach (AutoSlaughterConfig onMap in manager.configs)
            {
                if (onMap.animal == null || IsUntouched(onMap))
                {
                    continue;
                }

                AutoSlaughterConfig stored = farming.SlaughterFor(onMap.animal);
                if (stored == null)
                {
                    stored = new AutoSlaughterConfig { animal = onMap.animal };
                    farming.slaughter.Add(stored);
                }

                Copy(onMap, stored);
                captured++;
            }

            return captured;
        }
    }
}
