using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Boundir.NewGamePlus
{
    public static class BiotechSectionUI
    {
        private const float RowHeight = 32f;
        private const float ButtonWidth = 190f;
        private const float FoodColumns = 3f;

        public static float Draw(float width, float y)
        {
            if (!ModsConfig.BiotechActive)
            {
                return y;
            }

            BiotechDefaults stored = PersistentStore.Profile.biotech;

            Widgets.DrawLineHorizontal(0f, y, width);
            y += 10f;

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, y, width, 32f), "NGP_BiotechSection".Translate());
            Text.Font = GameFont.Small;
            y += 32f;
            y = PawnsTabUI.DrawDescription(width, y, "NGP_BiotechSectionDesc") + 8f;

            float columnWidth = (width - 24f) / 2f;
            float rightX = columnWidth + 24f;
            float leftY = y;
            float rightY = y;

            if (Row(0f, ref leftY, columnWidth, "NGP_StartingXenotype", "NGP_StartingXenotypeTip", XenotypeLabel(stored)))
            {
                Find.WindowStack.Add(new FloatMenu(XenotypeOptions(stored)));
            }

            if (Row(0f, ref leftY, columnWidth, "NGP_PregnancyApproach", "NGP_PregnancyApproachTip", stored.pregnancyApproach.GetLabel().CapitalizeFirst()))
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>();
                foreach (PregnancyApproach approach in Enum.GetValues(typeof(PregnancyApproach)))
                {
                    PregnancyApproach local = approach;
                    options.Add(new FloatMenuOption(local.GetLabel().CapitalizeFirst(), () => stored.pregnancyApproach = local));
                }

                Find.WindowStack.Add(new FloatMenu(options));
            }

            MechRow(ref leftY, columnWidth, "NGP_MechFirstGroup", stored.mechFirst, mode => stored.mechFirst = mode);
            MechRow(ref leftY, columnWidth, "NGP_MechSecondGroup", stored.mechSecond, mode => stored.mechSecond = mode);
            MechRow(ref leftY, columnWidth, "NGP_MechFurtherGroups", stored.mechFurther, mode => stored.mechFurther = mode);

            FeedRow(rightX, ref rightY, columnWidth, "NGP_FeedBirthParent", stored.feedBirthParent, mode => stored.feedBirthParent = mode);
            FeedRow(rightX, ref rightY, columnWidth, "NGP_FeedParentLactating", stored.feedParentLactating, mode => stored.feedParentLactating = mode);
            FeedRow(rightX, ref rightY, columnWidth, "NGP_FeedParent", stored.feedParent, mode => stored.feedParent = mode);
            FeedRow(rightX, ref rightY, columnWidth, "NGP_FeedOtherLactating", stored.feedOtherLactating, mode => stored.feedOtherLactating = mode);
            FeedRow(rightX, ref rightY, columnWidth, "NGP_FeedOther", stored.feedOther, mode => stored.feedOther = mode);

            y = Mathf.Max(leftY, rightY) + 8f;
            return DrawBabyFoods(stored, width, y);
        }

        private static bool Row(float x, ref float y, float width, string labelKey, string tipKey, string value)
        {
            Rect labelRect = new Rect(x, y, width - ButtonWidth - 8f, RowHeight - 4f);
            Rect buttonRect = new Rect(x + width - ButtonWidth, y, ButtonWidth, RowHeight - 4f);
            y += RowHeight;

            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(labelRect, labelKey.Translate());
            Text.Anchor = TextAnchor.UpperLeft;
            if (tipKey != null)
            {
                TooltipHandler.TipRegionByKey(labelRect, tipKey);
            }

            return Widgets.ButtonText(buttonRect, value.Truncate(ButtonWidth - 12f));
        }

        private static void MechRow(ref float y, float width, string labelKey, MechWorkModeDef current, Action<MechWorkModeDef> set)
        {
            string value = current != null ? current.LabelCap.ToString() : "NGP_Untouched".Translate().ToString();
            if (!Row(0f, ref y, width, labelKey, "NGP_MechWorkModeTip", value))
            {
                return;
            }

            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption("NGP_Untouched".Translate(), () => set(null))
            };

            foreach (MechWorkModeDef mode in DefDatabase<MechWorkModeDef>.AllDefs.OrderBy(m => m.uiOrder))
            {
                MechWorkModeDef local = mode;
                options.Add(new FloatMenuOption(local.LabelCap, () => set(local)));
            }

            Find.WindowStack.Add(new FloatMenu(options));
        }

        private static void FeedRow(float x, ref float y, float width, string labelKey, AutofeedMode current, Action<AutofeedMode> set)
        {
            if (!Row(x, ref y, width, labelKey, "NGP_BabyFeedingTip", current.Translate().CapitalizeFirst()))
            {
                return;
            }

            List<FloatMenuOption> options = new List<FloatMenuOption>();
            foreach (AutofeedMode mode in Enum.GetValues(typeof(AutofeedMode)))
            {
                AutofeedMode local = mode;
                options.Add(new FloatMenuOption(local.Translate().CapitalizeFirst(), () => set(local)));
            }

            Find.WindowStack.Add(new FloatMenu(options));
        }

        private static string XenotypeLabel(BiotechDefaults stored)
        {
            if (!stored.startingCustomXenotype.NullOrEmpty())
            {
                return stored.startingCustomXenotype;
            }

            return stored.startingXenotype != null ? stored.startingXenotype.LabelCap.ToString() : "NGP_Untouched".Translate().ToString();
        }

        private static List<FloatMenuOption> XenotypeOptions(BiotechDefaults stored)
        {
            void Set(XenotypeDef xenotype, string custom)
            {
                stored.startingXenotype = xenotype;
                stored.startingCustomXenotype = custom;
            }

            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption("NGP_Untouched".Translate(), () => Set(null, null))
            };

            foreach (XenotypeDef xenotype in DefDatabase<XenotypeDef>.AllDefs.OrderBy(x => x.displayPriority).ThenBy(x => x.label))
            {
                XenotypeDef local = xenotype;
                options.Add(new FloatMenuOption(local.LabelCap, () => Set(local, null), local.Icon, XenotypeDef.IconColor));
            }

            foreach (CustomXenotype custom in CharacterCardUtility.CustomXenotypesForReading)
            {
                CustomXenotype local = custom;
                options.Add(new FloatMenuOption(local.name + " (" + "NGP_CustomXenotype".Translate() + ")", () => Set(null, local.name)));
            }

            return options;
        }

        private static float DrawBabyFoods(BiotechDefaults stored, float width, float y)
        {
            List<ThingDef> foods = ITab_Pawn_Feeding.BabyConsumableFoods;
            if (foods.NullOrEmpty())
            {
                return y;
            }

            Rect labelRect = new Rect(0f, y, width, 26f);
            Widgets.Label(labelRect, "NGP_BabyFoods".Translate());
            TooltipHandler.TipRegionByKey(labelRect, "NGP_BabyFoodsTip");
            y += 28f;

            float cellWidth = width / FoodColumns;
            for (int i = 0; i < foods.Count; i++)
            {
                ThingDef food = foods[i];
                Rect cell = new Rect(i % (int)FoodColumns * cellWidth, y + i / (int)FoodColumns * 28f, cellWidth - 16f, 26f);
                bool allowed = !stored.disallowedBabyFoods.Contains(food);
                bool wasAllowed = allowed;
                Widgets.CheckboxLabeled(cell, food.LabelCap, ref allowed);
                if (allowed != wasAllowed)
                {
                    if (allowed)
                    {
                        stored.disallowedBabyFoods.Remove(food);
                    }
                    else
                    {
                        stored.disallowedBabyFoods.Add(food);
                    }
                }
            }

            return y + Mathf.CeilToInt(foods.Count / FoodColumns) * 28f;
        }
    }
}
