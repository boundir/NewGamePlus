using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Boundir.NewGamePlus
{
    public class NamedStorageSettings : IExposable
    {
        public string name;
        public StorageSettings settings = new StorageSettings();

        public void ExposeData()
        {
            Scribe_Values.Look(ref name, "name");
            Scribe_Deep.Look(ref settings, "settings");

            if (Scribe.mode == LoadSaveMode.PostLoadInit && settings == null)
            {
                settings = new StorageSettings();
            }
        }
    }

    /// <summary>
    /// The hand-picked named storage settings shared by every profile, and the button that pastes one onto a stockpile or storage building.
    /// </summary>
    public static class StorageLibrary
    {
        public const int MaxNameLength = 40;

        private static Texture2D pasteIcon;

        private static readonly List<StorageSettings> pasteTargets = new List<StorageSettings>();
        private static int pasteMenuFrame = -1;

        public static List<NamedStorageSettings> Entries => PersistentStore.Data.storageLibrary;

        public static string NameProblem(string name, NamedStorageSettings renaming = null)
        {
            if (name.NullOrEmpty() || name.Trim().Length == 0)
            {
                return "NGP_StorageLibraryNameEmpty";
            }

            List<NamedStorageSettings> entries = Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i] != renaming && string.Equals(entries[i].name, name.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return "NGP_StorageLibraryNameTaken";
                }
            }

            return null;
        }

        public static string UnusedName(string wanted)
        {
            if (NameProblem(wanted) == null)
            {
                return wanted;
            }

            for (int i = 2; i < 1000; i++)
            {
                string candidate = wanted + " " + i;
                if (NameProblem(candidate) == null)
                {
                    return candidate;
                }
            }

            return wanted;
        }

        public static NamedStorageSettings Add(string name)
        {
            NamedStorageSettings entry = new NamedStorageSettings { name = name.Trim() };
            if (StorageSettingsClipboard.HasCopiedSettings)
            {
                StorageSettingsClipboard.PasteInto(entry.settings);
            }
            else
            {
                entry.settings.SetFromPreset(StorageSettingsPreset.DefaultStockpile);
            }

            Entries.Add(entry);
            Entries.SortBy(e => e.name);
            return entry;
        }

        // Harmony postfix on StorageSettingsClipboard.CopyPasteGizmosFor.
        public static void AddPasteStoredGizmo(ref IEnumerable<Gizmo> __result, StorageSettings s)
        {
            if (s == null || Entries.Count == 0
                || !(s.owner is Zone_Stockpile || (s.owner is Building building && StorageDefaults.Untouched(building.def) != null)))
            {
                return;
            }

            __result = WithPasteStored(__result, s);
        }

        private static IEnumerable<Gizmo> WithPasteStored(IEnumerable<Gizmo> gizmos, StorageSettings target)
        {
            foreach (Gizmo gizmo in gizmos)
            {
                yield return gizmo;
            }

            if (pasteIcon == null)
            {
                pasteIcon = ContentFinder<Texture2D>.Get("UI/Commands/PasteSettings");
            }

            yield return new Command_Action
            {
                icon = pasteIcon,
                defaultLabel = "NGP_PasteStored".Translate(),
                defaultDesc = "NGP_PasteStoredDesc".Translate(),
                action = () => OpenPasteMenu(target)
            };
        }

        // With several storages selected the game runs the command once for each, in the same frame: one menu serves them all.
        private static void OpenPasteMenu(StorageSettings target)
        {
            if (pasteMenuFrame != Time.frameCount)
            {
                pasteMenuFrame = Time.frameCount;
                pasteTargets.Clear();

                List<FloatMenuOption> options = new List<FloatMenuOption>();
                foreach (NamedStorageSettings entry in Entries)
                {
                    NamedStorageSettings local = entry;
                    options.Add(new FloatMenuOption(local.name, delegate
                    {
                        for (int i = 0; i < pasteTargets.Count; i++)
                        {
                            pasteTargets[i].CopyFrom(local.settings);
                        }

                        SoundDefOf.Tick_High.PlayOneShotOnCamera();
                        Messages.Message("NGP_PastedStored".Translate(local.name), MessageTypeDefOf.NeutralEvent, historical: false);
                    }));
                }

                Find.WindowStack.Add(new FloatMenu(options));
            }

            pasteTargets.Add(target);
        }
    }
}
