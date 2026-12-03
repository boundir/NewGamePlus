using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Boundir.NewGamePlus
{
    public static class StorageTabUI
    {
        private const float RowHeight = 36f;
        private const float HeaderHeight = 30f;
        private const float IconSize = 28f;
        private const float EditWidth = 90f;
        private const float PasteWidth = 170f;
        private const float OpenWidth = 90f;

        private static Vector2 scrollPosition;
        private static float contentHeight;

        public static void Draw(Rect rect)
        {
            Profile data = PersistentStore.Profile;

            Text.Font = GameFont.Tiny;
            GUI.color = Color.gray;
            string description = "NGP_StorageTabDesc".Translate();
            float descriptionHeight = Text.CalcHeight(description, rect.width);
            Widgets.Label(new Rect(rect.x, rect.y, rect.width, descriptionHeight), description);
            Text.Font = GameFont.Small;
            GUI.color = Color.white;

            Rect footer = new Rect(rect.x, rect.yMax - 34f, rect.width, 30f);
            float listTop = rect.y + descriptionHeight + 8f;
            Rect outRect = new Rect(rect.x, listTop, rect.width, footer.y - listTop - 8f);

            Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, Mathf.Max(contentHeight, outRect.height));
            Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect);
            float y = DrawZones(data, viewRect.width, 0f);
            y = DrawBuildings(data, viewRect.width, y + 8f);
            y = DrawLibrary(viewRect.width, y + 8f);
            contentHeight = y;
            Widgets.EndScrollView();

            float buttonWidth = (footer.width - 20f) / 3f;
            Rect addRect = new Rect(footer.x, footer.y, buttonWidth, 30f);
            Rect libraryRect = new Rect(addRect.xMax + 10f, footer.y, buttonWidth, 30f);
            Rect resetRect = new Rect(footer.xMax - buttonWidth, footer.y, buttonWidth, 30f);

            if (Widgets.ButtonText(addRect, "NGP_AddStorageBuilding".Translate()))
            {
                OpenAddMenu(data);
            }

            TooltipHandler.TipRegionByKey(libraryRect, StorageSettingsClipboard.HasCopiedSettings ? "NGP_AddToStorageLibraryTip" : "NGP_AddToStorageLibraryNothingCopiedTip");
            if (Widgets.ButtonText(libraryRect, "NGP_AddToStorageLibrary".Translate()))
            {
                Find.WindowStack.Add(new Dialog_EnterName(
                    "NGP_AddToStorageLibrary".Translate(),
                    StorageLibrary.UnusedName("NGP_StorageLibraryNewName".Translate()),
                    StorageLibrary.MaxNameLength,
                    name => StorageLibrary.NameProblem(name),
                    delegate (string name)
                    {
                        StorageLibrary.Add(name);
                        PersistentStore.Save();
                    }));
            }

            if (Utils.DisableableButton(resetRect, "NGP_ResetToVanilla".Translate(), data.storage.Count > 0))
            {
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("NGP_ConfirmResetStorage".Translate(), delegate
                {
                    data.storage.Clear();
                    StorageDefaults.Refresh();
                    PersistentStore.Save();
                }));
            }
        }

        private static float DrawHeader(float width, float y, string key, string tipKey)
        {
            Rect rect = new Rect(0f, y, width, HeaderHeight);
            Text.Anchor = TextAnchor.LowerLeft;
            Widgets.Label(new Rect(rect.x + 4f, rect.y, rect.width, rect.height - 4f), key.Translate());
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = new Color(1f, 1f, 1f, 0.25f);
            Widgets.DrawLineHorizontal(0f, rect.yMax - 2f, width);
            GUI.color = Color.white;
            TooltipHandler.TipRegionByKey(rect, tipKey);
            return rect.yMax;
        }

        private static float DrawNote(float width, float y, string key)
        {
            GUI.color = Color.gray;
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(8f, y, width - 8f, RowHeight), key.Translate());
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
            return y + RowHeight;
        }

        private struct RowRects
        {
            public Rect row;
            public Rect icon;
            public Rect label;
            public Rect edit;
            public Rect paste;
            public Rect open;
            public Rect delete;
        }

        private static RowRects Layout(float width, float y, int index)
        {
            RowRects rects = new RowRects { row = new Rect(0f, y, width, RowHeight) };
            float buttonY = y + (RowHeight - 28f) / 2f;

            if (index % 2 == 1)
            {
                Widgets.DrawLightHighlight(rects.row);
            }

            rects.delete = new Rect(width - 28f, y + (RowHeight - 24f) / 2f, 24f, 24f);
            rects.open = new Rect(rects.delete.x - 10f - OpenWidth, buttonY, OpenWidth, 28f);
            rects.paste = new Rect(rects.open.x - 10f - PasteWidth, buttonY, PasteWidth, 28f);
            rects.edit = new Rect(rects.paste.x - 6f - EditWidth, buttonY, EditWidth, 28f);
            rects.icon = new Rect(4f, y + (RowHeight - IconSize) / 2f, IconSize, IconSize);
            rects.label = new Rect(IconSize + 12f, y, rects.edit.x - IconSize - 20f, RowHeight);
            return rects;
        }

        private static void DrawLabel(Rect labelRect, string label, StorageSettings settings)
        {
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(labelRect, label.Truncate(labelRect.width * 0.55f));

            Text.Font = GameFont.Tiny;
            GUI.color = Color.gray;
            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.Label(labelRect, settings != null
                ? "NGP_StorageRowSummary".Translate(settings.Priority.Label().CapitalizeFirst(), settings.filter.AllowedDefCount)
                : "NGP_Untouched".Translate());
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
        }

        private static bool PasteButton(Rect rect)
        {
            bool canPaste = StorageSettingsClipboard.HasCopiedSettings;
            TooltipHandler.TipRegionByKey(rect, canPaste ? "NGP_PasteStorageTip" : "NGP_PasteStorageNothingTip");
            return Utils.DisableableButton(rect, "NGP_PasteStorage".Translate(), canPaste);
        }

        private static void PasteInto(StoredStorageSettings stored)
        {
            StorageSettingsClipboard.PasteInto(stored.settings);
            StorageDefaults.RecomputeOpen(stored);
            StorageDefaults.Refresh();
            PersistentStore.Save();
        }

        private static float DrawZones(Profile data, float width, float y)
        {
            y = DrawHeader(width, y, "NGP_StorageZones", "NGP_StorageZonesTip");

            for (int i = 0; i < StorageDefaults.ZoneKinds.Length; i++)
            {
                StorageSettingsPreset zone = StorageDefaults.ZoneKinds[i];
                StoredStorageSettings stored = data.StorageFor(zone);
                RowRects rects = Layout(width, y, i);

                DrawLabel(rects.label, zone.PresetName().CapitalizeFirst(), stored?.settings);

                if (Utils.DisableableButton(rects.edit, "NGP_EditPolicies".Translate(), FilterTreeGuard.CanEditFilters))
                {
                    Find.WindowStack.Add(new Dialog_EditStoredStorage(StorageDefaults.Store(zone)));
                }

                if (PasteButton(rects.paste))
                {
                    PasteInto(StorageDefaults.Store(zone));
                }

                if (stored != null)
                {
                    Utils.OpenFilterToggle(rects.open, ref stored.open);

                    TooltipHandler.TipRegionByKey(rects.delete, "NGP_RemoveStoredStorageTip");
                    if (Widgets.ButtonImage(rects.delete, TexButton.Delete))
                    {
                        data.storage.Remove(stored);
                        PersistentStore.Save();
                    }
                }

                y += RowHeight;
            }

            return y;
        }

        private static float DrawBuildings(Profile data, float width, float y)
        {
            y = DrawHeader(width, y, "NGP_StorageBuildings", "NGP_StorageBuildingsTip");

            StoredStorageSettings toRemove = null;
            int index = 0;
            for (int i = 0; i < data.storage.Count; i++)
            {
                StoredStorageSettings stored = data.storage[i];
                if (stored.building == null)
                {
                    continue;
                }

                RowRects rects = Layout(width, y, index++);
                Widgets.ThingIcon(rects.icon, stored.building);
                DrawLabel(rects.label, stored.LabelCap, stored.settings);

                if (Utils.DisableableButton(rects.edit, "NGP_EditPolicies".Translate(), FilterTreeGuard.CanEditFilters))
                {
                    Find.WindowStack.Add(new Dialog_EditStoredStorage(stored));
                }

                if (PasteButton(rects.paste))
                {
                    PasteInto(stored);
                }

                Utils.OpenFilterToggle(rects.open, ref stored.open);

                TooltipHandler.TipRegionByKey(rects.delete, "NGP_RemoveStoredStorageTip");
                if (Widgets.ButtonImage(rects.delete, TexButton.Delete))
                {
                    toRemove = stored;
                }

                y += RowHeight;
            }

            if (index == 0)
            {
                y = DrawNote(width, y, "NGP_NoStoredStorage");
            }

            if (toRemove != null)
            {
                data.storage.Remove(toRemove);
                StorageDefaults.Refresh();
                PersistentStore.Save();
            }

            return y;
        }

        private static float DrawLibrary(float width, float y)
        {
            y = DrawHeader(width, y, "NGP_StorageLibrary", "NGP_StorageLibraryTip");

            List<NamedStorageSettings> entries = StorageLibrary.Entries;
            NamedStorageSettings toRemove = null;

            for (int i = 0; i < entries.Count; i++)
            {
                NamedStorageSettings entry = entries[i];
                RowRects rects = Layout(width, y, i);

                Rect renameRect = new Rect(rects.icon.x + 2f, rects.icon.y + 2f, 24f, 24f);
                TooltipHandler.TipRegionByKey(renameRect, "NGP_RenameStorageLibraryTip");
                if (Widgets.ButtonImage(renameRect, TexButton.Rename))
                {
                    Find.WindowStack.Add(new Dialog_EnterName(
                        "Rename".Translate(),
                        entry.name,
                        StorageLibrary.MaxNameLength,
                        name => StorageLibrary.NameProblem(name, entry),
                        delegate (string name)
                        {
                            entry.name = name.Trim();
                            StorageLibrary.Entries.SortBy(e => e.name);
                            PersistentStore.Save();
                        }));
                }

                // A library entry has no open toggle, so its buttons take that place.
                Rect pasteRect = new Rect(rects.open.xMax - PasteWidth, rects.paste.y, PasteWidth, 28f);
                Rect editRect = new Rect(pasteRect.x - 6f - EditWidth, rects.edit.y, EditWidth, 28f);
                Rect labelRect = new Rect(rects.label.x, rects.label.y, editRect.x - rects.label.x - 8f, RowHeight);
                DrawLabel(labelRect, entry.name, entry.settings);

                if (Utils.DisableableButton(editRect, "NGP_EditPolicies".Translate(), FilterTreeGuard.CanEditFilters))
                {
                    Find.WindowStack.Add(new Dialog_EditStoredStorage(entry.name, entry.settings));
                }

                if (PasteButton(pasteRect))
                {
                    StorageSettingsClipboard.PasteInto(entry.settings);
                    PersistentStore.Save();
                }

                TooltipHandler.TipRegionByKey(rects.delete, "NGP_RemoveStorageLibraryTip");
                if (Widgets.ButtonImage(rects.delete, TexButton.Delete))
                {
                    toRemove = entry;
                }

                y += RowHeight;
            }

            if (entries.Count == 0)
            {
                y = DrawNote(width, y, "NGP_StorageLibraryEmpty");
            }

            if (toRemove != null)
            {
                NamedStorageSettings removing = toRemove;
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("NGP_ConfirmRemoveStorageLibrary".Translate(removing.name), delegate
                {
                    StorageLibrary.Entries.Remove(removing);
                    PersistentStore.Save();
                }, destructive: true));
            }

            return y;
        }

        private static void OpenAddMenu(Profile data)
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            foreach (ThingDef building in StorageDefaults.Buildings)
            {
                if (data.StorageFor(building) != null)
                {
                    continue;
                }

                ThingDef local = building;
                options.Add(new FloatMenuOption(local.LabelCap, delegate
                {
                    StorageDefaults.Store(local);
                    PersistentStore.Save();
                }, local));
            }

            if (options.Count == 0)
            {
                options.Add(new FloatMenuOption("NGP_NoStorageBuildingLeft".Translate(), null));
            }

            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
