using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using RimWorld;

namespace Boundir.NewGamePlus
{
    public class GeneralSettings : IExposable
    {
        private static Vector2 scrollPositionVector;

        private static float generalTabHeight;

        private const float TAB_BOTTOM_PADDING = 12f;

        public bool allowRoyalFavorRewards = true;
        public bool allowGoodwillRewards = true;
        public bool autoExpandHomeArea = true;
        public bool autoRebuild = false;
        public bool showZones = true;
        public bool workPriorities = false;

        public bool showLearningHelper = true;
        public bool lockNorthUp = true;
        public bool usePlanetDayNightSystem = true;
        public bool showImportantExpandingIcons = true;
        public bool showBasesExpandingIcons = true;
        public bool showExpandingLandmarks = false;
        public bool showWorldFeatures = true;

        public HostilityResponseMode threatResponseMode = HostilityResponseMode.Flee;

        public FloatRange outfitsHitpoints = FloatRange.ZeroToOne;

        public MedicalCareCategory medicalCareColonist = MedicalCareCategory.Best;
        public MedicalCareCategory medicalCareColonyAnimal = MedicalCareCategory.HerbalOrWorse;
        public MedicalCareCategory medicalCarePrisoner = MedicalCareCategory.HerbalOrWorse;
        public MedicalCareCategory medicalCareSlave = MedicalCareCategory.HerbalOrWorse;
        public MedicalCareCategory medicalCareFriendlyFaction = MedicalCareCategory.HerbalOrWorse;
        public MedicalCareCategory medicalCareNeutralFaction = MedicalCareCategory.HerbalOrWorse;
        public MedicalCareCategory medicalCareHostileFaction = MedicalCareCategory.HerbalOrWorse;
        public MedicalCareCategory medicalCareNoFaction = MedicalCareCategory.HerbalOrWorse;
        public MedicalCareCategory medicalCareEntities = MedicalCareCategory.NoMeds;
        public MedicalCareCategory medicalCareGhouls = MedicalCareCategory.NoMeds;
        public MedicalCareCategory medicalCareWildlife = MedicalCareCategory.HerbalOrWorse;

        public string billStoreMode;
        public float billSearchRadius = Utils.UNLIMITED_BILL_RADIUS;
        public IntRange billSkillRange = UntouchedSkillRange;

        public static IntRange UntouchedSkillRange => new IntRange(0, 20);

        public BillStoreModeDef BillStoreMode
        {
            get
            {
                if (billStoreMode.NullOrEmpty())
                {
                    return null;
                }

                BillStoreModeDef mode = DefDatabase<BillStoreModeDef>.GetNamedSilentFail(billStoreMode);
                return mode == BillStoreModeDefOf.SpecificStockpile ? null : mode;
            }
        }

        public void ExposeData()
        {
            Scribe_Values.Look(value: ref allowRoyalFavorRewards, label: "allowRoyalFavorRewards", defaultValue: true);
            Scribe_Values.Look(value: ref allowGoodwillRewards, label: "allowGoodwillRewards", defaultValue: true);
            Scribe_Values.Look(value: ref autoExpandHomeArea, label: "autoExpandHomeArea", defaultValue: true);
            Scribe_Values.Look(value: ref autoRebuild, label: "autoRebuild", defaultValue: false);
            Scribe_Values.Look(value: ref showZones, label: "showZones", defaultValue: true);
            Scribe_Values.Look(value: ref workPriorities, label: "workPriorities", defaultValue: false);

            Scribe_Values.Look(value: ref showLearningHelper, label: "showLearningHelper", defaultValue: true);
            Scribe_Values.Look(value: ref lockNorthUp, label: "lockNorthUp", defaultValue: true);
            Scribe_Values.Look(value: ref usePlanetDayNightSystem, label: "usePlanetDayNightSystem", defaultValue: true);
            Scribe_Values.Look(value: ref showImportantExpandingIcons, label: "showImportantExpandingIcons", defaultValue: true);
            Scribe_Values.Look(value: ref showBasesExpandingIcons, label: "showBasesExpandingIcons", defaultValue: true);
            Scribe_Values.Look(value: ref showExpandingLandmarks, label: "showExpandingLandmarks", defaultValue: false);
            Scribe_Values.Look(value: ref showWorldFeatures, label: "showWorldFeatures", defaultValue: true);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                Scribe_Values.Look(value: ref threatResponseMode, label: "threadResponseMode", defaultValue: HostilityResponseMode.Flee);
                Scribe_Values.Look(value: ref threatResponseMode, label: "threatResponseMode", defaultValue: threatResponseMode);
            }
            else
            {
                Scribe_Values.Look(value: ref threatResponseMode, label: "threatResponseMode", defaultValue: HostilityResponseMode.Flee);
            }

