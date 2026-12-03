using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Boundir.NewGamePlus
{
    /// <summary>
    /// Paints a stored schedule the way the game's Schedule tab does: pick an assignment, then drag over the hours.
    /// </summary>
    public class Dialog_EditSchedule : Window
    {
        private const float CellHeight = 30f;
        private const float HourLabelHeight = 18f;

        private readonly string title;
        private readonly List<TimeAssignmentDef> fallback;
        private readonly string clearKey;
        private readonly Action<List<TimeAssignmentDef>> onClose;

        // Null while the row has no schedule of its own.
        private List<TimeAssignmentDef> schedule;

        public override Vector2 InitialSize => new Vector2(720f, 330f);

        /// <param name="current">The row's own schedule, or null.</param>
        /// <param name="fallback">What the row gets while it has no schedule of its own; shown dimmed.</param>
        /// <param name="clearKey">Label of the button that removes the row's own schedule.</param>
        public Dialog_EditSchedule(string title, List<TimeAssignmentDef> current, List<TimeAssignmentDef> fallback, string clearKey, Action<List<TimeAssignmentDef>> onClose)
        {
            this.title = title;
            this.fallback = fallback;
            this.clearKey = clearKey;
            this.onClose = onClose;
            schedule = current != null ? new List<TimeAssignmentDef>(current) : null;

            forcePause = true;
            doCloseX = true;
            doCloseButton = true;
            absorbInputAroundWindow = true;
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, inRect.width, 36f), title);
            Text.Font = GameFont.Small;

            // The game lays its selector out from a 191 by 65 rect, as its Schedule tab passes.
            TimeAssignmentSelector.DrawTimeAssignmentSelectorGrid(new Rect(0f, 44f, 191f, 65f));

            float stripY = 44f + 40f;
            float cellWidth = inRect.width / Schedules.Hours;

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.LowerCenter;
            for (int hour = 0; hour < Schedules.Hours; hour++)
            {
                Widgets.Label(new Rect(hour * cellWidth, stripY, cellWidth, HourLabelHeight), hour.ToString());
            }

            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;

            List<TimeAssignmentDef> shown = schedule ?? fallback;
            bool painting = Input.GetMouseButton(0);
            for (int hour = 0; hour < Schedules.Hours; hour++)
            {
                Rect cell = new Rect(hour * cellWidth, stripY + HourLabelHeight, cellWidth, CellHeight).ContractedBy(1f);
                GUI.color = schedule != null ? Color.white : new Color(1f, 1f, 1f, 0.45f);
                GUI.DrawTexture(cell, shown[hour].ColorTexture);
                GUI.color = Color.white;

                if (!Mouse.IsOver(cell))
                {
                    continue;
                }

                Widgets.DrawBox(cell, 2);
                TimeAssignmentDef selected = TimeAssignmentSelector.selectedAssignment;
                if (painting && selected != null && (schedule == null || schedule[hour] != selected))
                {
                    if (schedule == null)
                    {
                        schedule = new List<TimeAssignmentDef>(fallback);
                    }

                    schedule[hour] = selected;
                    SoundDefOf.Designate_DragStandard_Changed_NoCam.PlayOneShotOnCamera();
                }
            }

            float buttonY = stripY + HourLabelHeight + CellHeight + 14f;
            Rect pasteRect = new Rect(0f, buttonY, 220f, 30f);
            Rect clearRect = new Rect(pasteRect.xMax + 10f, buttonY, 220f, 30f);

            List<TimeAssignmentDef> copied = Schedules.CopiedInGame();
            TooltipHandler.TipRegionByKey(pasteRect, copied != null ? "NGP_PasteScheduleTip" : "NGP_PasteScheduleNothingTip");
            if (Utils.DisableableButton(pasteRect, "NGP_PasteSchedule".Translate(), copied != null))
            {
                schedule = new List<TimeAssignmentDef>(copied);
            }

            if (Utils.DisableableButton(clearRect, clearKey.Translate(), schedule != null))
            {
                schedule = null;
            }
        }

        public override void PostClose()
        {
            base.PostClose();
            onClose(schedule);
            PersistentStore.Save();
        }
    }
}
