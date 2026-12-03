using System;
using System.Reflection;
using Verse;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;

namespace Boundir.NewGamePlus
{
    [StaticConstructorOnStartup]
    public static class OnGameStart
    {
        static OnGameStart()
        {
            Log.Message("New Game Plus loaded.");
            Harmony harmony = new Harmony("RimWorld.Boundir.NewGamePlus");

            harmony.Patch(
                original: AccessTools.Constructor(type: typeof(PlaySettings)),
                postfix: new HarmonyMethod(methodType: typeof(GameSettings), methodName: nameof(GameSettings.DefaultPlaySettings))
            );
            Patch(
                harmony,
                original: AccessTools.Method(type: typeof(FactionGenerator), name: nameof(FactionGenerator.NewGeneratedFaction), parameters: new[] { typeof(PlanetLayer), typeof(FactionGeneratorParms) }),
                feature: "faction reward preferences",
                postfix: new HarmonyMethod(methodType: typeof(FactionRewards), methodName: nameof(FactionRewards.SetFactionPreferences))
            );
            harmony.Patch(
                original: AccessTools.Constructor(type: typeof(OutfitDatabase)),
                postfix: new HarmonyMethod(methodType: typeof(Outfits), methodName: nameof(Outfits.OutfitHitPoints))
            );
            harmony.Patch(
                original: AccessTools.Method(type: typeof(OutfitDatabase), name: nameof(OutfitDatabase.MakeNewOutfit)),
                postfix: new HarmonyMethod(methodType: typeof(Outfits), methodName: nameof(Outfits.OnNewOutfit))
            );
            harmony.Patch(
                original: AccessTools.Method(type: typeof(BillUtility), name: nameof(BillUtility.MakeNewBill)),
                postfix: new HarmonyMethod(methodType: typeof(ProductionBills), methodName: nameof(ProductionBills.OnNewBill))
            );
            harmony.Patch(
                original: AccessTools.Method(type: typeof(StoryWatcher_PopAdaptation), name: nameof(StoryWatcher_PopAdaptation.Notify_PawnEvent)),
                postfix: new HarmonyMethod(methodType: typeof(OnPawnJoin), nameof(OnPawnJoin.HostilityResponse))
            );

            harmony.Patch(
                original: AccessTools.Method(type: typeof(GameDataSaveLoader), name: nameof(GameDataSaveLoader.SaveGame)),
                postfix: new HarmonyMethod(methodType: typeof(OnGameSave), methodName: nameof(OnGameSave.AfterSaveGame))
            );
            harmony.Patch(
                original: AccessTools.Method(type: typeof(Page_SelectStoryteller), name: nameof(Page_SelectStoryteller.PreOpen)),
                postfix: new HarmonyMethod(methodType: typeof(StorytellerTransfer), methodName: nameof(StorytellerTransfer.ApplyPreset))
            );

            harmony.Patch(
                original: AccessTools.Method(type: typeof(ITab_Bills), name: "FillTab"),
                postfix: new HarmonyMethod(methodType: typeof(BillsTabImport), methodName: nameof(BillsTabImport.DrawImportButton))
            );

            Patch(
                harmony,
                original: AccessTools.Method(type: typeof(Pawn_GuestTracker), name: nameof(Pawn_GuestTracker.SetGuestStatus)),
                feature: "pawn group assignments for prisoners, slaves and freed pawns",
                prefix: new HarmonyMethod(methodType: typeof(PawnAssignments), methodName: nameof(PawnAssignments.BeforeGuestStatus)),
                postfix: new HarmonyMethod(methodType: typeof(PawnAssignments), methodName: nameof(PawnAssignments.AfterGuestStatus))
            );
            Patch(
                harmony,
                original: AccessTools.Method(type: typeof(Pawn_AgeTracker), name: "RecalculateLifeStageIndex"),
                feature: "pawn group assignments for children growing up",
                prefix: new HarmonyMethod(methodType: typeof(PawnAssignments), methodName: nameof(PawnAssignments.BeforeLifeStage)),
                postfix: new HarmonyMethod(methodType: typeof(PawnAssignments), methodName: nameof(PawnAssignments.AfterLifeStage))
            );
            Patch(
                harmony,
                original: AccessTools.Method(type: typeof(Pawn_MutantTracker), name: nameof(Pawn_MutantTracker.Turn)),
                feature: "pawn group assignments for colonists turned into ghouls",
                prefix: new HarmonyMethod(methodType: typeof(PawnAssignments), methodName: nameof(PawnAssignments.BeforeTurn)),
                postfix: new HarmonyMethod(methodType: typeof(PawnAssignments), methodName: nameof(PawnAssignments.AfterTurn))
            );
            Patch(
                harmony,
                original: AccessTools.Method(type: typeof(QuestPart_ExtraFaction), name: nameof(QuestPart_ExtraFaction.Notify_QuestSignalReceived)),
                feature: "pawn group assignments for guests who join for good",
                prefix: new HarmonyMethod(methodType: typeof(PawnAssignments), methodName: nameof(PawnAssignments.BeforeLodgerSignal)),
                postfix: new HarmonyMethod(methodType: typeof(PawnAssignments), methodName: nameof(PawnAssignments.AfterLodgerSignal))
            );
            Patch(
                harmony,
                original: AccessTools.Method(type: typeof(ResurrectionUtility), name: nameof(ResurrectionUtility.TryResurrect)),
                feature: "leaving resurrected pawns as they were",
                prefix: new HarmonyMethod(methodType: typeof(PawnAssignments), methodName: nameof(PawnAssignments.BeforeResurrect)),
                finalizer: new HarmonyMethod(methodType: typeof(PawnAssignments), methodName: nameof(PawnAssignments.AfterResurrect))
            );

            Patch(
                harmony,
                original: AccessTools.Method(type: typeof(Page_CreateWorldParams), name: nameof(Page_CreateWorldParams.Reset)),
                feature: "stored world settings",
                postfix: new HarmonyMethod(methodType: typeof(WorldSettingsTransfer), methodName: nameof(WorldSettingsTransfer.AfterWorldPageReset))
            );

            HarmonyMethod startingXenotype = new HarmonyMethod(methodType: typeof(BiotechDefaultsTransfer), methodName: nameof(BiotechDefaultsTransfer.AfterDefaultStartingRequest));
            Patch(
                harmony,
                original: AccessTools.PropertyGetter(type: typeof(StartingPawnUtility), name: "DefaultStartingPawnRequest"),
                feature: "the starting xenotype of starting colonists",
                postfix: startingXenotype
            );
            Patch(
                harmony,
                original: AccessTools.PropertyGetter(type: typeof(Dialog_ChooseNewWanderers), name: "DefaultStartingPawnRequest"),
                feature: "the starting xenotype of new wanderers",
                postfix: startingXenotype
            );
            Patch(
                harmony,
                original: AccessTools.Method(type: typeof(Pawn_RelationsTracker), name: nameof(Pawn_RelationsTracker.GetPregnancyApproachForPartner)),
                feature: "the pregnancy approach of new couples",
                prefix: new HarmonyMethod(methodType: typeof(BiotechDefaultsTransfer), methodName: nameof(BiotechDefaultsTransfer.BeforePregnancyApproach))
            );
            Patch(
                harmony,
                original: AccessTools.Method(type: typeof(PregnancyUtility), name: nameof(PregnancyUtility.ApplyBirthOutcome)),
                feature: "baby feeding choices",
                postfix: new HarmonyMethod(methodType: typeof(BiotechDefaultsTransfer), methodName: nameof(BiotechDefaultsTransfer.AfterBirth))
            );
            Patch(
                harmony,
                original: AccessTools.Constructor(type: typeof(MechanitorControlGroup), parameters: new[] { typeof(Pawn_MechanitorTracker) }),
                feature: "mech work modes of new control groups",
                postfix: new HarmonyMethod(methodType: typeof(BiotechDefaultsTransfer), methodName: nameof(BiotechDefaultsTransfer.AfterControlGroupCreated))
            );

            HarmonyMethod settled = new HarmonyMethod(methodType: typeof(PawnAssignments), methodName: nameof(PawnAssignments.Settled));
            Patch(
                harmony,
                original: AccessTools.Method(type: typeof(SettleInExistingMapUtility), name: nameof(SettleInExistingMapUtility.Settle)),
                feature: "stored areas on a map settled by caravan",
                postfix: settled
            );
            Patch(
                harmony,
                original: AccessTools.Method(type: typeof(GravshipUtility), name: nameof(GravshipUtility.SettleTile)),
                feature: "stored areas on a map settled from a gravship",
                postfix: settled
            );

            HarmonyMethod filterTreeGuard = new HarmonyMethod(methodType: typeof(FilterTreeGuard), methodName: nameof(FilterTreeGuard.Transpiler));
            Patch(
                harmony,
                original: AccessTools.Method(type: typeof(Listing_TreeThingFilter), name: "DoCategoryChildren"),
                feature: "editing stored filters from the main menu",
                transpiler: filterTreeGuard
            );
            Patch(
                harmony,
                original: AccessTools.Method(type: typeof(QuickSearchFilter), name: nameof(QuickSearchFilter.Matches), parameters: new[] { typeof(ThingDef) }),
                feature: "searching stored filters from the main menu",
                transpiler: filterTreeGuard
            );

            Patch(
                harmony,
                original: AccessTools.Method(type: typeof(Designator_ZoneAdd), name: nameof(Designator_ZoneAdd.DesignateMultiCell)),
                feature: "stored settings of new stockpile and growing zones",
                prefix: new HarmonyMethod(methodType: typeof(ZoneDefaults), methodName: nameof(ZoneDefaults.BeforeDesignate)),
                postfix: new HarmonyMethod(methodType: typeof(ZoneDefaults), methodName: nameof(ZoneDefaults.AfterDesignate))
            );
            Patch(
                harmony,
                original: AccessTools.Method(type: typeof(StorageSettingsClipboard), name: nameof(StorageSettingsClipboard.CopyPasteGizmosFor)),
                feature: "pasting from the storage library",
                postfix: new HarmonyMethod(methodType: typeof(StorageLibrary), methodName: nameof(StorageLibrary.AddPasteStoredGizmo))
            );
            Patch(
                harmony,
                original: AccessTools.Method(type: typeof(Pawn), name: nameof(Pawn.Notify_DisabledWorkTypesChanged)),
                feature: "the work table for work that becomes available to a pawn",
                prefix: new HarmonyMethod(methodType: typeof(WorkTables), methodName: nameof(WorkTables.BeforeDisabledWorkChanged)),
                postfix: new HarmonyMethod(methodType: typeof(WorkTables), methodName: nameof(WorkTables.AfterDisabledWorkChanged))
            );

            LongEventHandler.ExecuteWhenFinished(AfterAllModsLoaded);
        }

        private static void AfterAllModsLoaded()
        {
            PersistentStore.EnsureLoaded();

            try
            {
                StorageDefaults.Initialize();
                GrowerDefaults.Initialize();
                OpenFilters.Startup();
                StorageDefaults.Refresh();
                GrowerDefaults.Refresh();
            }
            catch (Exception e)
            {
                Log.Error("[NewGamePlus] Could not apply stored storage settings and open filters: " + e);
            }
        }

        private static void Patch(Harmony harmony, MethodBase original, string feature, HarmonyMethod prefix = null, HarmonyMethod postfix = null,
            HarmonyMethod transpiler = null, HarmonyMethod finalizer = null)
        {
            if (original == null)
            {
                Log.Error("[NewGamePlus] Could not find the game method behind " + feature + ". That feature is disabled, the rest of the mod still works.");
                return;
            }

            harmony.Patch(original: original, prefix: prefix, postfix: postfix, transpiler: transpiler, finalizer: finalizer);
        }
    }
}
