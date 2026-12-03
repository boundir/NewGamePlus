using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Boundir.NewGamePlus
{
    public static class WorkTabUI
    {
        private const float RowHeight = 30f;
        private const float HeaderHeight = 30f;
        private const float ValueWidth = 170f;
        private const float SkillWidth = 130f;
        private const int MaxSkill = 20;

        private static Vector2 scrollPosition;
        private static float contentHeight;

        private static PawnGroup? currentGroup;

        private static List<WorkTypeDef> basicWork;
        private static List<WorkTypeDef> skilledWork;

        private static void EnsureWorkTypes()
        {
            if (basicWork != null)
            {
                return;
            }

            List<WorkTypeDef> ordered = DefDatabase<WorkTypeDef>.AllDefsListForReading.Where(w => w.visible).OrderByDescending(w => w.naturalPriority).ToList();
            basicWork = ordered.Where(w => !WorkTables.IsSkilled(w)).ToList();
            skilledWork = ordered.Where(WorkTables.IsSkilled).ToList();
        }

        public static void Draw(Rect rect)
        {
            EnsureWorkTypes();
            Profile data = PersistentStore.Profile;
            if (currentGroup != null && !PawnGroups.Exists(currentGroup.Value))
            {
                currentGroup = null;
            }

            Text.Font = GameFont.Tiny;
            GUI.color = Color.gray;
            string description = "NGP_WorkTabDesc".Translate();
            float descriptionHeight = Text.CalcHeight(description, rect.width);
            Widgets.Label(new Rect(rect.x, rect.y, rect.width, descriptionHeight), description);
            Text.Font = GameFont.Small;
            GUI.color = Color.white;

            float y = rect.y + descriptionHeight + 8f;
            DrawTableSelector(new Rect(rect.x, y, rect.width, 30f), data);
            y += 38f;

            Rect footer = new Rect(rect.x, rect.yMax - 34f, rect.width, 30f);
            Rect outRect = new Rect(rect.x, y, rect.width, footer.y - y - 8f);
            Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, Mathf.Max(contentHeight, outRect.height));

            WorkTable table = WorkTables.TableFor(data, currentGroup);

            Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect);
            float rowY = DrawBlock(data, table, viewRect.width, 0f, basicWork, skilled: false);
            rowY = DrawBlock(data, table, viewRect.width, rowY + 10f, skilledWork, skilled: true);
            contentHeight = rowY;
            Widgets.EndScrollView();

            Rect brawlerRect = new Rect(footer.x, footer.y, 360f, 30f);
            TooltipHandler.TipRegionByKey(brawlerRect, "NGP_BrawlersDoNotHuntTip");
            Widgets.CheckboxLabeled(brawlerRect, "NGP_BrawlersDoNotHunt".Translate(), ref data.brawlersDoNotHunt);

            Rect resetRect = new Rect(footer.xMax - 240f, footer.y, 240f, 30f);
            if (Utils.DisableableButton(resetRect, "NGP_ResetWorkTable".Translate(), table != null && table.entries.Count > 0))
            {
                PawnGroup? resetting = currentGroup;
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("NGP_ConfirmResetWorkTable".Translate(TableLabel(resetting)), delegate
                {
                    WorkTables.TableFor(PersistentStore.Profile, resetting)?.entries.Clear();
                    PersistentStore.Save();
                }));
            }
        }

        private static string TableLabel(PawnGroup? group)
        {
            return group == null ? "NGP_Everyone".Translate().ToString() : PawnGroups.LabelKey(group.Value).Translate().ToString();
        }

        private static void DrawTableSelector(Rect rect, Profile data)
        {
            List<PawnGroup?> tables = new List<PawnGroup?> { null };
            foreach (PawnGroup group in WorkTables.Groups)
            {
                if (PawnGroups.Exists(group))
                {
                    tables.Add(group);
                }
            }

            float width = Mathf.Min(180f, (rect.width - (tables.Count - 1) * 6f) / tables.Count);
            for (int i = 0; i < tables.Count; i++)
            {
                PawnGroup? group = tables[i];
                Rect button = new Rect(rect.x + i * (width + 6f), rect.y, width, rect.height);
                bool selected = group == currentGroup;
                WorkTable table = WorkTables.TableFor(data, group);
                string label = TableLabel(group);
                if (table != null && table.entries.Count > 0)
                {
                    label += " (" + table.entries.Count + ")";
                }

                if (selected)
                {
                    Widgets.DrawHighlightSelected(button);
                }

                TooltipHandler.TipRegionByKey(button, group == null ? "NGP_WorkTableEveryoneTip" : "NGP_WorkTableGroupTip");
                if (Widgets.ButtonText(button, label.Truncate(width - 12f)) && !selected)
                {
                    currentGroup = group;
                    scrollPosition = Vector2.zero;
                }
            }
        }

        private static float DrawBlock(Profile data, WorkTable table, float width, float y, List<WorkTypeDef> workTypes, bool skilled)
        {
            float firstX = width - (skilled ? 2f * ValueWidth + SkillWidth : ValueWidth);
            float secondX = firstX + ValueWidth;
            float skillX = secondX + ValueWidth;

            Rect header = new Rect(0f, y, width, HeaderHeight);
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(4f, y, firstX - 4f, HeaderHeight), (skilled ? "NGP_SkilledWork" : "NGP_BasicWork").Translate());
            Text.Anchor = TextAnchor.UpperLeft;
            TooltipHandler.TipRegionByKey(new Rect(0f, y, firstX, HeaderHeight), skilled ? "NGP_SkilledWorkTip" : "NGP_BasicWorkTip");

            // The block header sets a whole column at once.
            if (skilled)
            {
                if (HeaderButton(new Rect(firstX, y, ValueWidth, HeaderHeight), "NGP_WithPassion", "NGP_WithPassionTip"))
                {
                    Find.WindowStack.Add(new FloatMenu(ValueOptions(value => SetAll(workTypes, first: true, value))));
                }

                if (HeaderButton(new Rect(secondX, y, ValueWidth, HeaderHeight), "NGP_WithoutPassion", "NGP_WithoutPassionTip"))
                {
                    Find.WindowStack.Add(new FloatMenu(ValueOptions(value => SetAll(workTypes, first: false, value))));
                }

                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = Color.gray;
                Rect skillHeader = new Rect(skillX, y, SkillWidth, HeaderHeight);
                Widgets.Label(skillHeader, "NGP_OrFromSkill".Translate());
                GUI.color = Color.white;
                Text.Anchor = TextAnchor.UpperLeft;
                Text.Font = GameFont.Small;
                TooltipHandler.TipRegionByKey(skillHeader, "NGP_OrFromSkillTip");
            }
            else if (HeaderButton(new Rect(firstX, y, ValueWidth, HeaderHeight), "NGP_WorkValue", "NGP_WorkValueTip"))
            {
                Find.WindowStack.Add(new FloatMenu(ValueOptions(value => SetAll(workTypes, first: true, value))));
            }

            GUI.color = new Color(1f, 1f, 1f, 0.25f);
            Widgets.DrawLineHorizontal(0f, header.yMax - 1f, width);
            GUI.color = Color.white;
            y += HeaderHeight;

            for (int i = 0; i < workTypes.Count; i++)
            {
                WorkTypeDef workType = workTypes[i];
                Rect row = new Rect(0f, y, width, RowHeight);
                if (i % 2 == 1)
                {
                    Widgets.DrawLightHighlight(row);
                }

                Rect labelRect = new Rect(8f, y, firstX - 8f, RowHeight);
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(labelRect, WorkLabel(workType));
                Text.Anchor = TextAnchor.UpperLeft;
                TooltipHandler.TipRegion(labelRect, SkillsTip(workType));

                WorkTableEntry entry = table?.EntryFor(workType);
                WorkTableEntry everyone = currentGroup != null ? data.workEveryone.EntryFor(workType) : null;

                ValueCell(new Rect(firstX, y, ValueWidth, RowHeight), entry?.withPassion ?? WorkTables.Unset, everyone?.withPassion ?? WorkTables.Unset,
                    value => Entry(workType).withPassion = value);

                if (skilled)
                {
                    ValueCell(new Rect(secondX, y, ValueWidth, RowHeight), entry?.withoutPassion ?? WorkTables.Unset, everyone?.withoutPassion ?? WorkTables.Unset,
                        value => Entry(workType).withoutPassion = value);
                    SkillCell(new Rect(skillX, y, SkillWidth, RowHeight), entry?.skillAtLeast ?? 0, everyone?.skillAtLeast ?? 0, workType);
                }

                y += RowHeight;
            }

            return y;
        }

        private static string WorkLabel(WorkTypeDef workType)
        {
            string label = workType.labelShort.NullOrEmpty() ? workType.label : workType.labelShort;
            return label.CapitalizeFirst();
        }

        private static string SkillsTip(WorkTypeDef workType)
        {
            string tip = workType.gerundLabel.NullOrEmpty() ? WorkLabel(workType) : workType.gerundLabel.CapitalizeFirst();
            if (WorkTables.IsSkilled(workType))
            {
                tip += "\n" + "NGP_WorkUsesSkills".Translate(workType.relevantSkills.Select(s => s.LabelCap.ToString()).ToCommaList());
            }

            return tip;
        }

        private static WorkTableEntry Entry(WorkTypeDef workType)
        {
            return WorkTables.TableFor(PersistentStore.Profile, currentGroup, create: true).EntryFor(workType, create: true);
        }

        private static void AfterEdit()
        {
            Profile data = PersistentStore.Profile;
            data.workEveryone.Prune();
            foreach (WorkTable table in data.workGroups)
            {
                table.Prune();
            }
        }

        private static void SetAll(List<WorkTypeDef> workTypes, bool first, int value)
        {
            foreach (WorkTypeDef workType in workTypes)
            {
                WorkTableEntry entry = Entry(workType);
                if (first)
                {
                    entry.withPassion = value;
                }
                else
                {
                    entry.withoutPassion = value;
                }
            }

            AfterEdit();
        }

        private static bool HeaderButton(Rect rect, string labelKey, string tipKey)
        {
            Rect button = rect.ContractedBy(2f);
            TooltipHandler.TipRegionByKey(button, tipKey);
            return Widgets.ButtonText(button, labelKey.Translate());
        }

        private static string ValueLabel(int value)
        {
            switch (value)
            {
                case WorkTables.Unset:
                    return (currentGroup == null ? "NGP_Untouched" : "NGP_SameAsEveryone").Translate();
                case WorkTables.Untouched:
                    return "NGP_Untouched".Translate();
                case WorkTables.Off:
                    return "NGP_WorkOff".Translate();
                default:
                    return "NGP_WorkPriority".Translate(value);
            }
        }

        private static List<FloatMenuOption> ValueOptions(Action<int> set)
        {
            void Choose(int value)
            {
                set(value);
                AfterEdit();
            }

            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption(ValueLabel(WorkTables.Unset), () => Choose(WorkTables.Unset))
            };

            if (currentGroup != null)
            {
                options.Add(new FloatMenuOption(ValueLabel(WorkTables.Untouched), () => Choose(WorkTables.Untouched)));
            }

            options.Add(new FloatMenuOption(ValueLabel(WorkTables.Off), () => Choose(WorkTables.Off)));
            for (int priority = 1; priority <= WorkTables.Lowest; priority++)
            {
                int local = priority;
                options.Add(new FloatMenuOption(ValueLabel(local), () => Choose(local)));
            }

            return options;
        }

        private static void ValueCell(Rect cell, int own, int everyone, Action<int> set)
        {
            Rect button = cell.ContractedBy(2f);
            bool inherited = own == WorkTables.Unset;
            string label = inherited && currentGroup != null && everyone != WorkTables.Unset ? ValueLabel(everyone) : ValueLabel(own);

            GUI.color = inherited ? new Color(1f, 1f, 1f, 0.5f) : Color.white;
            bool clicked = Widgets.ButtonText(button, label.Truncate(button.width - 12f));
            GUI.color = Color.white;

            if (inherited && currentGroup != null)
            {
                TooltipHandler.TipRegion(button, "NGP_SameAsEveryoneTip".Translate(label));
            }

            if (clicked)
            {
                Find.WindowStack.Add(new FloatMenu(ValueOptions(set)));
            }
        }

        private static void SkillCell(Rect cell, int own, int everyone, WorkTypeDef workType)
        {
            Rect button = cell.ContractedBy(2f);
            bool inherited = own == 0;
            int shown = inherited ? everyone : own;
            string label = shown > 0 ? "NGP_SkillAtLeast".Translate(shown).ToString() : "-";

            GUI.color = inherited ? new Color(1f, 1f, 1f, 0.5f) : Color.white;
            bool clicked = Widgets.ButtonText(button, label);
            GUI.color = Color.white;
            TooltipHandler.TipRegionByKey(button, "NGP_OrFromSkillTip");

            if (!clicked)
            {
                return;
            }

            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption((currentGroup == null ? "NGP_SkillNotUsed" : "NGP_SameAsEveryone").Translate(), delegate
                {
                    Entry(workType).skillAtLeast = 0;
                    AfterEdit();
                })
            };

            for (int level = 1; level <= MaxSkill; level++)
            {
                int local = level;
                options.Add(new FloatMenuOption("NGP_SkillAtLeast".Translate(local), delegate
                {
                    Entry(workType).skillAtLeast = local;
                    AfterEdit();
                }));
            }

            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