            // Medical
            Scribe_Values.Look(value: ref medicalCareColonist, label: "MedGroupColonists", defaultValue: MedicalCareCategory.Best);
            Scribe_Values.Look(value: ref medicalCarePrisoner, label: "MedGroupPrisoners", defaultValue: MedicalCareCategory.HerbalOrWorse);
            Scribe_Values.Look(value: ref medicalCareSlave, label: "MedGroupSlaves", defaultValue: MedicalCareCategory.HerbalOrWorse);
            Scribe_Values.Look(value: ref medicalCareGhouls, label: "MedGroupGhouls", defaultValue: MedicalCareCategory.NoMeds);
            Scribe_Values.Look(value: ref medicalCareColonyAnimal, label: "MedGroupTamedAnimals", defaultValue: MedicalCareCategory.HerbalOrWorse);

            Scribe_Values.Look(value: ref medicalCareFriendlyFaction, label: "MedGroupFriendlyFaction", defaultValue: MedicalCareCategory.HerbalOrWorse);
            Scribe_Values.Look(value: ref medicalCareNeutralFaction, label: "MedGroupNeutralFaction", defaultValue: MedicalCareCategory.HerbalOrWorse);
            Scribe_Values.Look(value: ref medicalCareHostileFaction, label: "MedGroupHostileFaction", defaultValue: MedicalCareCategory.HerbalOrWorse);

            Scribe_Values.Look(value: ref medicalCareNoFaction, label: "MedGroupNoFaction", defaultValue: MedicalCareCategory.HerbalOrWorse);
            Scribe_Values.Look(value: ref medicalCareEntities, label: "medicalCareEntities", defaultValue: MedicalCareCategory.NoMeds);
            Scribe_Values.Look(value: ref medicalCareWildlife, label: "medicalCareWildlife", defaultValue: MedicalCareCategory.HerbalOrWorse);

            // Production
            Scribe_Values.Look(value: ref billStoreMode, label: "billStoreMode");
            if (Scribe.mode == LoadSaveMode.LoadingVars && billStoreMode == null)
            {
                bool legacyDropOnFloor = false;
                Scribe_Values.Look(value: ref legacyDropOnFloor, label: "dropOnFloor", defaultValue: false);
                if (legacyDropOnFloor)
                {
                    billStoreMode = "DropOnFloor";
                }
            }

            Scribe_Values.Look(value: ref billSkillRange, label: "billSkillRange", defaultValue: UntouchedSkillRange);
            Scribe_Values.Look(value: ref billSearchRadius, label: "billSearchRadius", defaultValue: Utils.UNLIMITED_BILL_RADIUS);
            Scribe_Values.Look(value: ref outfitsHitpoints, label: "outfitsHitpoints", defaultValue: FloatRange.ZeroToOne);
        }

