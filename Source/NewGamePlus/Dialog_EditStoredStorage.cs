using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Boundir.NewGamePlus
{
    public class Dialog_EditStoredStorage : Window
    {
        private const int StorageTreeOpenMask = 8;

        private readonly string title;
        private readonly StorageSettings settings;
        private readonly ThingFilter parentFilter;
        private readonly ThingFilterUI.UIState filterState = new ThingFilterUI.UIState();

        public override Vector2 InitialSize => new Vector2(420f, 680f);

        public Dialog_EditStoredStorage(StoredStorageSettings stored)
            : this(stored.LabelCap, stored.settings, stored.building?.building?.fixedStorageSettings?.filter)
        {
        }

        public Dialog_EditStoredStorage(string title, StorageSettings settings, ThingFilter parentFilter = null)
        {
            this.title = title;
            this.settings = settings;
            this.parentFilter = parentFilter;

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

            Rect priorityRect = new Rect(0f, 40f, Mathf.Min(inRect.width, 220f), 30f);
            if (Widgets.ButtonText(priorityRect, "Priority".Translate() + ": " + settings.Priority.Label().CapitalizeFirst()))
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>();
                foreach (StoragePriority priority in Enum.GetValues(typeof(StoragePriority)))
                {
                    if (priority == StoragePriority.Unstored)
                    {
                        continue;
                    }

                    StoragePriority local = priority;
                    options.Add(new FloatMenuOption(local.Label().CapitalizeFirst(), () => settings.Priority = local));
                }

                Find.WindowStack.Add(new FloatMenu(options));
            }

            Rect filterRect = new Rect(0f, priorityRect.yMax + 8f, inRect.width, inRect.height - priorityRect.yMax - 8f - CloseButSize.y - 8f);
            ThingFilterUI.DoThingFilterConfigWindow(filterRect, filterState, settings.filter, parentFilter, StorageTreeOpenMask);
        }

        public override void PostClose()
        {
            base.PostClose();
            StorageDefaults.Refresh();
            PersistentStore.Save();
        }
    }
}
