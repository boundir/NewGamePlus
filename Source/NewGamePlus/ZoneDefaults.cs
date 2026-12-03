using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Boundir.NewGamePlus
{
    public static class ZoneDefaults
    {
        private const string GroundSowTag = "Ground";

        private static readonly HashSet<Zone> zonesBefore = new HashSet<Zone>();

        private static bool watching;

        private static readonly AccessTools.FieldRef<Designator_ZoneAddStockpile, StorageSettingsPreset> PresetOf = FindPreset();

        private static AccessTools.FieldRef<Designator_ZoneAddStockpile, StorageSettingsPreset> FindPreset()
        {
            try
            {
                return AccessTools.FieldRefAccess<Designator_ZoneAddStockpile, StorageSettingsPreset>("preset");
            }
            catch (Exception e)
            {
                Log.Error("[NewGamePlus] Could not tell which kind of stockpile zone is being drawn. Stockpile zones stay untouched. " + e.Message);
                return null;
            }
        }

        public static bool CanGrowInZones(ThingDef plant)
        {
            return plant?.plant != null && plant.plant.Sowable && plant.plant.sowTags.Contains(GroundSowTag);
        }

        public static void BeforeDesignate()
        {
            watching = false;
            Map map = Find.CurrentMap;
            if (map == null)
            {
                return;
            }

            Profile data = PersistentStore.Profile;
            if (!data.farming.AnyZoneSetting && !data.AnyZoneStorage)
            {
                return;
            }

            zonesBefore.Clear();
            zonesBefore.UnionWith(map.zoneManager.AllZones);
            watching = true;
        }

        public static void AfterDesignate(Designator_ZoneAdd __instance)
        {
            if (!watching)
            {
                return;
            }

            watching = false;

            try
            {
                Map map = Find.CurrentMap;
                if (map == null)
                {
                    return;
                }

                Profile data = PersistentStore.Profile;
                List<Zone> zones = map.zoneManager.AllZones;
                for (int i = 0; i < zones.Count; i++)
                {
                    if (zonesBefore.Contains(zones[i]))
                    {
                        continue;
                    }

                    if (zones[i] is Zone_Stockpile stockpile)
                    {
                        Apply(data, stockpile, __instance);
                    }
                    else if (zones[i] is Zone_Growing growing)
                    {
                        Apply(data.farming, growing, map);
                    }
                }
            }
            catch (Exception e)
            {
                Log.ErrorOnce("[NewGamePlus] Could not give a new zone its stored settings: " + e, 71394209);
            }
            finally
            {
                zonesBefore.Clear();
            }
        }

        private static void Apply(Profile data, Zone_Stockpile zone, Designator_ZoneAdd designator)
        {
            if (PresetOf == null || !(designator is Designator_ZoneAddStockpile stockpileDesignator))
            {
                return;
            }

            StoredStorageSettings stored = data.StorageFor(PresetOf(stockpileDesignator));
            if (stored != null)
            {
                zone.settings.CopyFrom(stored.settings);
            }
        }

        private static void Apply(StoredFarming farming, Zone_Growing zone, Map map)
        {
            zone.allowSow = farming.zoneAllowSow;
            zone.allowCut = farming.zoneAllowCut;

            ThingDef plant = farming.zonePlant;
            if (!CanGrowInZones(plant) || !Command_SetPlantToGrow.IsPlantAvailable(plant, map))
            {
                return;
            }

            if (ModsConfig.BiotechActive && (PollutionUtility.SettableEntirelyPolluted(zone) || !PollutionUtility.CanPlantAt(plant, zone)))
            {
                return;
            }

            zone.SetPlantDefToGrow(plant);
        }
    }
}
