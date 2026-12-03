using RimWorld;
using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Boundir.NewGamePlus
{
    static class Utils
    {
        public const float DEFAULT_GAP = 15f;
        public const float DEFAULT_TAB_SPACE = 34f;

        public const float UNLIMITED_BILL_RADIUS = 999f;


        public static bool DisableableButton(Rect rect, string label, bool enabled)
        {
            if (!enabled)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.4f);
                Widgets.ButtonText(rect, label, drawBackground: true, doMouseoverSound: false, active: false);
                GUI.color = Color.white;
                return false;
            }

            return Widgets.ButtonText(rect, label);
        }

        public static void DescriptiveCheckbox(this Listing_Standard list, string label, string description, ref bool value, float tabSpace = DEFAULT_TAB_SPACE, float gap = DEFAULT_GAP)
        {
            Text.Font = GameFont.Small;
            GUI.color = Color.white;
            list.CheckboxLabeled(label: label.Translate(), checkOn: ref value);

            Text.Font = GameFont.Tiny;
            list.ColumnWidth -= tabSpace;
            GUI.color = Color.gray;
            list.Label(label: description.Translate());
            Text.Font = GameFont.Small;
            list.ColumnWidth += tabSpace;
            GUI.color = Color.white;

            list.Gap(gapHeight: gap);
        }

        public static void OpenFilterToggle(Rect rect, ref bool open)
        {
            TooltipHandler.TipRegionByKey(rect, "NGP_OpenFilterTip");
            Widgets.CheckboxLabeled(rect, "NGP_OpenFilter".Translate(), ref open);
        }

        private static void Description(Listing_Standard list, string description, float tabSpace)
        {
            Text.Font = GameFont.Tiny;
            list.ColumnWidth -= tabSpace;
            GUI.color = Color.gray;
            list.Label(label: description.Translate());
            Text.Font = GameFont.Small;
            list.ColumnWidth += tabSpace;
            GUI.color = Color.white;
        }

        public static void DescriptiveDropdown(this Listing_Standard list, string label, string description, string current, Func<List<FloatMenuOption>> options, float tabSpace = DEFAULT_TAB_SPACE)
        {
            Text.Font = GameFont.Small;
            GUI.color = Color.white;

            Rect row = list.GetRect(height: 28f);
            float buttonWidth = Mathf.Min(220f, row.width / 2f);

            TextAnchor anchor = Text.Anchor;
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(rect: new Rect(row.x, row.y, row.width - buttonWidth - 8f, row.height), label: label.Translate());
            Text.Anchor = anchor;

            if (Widgets.ButtonText(new Rect(row.xMax - buttonWidth, row.y, buttonWidth, row.height), current))
            {
                Find.WindowStack.Add(new FloatMenu(options()));
            }

            Description(list, description, tabSpace);

            list.Gap(gapHeight: DEFAULT_GAP);
        }

        public static void DescriptiveIntRange(this Listing_Standard list, string label, string description, ref IntRange value, int min, int max, float tabSpace = DEFAULT_TAB_SPACE)
        {
            Text.Font = GameFont.Small;
            GUI.color = Color.white;
            list.Label(label: label.Translate());

            Description(list, description, tabSpace);

            list.IntRange(range: ref value, min: min, max: max);

            list.Gap(gapHeight: DEFAULT_GAP);
        }

        public static void DescriptiveFloatRangeSliders(this Listing_Standard list, string label, string description, ref FloatRange value, float tabSpace = DEFAULT_TAB_SPACE)
        {
            TextAnchor anchor = Text.Anchor;

            Rect rect = list.GetRect(height: Text.LineHeight + list.verticalSpacing);

            Text.Font = GameFont.Small;
            GUI.color = Color.white;
            
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(rect: rect, label: label.Translate());

            Text.Anchor = TextAnchor.MiddleRight;
            string labelKey = value.min.ToStringByStyle(ToStringStyle.PercentZero) + " - " + value.max.ToStringByStyle(ToStringStyle.PercentZero);
            Widgets.Label(rect: rect, label: labelKey);

            Text.Anchor = anchor;

            Text.Font = GameFont.Tiny;
            list.ColumnWidth -= tabSpace;
            GUI.color = Color.gray;
            list.Label(label: description.Translate());
            Text.Font = GameFont.Small;
            list.ColumnWidth += tabSpace;
            GUI.color = Color.white;

            Text.Anchor = TextAnchor.MiddleRight;
            int id = list.CurHeight.GetHashCode();
            Widgets.FloatRange(rect: list.GetRect(height: Text.LineHeight), id: id, range: ref value, min: 0f, max: 1f, labelKey: "", valueStyle: ToStringStyle.PercentZero);

            Text.Anchor = anchor;

            list.Gap(gapHeight: DEFAULT_GAP);
        }

        public static void DescriptiveSection(this Listing_Standard list, string label, string description, float tabSpace = DEFAULT_TAB_SPACE, float gap = DEFAULT_GAP)
        {
            Text.Font = GameFont.Medium;
            list.Label(label.Translate());

            Text.Font = GameFont.Tiny;
            list.ColumnWidth -= tabSpace;
            GUI.color = Color.gray;
            list.Label(label: description.Translate());
            Text.Font = GameFont.Small;
            list.ColumnWidth += tabSpace;
            GUI.color = Color.white;

            list.Gap(gapHeight: gap);
        }

        public static void MedicalCareSelector(this Listing_Standard list, string label, ref MedicalCareCategory value)
        {
            Rect rectBase = list.GetRect(height: Text.LineHeight + list.verticalSpacing);
            Rect rect2 = new Rect(rectBase.x, list.CurHeight, rectBase.width, 28f);
            Rect rect3 = new Rect(rectBase.x, list.CurHeight, 230f, 28f);
            Rect rect4 = new Rect(rectBase.x + 230f, list.CurHeight, 140f, 28f);

            if (Mouse.IsOver(rect2))
            {
                Widgets.DrawLightHighlight(rect2);
            }

            TooltipHandler.TipRegionByKey(rect2, label + "Desc");
            Widgets.LabelFit(rect3, label.Translate());

            MedicalCareUtility.MedicalCareSetter(rect: rect4, medCare: ref value);

            list.Gap(gapHeight: DEFAULT_GAP);
        }

        public static void DescriptiveBillSearchRadiusSlider(this Listing_Standard list, string label, string description, ref float value, float min = 3f, float max = 100f, float tabSpace = DEFAULT_TAB_SPACE)
        {
            TextAnchor anchor = Text.Anchor;

            Rect rect = list.GetRect(height: Text.LineHeight + list.verticalSpacing);

            Text.Font = GameFont.Small;
            GUI.color = Color.white;

            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(rect: rect, label: label.Translate());

            Text.Anchor = TextAnchor.MiddleRight;
            string text = ((value == UNLIMITED_BILL_RADIUS) ? "Unlimited".TranslateSimple() : value.ToString("F0"));
            Widgets.Label(rect, "IngredientSearchRadius".Translate() + ": " + text);

            Text.Anchor = anchor;

            Text.Font = GameFont.Tiny;
            list.ColumnWidth -= tabSpace;
            GUI.color = Color.gray;
            list.Label(label: description.Translate());
            Text.Font = GameFont.Small;
            list.ColumnWidth += tabSpace;
            GUI.color = Color.white;

            value = list.Slider(val: (value > 100f) ? 100f : value, min: min, max: max);

            if (value >= 100f)
            {
                value = UNLIMITED_BILL_RADIUS;
            }

            list.Gap(gapHeight: DEFAULT_GAP);
        }
    }
}
