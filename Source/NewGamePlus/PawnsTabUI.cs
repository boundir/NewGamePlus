using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Boundir.NewGamePlus
{
    public static class PawnsTabUI
    {
        private const float RowHeight = 34f;
        private const float GroupColumnWidth = 150f;
        private const int ExtraColumns = 2;
        private const float SettingColumnWidth = 150f;

        private static Vector2 scrollPosition;
        private static float contentHeight;

        public static void Draw(Rect rect)
        {
            Rect viewRect = new Rect(0f, 0f, rect.width - 16f, Mathf.Max(contentHeight, rect.height));
            Widgets.BeginScrollView(rect, ref scrollPosition, viewRect);

            float y = DrawDescription(viewRect.width, 0f, "NGP_PawnsTabDesc");
            y = DrawTable(viewRect.width, y + 8f);
            y = DrawSettingsTable(viewRect.width, y + 16f);
            y = BiotechSectionUI.Draw(viewRect.width, y + 12f);

            contentHeight = y + 12f;
            Widgets.EndScrollView();
        }

        public static float DrawDescription(float width, float y, string key)
        {
            Text.Font = GameFont.Tiny;
            GUI.color = Color.gray;
            string text = key.Translate();
            float height = Text.CalcHeight(text, width);
            Widgets.Label(new Rect(0f, y, width, height), text);
            Text.Font = GameFont.Small;
            GUI.color = Color.white;
            return y + height;
        }

        private static float DrawTable(float width, float y)
        {
            Profile data = PersistentStore.Profile;
            IPolicyKind[] kinds = PawnAssignments.PolicyKinds;
            float columnWidth = (width - GroupColumnWidth) / (kinds.Length + ExtraColumns);
            float areaX = GroupColumnWidth + kinds.Length * columnWidth;
            float medicineX = areaX + columnWidth;

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = Color.gray;
            for (int i = 0; i < kinds.Length; i++)
            {
                Widgets.Label(new Rect(GroupColumnWidth + i * columnWidth, y, columnWidth, 20f), kinds[i].HeaderKey.Translate());
            }

            Widgets.Label(new Rect(areaX, y, columnWidth, 20f), "NGP_ColumnArea".Translate());
            Widgets.Label(new Rect(medicineX, y, columnWidth, 20f), "NGP_ColumnMedicine".Translate());
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
            y += 22f;

            Rect everyoneRow = new Rect(0f, y, width, RowHeight);
            Widgets.DrawLightHighlight(everyoneRow);
            DrawRowLabel(everyoneRow, "NGP_Everyone".Translate(), "NGP_EveryoneTip".Translate());

            for (int i = 0; i < kinds.Length; i++)
            {
                Rect cell = new Rect(GroupColumnWidth + i * columnWidth, y, columnWidth, RowHeight);
                string starting = kinds[i].StartingLabel ?? "NGP_Untouched".Translate().ToString();
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = Color.gray;
                Widgets.Label(cell, starting.Truncate(cell.width - 8f));
                GUI.color = Color.white;
                Text.Anchor = TextAnchor.UpperLeft;
                TooltipHandler.TipRegion(cell, "NGP_StartingPolicyTip".Translate(starting));
            }

            if (Cell(new Rect(areaX, y, columnWidth, RowHeight), AreaLabel(data, null, out _), inherited: false))
            {
                Find.WindowStack.Add(new FloatMenu(AreaOptions(data, null)));
            }

            if (Cell(new Rect(medicineX, y, columnWidth, RowHeight), MedicineLabel(data, null, out _), inherited: false))
            {
                Find.WindowStack.Add(new FloatMenu(MedicineOptions(data, null)));
            }

            y += RowHeight;

            int index = 0;
            foreach (PawnGroup group in PawnGroups.OverridableInThisGame())
            {
                Rect row = new Rect(0f, y, width, RowHeight);
                if (index++ % 2 == 1)
                {
                    Widgets.DrawLightHighlight(row);
                }

                DrawRowLabel(row, PawnGroups.LabelKey(group).Translate(), (PawnGroups.LabelKey(group) + "Tip").Translate());

                PawnGroupRule rule = data.RuleFor(group);
                for (int i = 0; i < kinds.Length; i++)
                {
                    if (!kinds[i].AppliesTo(group))
                    {
                        continue;
                    }

                    string own = kinds[i].OverrideLabel(rule);
                    string shown = own ?? kinds[i].StartingLabel ?? "NGP_Untouched".Translate().ToString();
                    if (Cell(new Rect(GroupColumnWidth + i * columnWidth, y, columnWidth, RowHeight), shown, inherited: own == null))
                    {
                        Find.WindowStack.Add(new FloatMenu(kinds[i].Options(group)));
                    }
                }

                if (PawnAssignments.AreaAppliesTo(group))
                {
                    string label = AreaLabel(data, group, out bool inherited);
                    if (Cell(new Rect(areaX, y, columnWidth, RowHeight), label, inherited))
                    {
                        Find.WindowStack.Add(new FloatMenu(AreaOptions(data, group)));
                    }
                }

                if (PawnAssignments.MedicineAppliesTo(group))
                {
                    string label = MedicineLabel(data, group, out bool inherited);
                    if (Cell(new Rect(medicineX, y, columnWidth, RowHeight), label, inherited))
                    {
                        Find.WindowStack.Add(new FloatMenu(MedicineOptions(data, group)));
                    }
                }

                y += RowHeight;
            }

            return y;
        }

        // Second table: schedule, threat response and self-tend, for the pawn groups that have them.
        private static float DrawSettingsTable(float width, float y)
        {
            Profile data = PersistentStore.Profile;
            float scheduleX = GroupColumnWidth;
            float threatX = width - 2f * SettingColumnWidth;
            float tendX = width - SettingColumnWidth;
            float scheduleWidth = threatX - scheduleX;

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = Color.gray;
            Widgets.Label(new Rect(scheduleX, y, scheduleWidth, 20f), "NGP_ColumnSchedule".Translate());
            Widgets.Label(new Rect(threatX, y, SettingColumnWidth, 20f), "NGP_ColumnThreat".Translate());
            Widgets.Label(new Rect(tendX, y, SettingColumnWidth, 20f), "NGP_ColumnSelfTend".Translate());
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
            y += 22f;

            Rect everyoneRow = new Rect(0f, y, width, RowHeight);
            Widgets.DrawLightHighlight(everyoneRow);
            DrawRowLabel(everyoneRow, "NGP_Everyone".Translate(), "NGP_EveryoneSettingsTip".Translate());

            ScheduleCell(new Rect(scheduleX, y, scheduleWidth, RowHeight), "NGP_Everyone".Translate(), data.everyone.schedule, Schedules.Untouched,
                "NGP_Untouched", schedule => data.everyone.schedule = schedule);

            if (Cell(new Rect(threatX, y, SettingColumnWidth, RowHeight), data.general.threatResponseMode.GetLabel().CapitalizeFirst(), inherited: false))
            {
                Find.WindowStack.Add(new FloatMenu(ThreatOptions(data, null)));
            }

            if (Cell(new Rect(tendX, y, SettingColumnWidth, RowHeight), OnOff(data.everyone.selfTend == PawnGroupRule.SelfTendOn), inherited: false))
            {
                Find.WindowStack.Add(new FloatMenu(SelfTendOptions(data, null)));
            }

            y += RowHeight;

            if (Schedules.NightOwl != null)
            {
                Rect row = new Rect(0f, y, width, RowHeight);
                DrawRowLabel(row, "NGP_NightOwls".Translate(), "NGP_NightOwlsTip".Translate());
                ScheduleCell(new Rect(scheduleX, y, scheduleWidth, RowHeight), "NGP_NightOwls".Translate(), data.nightOwlSchedule,
                    data.everyone.schedule ?? Schedules.Untouched, "NGP_SameAsPawnGroup", schedule => data.nightOwlSchedule = schedule);
                y += RowHeight;
            }

            int index = 0;
            foreach (PawnGroup group in PawnGroups.OverridableInThisGame())
            {
                if (!PawnSettings.AppliesTo(group))
                {
                    continue;
                }

                Rect row = new Rect(0f, y, width, RowHeight);
                if (index++ % 2 == 0)
                {
                    Widgets.DrawLightHighlight(row);
                }

                string groupLabel = PawnGroups.LabelKey(group).Translate();
                DrawRowLabel(row, groupLabel, (PawnGroups.LabelKey(group) + "Tip").Translate());

                PawnGroup local = group;
                PawnGroupRule rule = data.RuleFor(group);

                ScheduleCell(new Rect(scheduleX, y, scheduleWidth, RowHeight), groupLabel, rule?.schedule, data.everyone.schedule ?? Schedules.Untouched,
                    "NGP_SameAsEveryone", schedule => data.RuleFor(local, create: true).schedule = schedule);

                bool ownThreat = rule != null && rule.threatSet;
                HostilityResponseMode threat = ownThreat ? rule.threat : data.general.threatResponseMode;
                if (Cell(new Rect(threatX, y, SettingColumnWidth, RowHeight), threat.GetLabel().CapitalizeFirst(), inherited: !ownThreat))
                {
                    Find.WindowStack.Add(new FloatMenu(ThreatOptions(data, group)));
                }

                bool ownTend = rule != null && rule.selfTend != 0;
                bool tend = (ownTend ? rule.selfTend : data.everyone.selfTend) == PawnGroupRule.SelfTendOn;
                if (Cell(new Rect(tendX, y, SettingColumnWidth, RowHeight), OnOff(tend), inherited: !ownTend))
                {
                    Find.WindowStack.Add(new FloatMenu(SelfTendOptions(data, group)));
                }

                y += RowHeight;
            }

            return y;
        }

        private static string OnOff(bool on)
        {
            return (on ? "NGP_On" : "NGP_Off").Translate();
        }

        private static void ScheduleCell(Rect cell, string rowLabel, List<TimeAssignmentDef> own, List<TimeAssignmentDef> fallback, string clearKey,
            Action<List<TimeAssignmentDef>> store)
        {
            Rect strip = cell.ContractedBy(4f);
            List<TimeAssignmentDef> shown = own ?? fallback;
            float cellWidth = strip.width / Schedules.Hours;

            GUI.color = own != null ? Color.white : new Color(1f, 1f, 1f, 0.4f);
            for (int hour = 0; hour < Schedules.Hours; hour++)
            {
                GUI.DrawTexture(new Rect(strip.x + hour * cellWidth + 1f, strip.y, cellWidth - 2f, strip.height), shown[hour].ColorTexture);
            }

            GUI.color = Color.white;

            if (Mouse.IsOver(strip))
            {
                Widgets.DrawHighlight(strip);
            }

            TooltipHandler.TipRegion(strip, (own != null ? "NGP_ScheduleCellTip" : "NGP_ScheduleCellInheritedTip").Translate(clearKey.Translate()));
            if (Widgets.ButtonInvisible(strip))
            {
                Find.WindowStack.Add(new Dialog_EditSchedule("NGP_EditScheduleTitle".Translate(rowLabel), own, fallback, clearKey, store));
            }
        }

        private static List<FloatMenuOption> ThreatOptions(Profile data, PawnGroup? group)
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            if (group != null)
            {
                options.Add(new FloatMenuOption("NGP_SameAsEveryone".Translate(), delegate
                {
                    PawnGroupRule rule = data.RuleFor(group.Value);
                    if (rule != null)
                    {
                        rule.threatSet = false;
                    }
                }));
            }

            foreach (HostilityResponseMode mode in Enum.GetValues(typeof(HostilityResponseMode)))
            {
                HostilityResponseMode local = mode;
                options.Add(new FloatMenuOption(local.GetLabel().CapitalizeFirst(), delegate
                {
                    if (group == null)
                    {
                        data.general.threatResponseMode = local;
                        return;
                    }

                    PawnGroupRule rule = data.RuleFor(group.Value, create: true);
                    rule.threatSet = true;
                    rule.threat = local;
                }));
            }

            return options;
        }

        private static List<FloatMenuOption> SelfTendOptions(Profile data, PawnGroup? group)
        {
            void Set(int value)
            {
                PawnGroupRule rule = group == null ? data.everyone : data.RuleFor(group.Value, create: value != 0);
                if (rule != null)
                {
                    rule.selfTend = value;
                }
            }

            List<FloatMenuOption> options = new List<FloatMenuOption>();
            if (group != null)
            {
                options.Add(new FloatMenuOption("NGP_SameAsEveryone".Translate(), () => Set(0)));
            }

            options.Add(new FloatMenuOption(OnOff(true), () => Set(PawnGroupRule.SelfTendOn)));
            options.Add(new FloatMenuOption(OnOff(false), () => Set(group == null ? 0 : PawnGroupRule.SelfTendOff)));
            return options;
        }

        private static void DrawRowLabel(Rect row, string label, string tip)
        {
            Rect labelRect = new Rect(row.x + 6f, row.y, GroupColumnWidth - 6f, row.height);
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(labelRect, label);
            Text.Anchor = TextAnchor.UpperLeft;
            TooltipHandler.TipRegion(labelRect, tip);
        }

        private static bool Cell(Rect cell, string label, bool inherited)
        {
            Rect button = cell.ContractedBy(2f);
            GUI.color = inherited ? new Color(1f, 1f, 1f, 0.55f) : Color.white;
            bool clicked = Widgets.ButtonText(button, label.Truncate(button.width - 12f));
            GUI.color = Color.white;
            TooltipHandler.TipRegion(button, inherited ? "NGP_SameAsEveryoneTip".Translate(label).ToString() : label);
            return clicked;
        }

        private static string AreaLabel(Profile data, PawnGroup? group, out bool inherited)
        {
            inherited = false;
            string unrestricted = "NGP_Unrestricted".Translate();

            if (group != null)
            {
                PawnGroupRule rule = data.RuleFor(group.Value);
                if (rule != null && rule.areaId == PawnAssignments.Unrestricted)
                {
                    return unrestricted;
                }

                AreaEntry own = rule != null ? data.AreaById(rule.areaId) : null;
                if (own != null)
                {
                    return own.label;
                }

                inherited = true;
            }

            return data.AreaById(data.everyone.areaId)?.label ?? unrestricted;
        }

        private static List<FloatMenuOption> AreaOptions(Profile data, PawnGroup? group)
        {
            void Set(int areaId)
            {
                PawnGroupRule rule = group == null ? data.everyone : data.RuleFor(group.Value, create: true);
                rule.areaId = areaId;
            }

            List<FloatMenuOption> options = new List<FloatMenuOption>();
            if (group != null)
            {
                options.Add(new FloatMenuOption("NGP_SameAsEveryone".Translate(), () => Set(PawnAssignments.FollowEveryone)));
            }

            options.Add(new FloatMenuOption("NGP_Unrestricted".Translate(), () => Set(group == null ? PawnAssignments.FollowEveryone : PawnAssignments.Unrestricted)));

            if (data.areas.Count == 0)
            {
                options.Add(new FloatMenuOption("NGP_NoStoredAreas".Translate(), null));
            }

            foreach (AreaEntry area in data.areas)
            {
                AreaEntry local = area;
                options.Add(new FloatMenuOption(local.label, () => Set(local.id)));
            }

            return options;
        }

        private static string MedicineLabel(Profile data, PawnGroup? group, out bool inherited)
        {
            inherited = false;
            PawnGroupRule rule = group != null ? data.RuleFor(group.Value) : data.everyone;
            if (group != null && (rule == null || !rule.medicineSet))
            {
                inherited = true;
                rule = data.everyone;
            }

            return rule.medicineSet && rule.medicine != null
                ? "NGP_MedicineCarried".Translate(rule.medicineCount, rule.medicine.LabelCap).ToString()
                : "NGP_Untouched".Translate().ToString();
        }

        private static List<FloatMenuOption> MedicineOptions(Profile data, PawnGroup? group)
        {
            PawnGroupRule Rule()
            {
                return group == null ? data.everyone : data.RuleFor(group.Value, create: true);
            }

            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption((group == null ? "NGP_Untouched" : "NGP_SameAsEveryone").Translate(), () => Rule().medicineSet = false)
            };

            InventoryStockGroupDef stock = InventoryStockGroupDefOf.Medicine;
            foreach (ThingDef thing in stock.thingDefs)
            {
                for (int count = stock.min; count <= stock.max; count++)
                {
                    ThingDef localThing = thing;
                    int localCount = count;
                    options.Add(new FloatMenuOption("NGP_MedicineCarried".Translate(localCount, localThing.LabelCap), delegate
                    {
                        PawnGroupRule rule = Rule();
                        rule.medicineSet = true;
                        rule.medicine = localThing;
                        rule.medicineCount = localCount;
                    }, localThing));
                }
            }

            return options;
        }
    }
}