        public void DoGeneralTab(Rect rect)
        {
            float columnWidth = rect.width / 2 - 40f;
            float tabSpace = 34f;

            Listing_Standard list = new Listing_Standard
            {
                ColumnWidth = columnWidth,
                maxOneColumn = true
            };

            float windowHeight = Mathf.Max(generalTabHeight, rect.height);

            Rect listRect = new Rect(x: 0, y: 0, width: rect.width - 20f, height: windowHeight);
            Widgets.BeginScrollView(outRect: rect, scrollPosition: ref scrollPositionVector, viewRect: listRect, showScrollbars: true);

            list.Begin(listRect);

            list.DescriptiveSection(label: "DefaultGameplaySettings", description: "DefaultGameplaySettingsDesc");
            list.DescriptiveCheckbox(label: "AutoExpandHomeArea", description: "AutoExpandHomeAreaDesc", value: ref autoExpandHomeArea, tabSpace: tabSpace);
            list.DescriptiveCheckbox(label: "AutoRebuild", description: "AutoRebuildDesc", value: ref autoRebuild, tabSpace: tabSpace);
            list.DescriptiveCheckbox(label: "ShowZone", description: "ShowZoneDesc", value: ref showZones, tabSpace: tabSpace);
            list.DescriptiveCheckbox(label: "NGP_ShowLearningHelper", description: "NGP_ShowLearningHelperDesc", value: ref showLearningHelper, tabSpace: tabSpace);
            list.DescriptiveCheckbox(label: "ManualWorkPriorities", description: "ManualWorkPrioritiesDesc", value: ref workPriorities, gap: 0f);

            list.GapLine();

            list.DescriptiveSection(label: "NGP_QuestRewards", description: "NGP_QuestRewardsDesc");
            list.DescriptiveCheckbox(label: "RoyalFavorReward", description: "RoyalFavorRewardDesc", value: ref allowRoyalFavorRewards, tabSpace: tabSpace);
            list.DescriptiveCheckbox(label: "GoodwillReward", description: "GoodwillRewardDesc", value: ref allowGoodwillRewards, tabSpace: tabSpace);

            Rect perFactionRect = list.GetRect(height: 30f);
            perFactionRect.width = Mathf.Min(perFactionRect.width, 240f);
            int overrides = PersistentStore.Profile.factionRewards.Count;
            string perFactionLabel = overrides > 0
                ? "NGP_PerFactionRewardsCount".Translate(overrides).ToString()
                : "NGP_PerFactionRewards".Translate().ToString();
            if (Widgets.ButtonText(perFactionRect, perFactionLabel))
            {
                Find.WindowStack.Add(new Dialog_FactionRewards());
            }

            list.Gap();
            list.GapLine();

            list.DescriptiveSection(label: "NGP_WorldView", description: "NGP_WorldViewDesc");
            list.DescriptiveCheckbox(label: "NGP_LockNorthUp", description: "NGP_LockNorthUpDesc", value: ref lockNorthUp, tabSpace: tabSpace);
            list.DescriptiveCheckbox(label: "NGP_PlanetDayNight", description: "NGP_PlanetDayNightDesc", value: ref usePlanetDayNightSystem, tabSpace: tabSpace);
            list.DescriptiveCheckbox(label: "NGP_ImportantIcons", description: "NGP_ImportantIconsDesc", value: ref showImportantExpandingIcons, tabSpace: tabSpace);
            list.DescriptiveCheckbox(label: "NGP_BaseIcons", description: "NGP_BaseIconsDesc", value: ref showBasesExpandingIcons, tabSpace: tabSpace);

            if (ModsConfig.OdysseyActive)
            {
                list.DescriptiveCheckbox(label: "NGP_LandmarkIcons", description: "NGP_LandmarkIconsDesc", value: ref showExpandingLandmarks, tabSpace: tabSpace);
            }

            list.DescriptiveCheckbox(label: "NGP_WorldFeatures", description: "NGP_WorldFeaturesDesc", value: ref showWorldFeatures, tabSpace: tabSpace);

            list.NewColumn();
            list.Indent();

            list.DescriptiveSection(label: "DefaultProductionSettings", description: "DefaultProductionSettingsDesc");
            list.DescriptiveDropdown(label: "NGP_BillStoreMode", description: "NGP_BillStoreModeDesc", current: BillStoreModeLabel(BillStoreMode), options: BillStoreModeOptions, tabSpace: tabSpace);
            list.DescriptiveBillSearchRadiusSlider(label: "SearchRadius", description: "SearchRadiusDesc", value: ref billSearchRadius);
            list.DescriptiveIntRange(label: "NGP_BillSkillRange", description: "NGP_BillSkillRangeDesc", value: ref billSkillRange, min: 0, max: 20, tabSpace: tabSpace);
            list.DescriptiveFloatRangeSliders(label: "Outfits", description: "OutfitsDesc", value: ref outfitsHitpoints, tabSpace: tabSpace);

            list.GapLine();

            list.DescriptiveSection(label: "DefaultMedicineSettings", description: "DefaultMedicineSettingsDesc", tabSpace: tabSpace, gap: 0f);

            list.MedicalCareSelector(label: "MedGroupColonists", value: ref medicalCareColonist);
            list.MedicalCareSelector(label: "MedGroupPrisoners", value: ref medicalCarePrisoner);

            if (ModsConfig.IdeologyActive)
            {
                list.MedicalCareSelector(label: "MedGroupSlaves", value: ref medicalCareSlave);
            }

            if (ModsConfig.AnomalyActive)
            {
                list.MedicalCareSelector(label: "MedGroupGhouls", value: ref medicalCareGhouls);
            }

            list.MedicalCareSelector(label: "MedGroupTamedAnimals", value: ref medicalCareColonyAnimal);

            list.Gap();

            list.MedicalCareSelector(label: "MedGroupFriendlyFaction", value: ref medicalCareFriendlyFaction);
            list.MedicalCareSelector(label: "MedGroupNeutralFaction", value: ref medicalCareNeutralFaction);
            list.MedicalCareSelector(label: "MedGroupHostileFaction", value: ref medicalCareHostileFaction);

            list.Gap();

            list.MedicalCareSelector(label: "MedGroupNoFaction", value: ref medicalCareNoFaction);
            list.MedicalCareSelector(label: "MedGroupWildlife", value: ref medicalCareWildlife);

            if (ModsConfig.AnomalyActive)
            {
                list.MedicalCareSelector(label: "MedGroupEntities", value: ref medicalCareEntities);
            }

            generalTabHeight = list.MaxColumnHeightSeen + TAB_BOTTOM_PADDING;

            list.End();

            Widgets.EndScrollView();
        }

        private static string BillStoreModeLabel(BillStoreModeDef mode)
        {
            return mode == null ? "NGP_Untouched".Translate().ToString() : mode.LabelCap.ToString();
        }

        private List<FloatMenuOption> BillStoreModeOptions()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption(BillStoreModeLabel(null), () => billStoreMode = null)
            };

            foreach (BillStoreModeDef mode in DefDatabase<BillStoreModeDef>.AllDefs.OrderBy(m => m.listOrder))
            {
                if (mode == BillStoreModeDefOf.SpecificStockpile)
                {
                    continue;
                }

                BillStoreModeDef local = mode;
                options.Add(new FloatMenuOption(BillStoreModeLabel(local), () => billStoreMode = local.defName));
            }

            return options;
        }
    }
}
