using RimWorld;
using Verse;

namespace Boundir.NewGamePlus
{
    public static class GameSettings
    {
        public static void DefaultPlaySettings(PlaySettings __instance)
        {
            __instance.autoHomeArea = PersistentStore.General.autoExpandHomeArea;
            __instance.autoRebuild = PersistentStore.General.autoRebuild;
            __instance.showZones = PersistentStore.General.showZones;
            __instance.showLearningHelper = PersistentStore.General.showLearningHelper;

            __instance.lockNorthUp = PersistentStore.General.lockNorthUp;
            __instance.usePlanetDayNightSystem = PersistentStore.General.usePlanetDayNightSystem;
            __instance.showImportantExpandingIcons = PersistentStore.General.showImportantExpandingIcons;
            __instance.showBasesExpandingIcons = PersistentStore.General.showBasesExpandingIcons;
            __instance.showExpandingLandmarks = PersistentStore.General.showExpandingLandmarks;
            __instance.showWorldFeatures = PersistentStore.General.showWorldFeatures;

            // Medical Care
            __instance.defaultCareForColonist = PersistentStore.General.medicalCareColonist;
            __instance.defaultCareForPrisoner = PersistentStore.General.medicalCarePrisoner;
            __instance.defaultCareForTamedAnimal = PersistentStore.General.medicalCareColonyAnimal;

            if (ModsConfig.IdeologyActive)
            {
                __instance.defaultCareForSlave = PersistentStore.General.medicalCareSlave;
            }

            if (ModsConfig.AnomalyActive)
            {
                __instance.defaultCareForEntities = PersistentStore.General.medicalCareEntities;
                __instance.defaultCareForGhouls = PersistentStore.General.medicalCareGhouls;
            }

            __instance.defaultCareForFriendlyFaction = PersistentStore.General.medicalCareFriendlyFaction;
            __instance.defaultCareForNeutralFaction = PersistentStore.General.medicalCareNeutralFaction;
            __instance.defaultCareForHostileFaction = PersistentStore.General.medicalCareHostileFaction;

            __instance.defaultCareForNoFaction = PersistentStore.General.medicalCareNoFaction;
            __instance.defaultCareForWildlife = PersistentStore.General.medicalCareWildlife;

            __instance.useWorkPriorities = PersistentStore.General.workPriorities;
        }
    }
}
