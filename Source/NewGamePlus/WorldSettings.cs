using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Boundir.NewGamePlus
{
    public class FactionCount : IExposable
    {
        public FactionDef faction;
        public int count;

        public void ExposeData()
        {
            Scribe_Defs.Look(ref faction, "faction");
            Scribe_Values.Look(ref count, "count", 0);
        }
    }

    public class StoredWorldSettings : IExposable
    {
        // Mirrors the private cap in WorldFactionsUIUtility.
        public const int MaxVisibleFactions = 12;

        public bool enabled;
        public bool seeded;

        public float planetCoverage = 0.3f;
        public OverallRainfall rainfall = OverallRainfall.Normal;
        public OverallTemperature temperature = OverallTemperature.Normal;
        public OverallPopulation population = OverallPopulation.Normal;
        public LandmarkDensity landmarkDensity = LandmarkDensity.Normal;
        public float pollution;
        public int mapSize = GameInitData.DefaultMapSize;
        public Season startingSeason = Season.Undefined;

        public List<FactionCount> factions = new List<FactionCount>();

        public int VisibleFactionCount
        {
            get
            {
                int total = 0;
                foreach (FactionDef faction in FactionGenerator.ConfigurableFactions)
                {
                    if (!faction.hidden)
                    {
                        total += CountFor(faction);
                    }
                }

                return total;
            }
        }

        // Mirrors Page_CreateWorldParams.Reset and ResetFactionCounts.
        public void SeedUntouched()
        {
            planetCoverage = ModsConfig.OdysseyActive ? 0.5f : 0.3f;
            rainfall = OverallRainfall.Normal;
            temperature = OverallTemperature.Normal;
            population = OverallPopulation.Normal;
            landmarkDensity = LandmarkDensity.Normal;
            pollution = ModsConfig.BiotechActive ? 0.05f : 0f;
            mapSize = GameInitData.DefaultMapSize;
            startingSeason = Season.Undefined;

            factions.Clear();
            foreach (FactionDef faction in FactionGenerator.ConfigurableFactions)
            {
                factions.Add(new FactionCount { faction = faction, count = UntouchedCount(faction) });
            }

            seeded = true;
        }

        public void Reset()
        {
            enabled = false;
            SeedUntouched();
            seeded = false;
        }

        private static int UntouchedCount(FactionDef faction)
        {
            foreach (FactionDef other in FactionGenerator.ConfigurableFactions)
            {
                if (other.replacesFaction == faction)
                {
                    return 0;
                }
            }

            return Mathf.Max(0, faction.startingCountAtWorldCreation);
        }

        private FactionCount Entry(FactionDef faction)
        {
            for (int i = 0; i < factions.Count; i++)
            {
                if (factions[i].faction == faction)
                {
                    return factions[i];
                }
            }

            return null;
        }

        // A faction with no entry was installed after these settings were stored: it keeps its untouched count.
        public int CountFor(FactionDef faction)
        {
            FactionCount entry = Entry(faction);
            int count = entry != null ? entry.count : UntouchedCount(faction);
            return Mathf.Clamp(count, 0, faction.maxConfigurableAtWorldCreation);
        }

        public void SetCount(FactionDef faction, int count)
        {
            FactionCount entry = Entry(faction);
            if (entry == null)
            {
                entry = new FactionCount { faction = faction };
                factions.Add(entry);
            }

            entry.count = Mathf.Clamp(count, 0, faction.maxConfigurableAtWorldCreation);
        }

        public List<FactionDef> BuildFactionList()
        {
            List<FactionDef> list = new List<FactionDef>();
            foreach (FactionDef faction in FactionGenerator.ConfigurableFactions)
            {
                int count = CountFor(faction);
                for (int i = 0; i < count; i++)
                {
                    list.Add(faction);
                }
            }

            return list;
        }

        public void CaptureFrom(World world)
        {
            WorldInfo info = world.info;
            if (!seeded)
            {
                SeedUntouched();
            }

            planetCoverage = info.planetCoverage;
            rainfall = info.overallRainfall;
            temperature = info.overallTemperature;
            population = info.overallPopulation;
            landmarkDensity = info.landmarkDensity;
            pollution = info.pollution;
            mapSize = info.initialMapSize.x;

            if (info.factions != null)
            {
                foreach (FactionDef faction in FactionGenerator.ConfigurableFactions)
                {
                    FactionDef local = faction;
                    SetCount(local, info.factions.Count(f => f == local));
                }
            }

            enabled = true;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref enabled, "enabled", false);
            Scribe_Values.Look(ref seeded, "seeded", false);
            Scribe_Values.Look(ref planetCoverage, "planetCoverage", 0.3f);
            Scribe_Values.Look(ref rainfall, "rainfall", OverallRainfall.Normal);
            Scribe_Values.Look(ref temperature, "temperature", OverallTemperature.Normal);
            Scribe_Values.Look(ref population, "population", OverallPopulation.Normal);
            Scribe_Values.Look(ref landmarkDensity, "landmarkDensity", LandmarkDensity.Normal);
            Scribe_Values.Look(ref pollution, "pollution", 0f);
            Scribe_Values.Look(ref mapSize, "mapSize", GameInitData.DefaultMapSize);
            Scribe_Values.Look(ref startingSeason, "startingSeason", Season.Undefined);
            Scribe_Collections.Look(ref factions, "factions", LookMode.Deep);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                factions = factions ?? new List<FactionCount>();
                if (factions.RemoveAll(entry => entry == null || entry.faction == null) > 0)
                {
                    PersistentStore.NotifyPrunedOnLoad();
                }
            }
        }
    }

    public static class WorldSettingsTransfer
    {
        public static void AfterWorldPageReset(
            Page_CreateWorldParams __instance,
            ref float ___planetCoverage,
            ref OverallRainfall ___rainfall,
            ref OverallTemperature ___temperature,
            ref OverallPopulation ___population,
            ref LandmarkDensity ___landmarkDensity,
            ref List<FactionDef> ___factions)
        {
            StoredWorldSettings stored = PersistentStore.Profile.world;
            if (!stored.enabled || !stored.seeded)
            {
                return;
            }

            ___planetCoverage = stored.planetCoverage;
            ___rainfall = stored.rainfall;
            ___temperature = stored.temperature;
            ___population = stored.population;

            if (ModsConfig.OdysseyActive)
            {
                ___landmarkDensity = stored.landmarkDensity;
            }

            if (ModsConfig.BiotechActive)
            {
                __instance.pollution = stored.pollution;
            }

            ___factions = stored.BuildFactionList();

            GameInitData init = Find.GameInitData;
            if (init != null)
            {
                init.mapSize = stored.mapSize;
                init.startingSeason = stored.startingSeason;
            }
        }
    }
}
