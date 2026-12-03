using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Boundir.NewGamePlus
{
    /// <summary>
    /// The row above the settings tabs: which profile is being edited, and the actions on profiles.
    /// </summary>
    public static class ProfileStripUI
    {
        public const float Height = 30f;

        private const float Gap = 6f;
        private const float DropdownWidth = 220f;

        public static void Draw(Rect rect)
        {
            Profile active = PersistentStore.Profile;

            string label = "NGP_Profile".Translate();
            Rect labelRect = new Rect(rect.x, rect.y, Text.CalcSize(label).x + 8f, rect.height);
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(labelRect, label);
            Text.Anchor = TextAnchor.UpperLeft;

            Rect dropdownRect = new Rect(labelRect.xMax, rect.y, DropdownWidth, rect.height);
            if (Widgets.ButtonText(dropdownRect, active.name.Truncate(DropdownWidth - 20f)))
            {
                Find.WindowStack.Add(new FloatMenu(ProfileOptions(active)));
            }

            TooltipHandler.TipRegionByKey(dropdownRect, Current.ProgramState == ProgramState.Playing ? "NGP_ProfileTipInGame" : "NGP_ProfileTip");

            float x = dropdownRect.xMax + Gap * 2f;

            if (Button(rect, ref x, "NGP_ProfileNew", "NGP_ProfileNewTip"))
            {
                Find.WindowStack.Add(new Dialog_ProfileName(
                    "NGP_ProfileNew".Translate(),
                    PersistentStore.UnusedName("NGP_ProfileNewName".Translate()),
                    null,
                    name => AfterSwitch(PersistentStore.Create(name))));
            }

            if (Button(rect, ref x, "NGP_ProfileDuplicate", "NGP_ProfileDuplicateTip"))
            {
                Find.WindowStack.Add(new Dialog_ProfileName(
                    "NGP_ProfileDuplicate".Translate(),
                    PersistentStore.UnusedName(active.name),
                    null,
                    name => AfterSwitch(PersistentStore.Duplicate(active, name))));
            }

            if (Button(rect, ref x, "NGP_ProfileRename", "NGP_ProfileRenameTip"))
            {
                Find.WindowStack.Add(new Dialog_ProfileName(
                    "NGP_ProfileRename".Translate(),
                    active.name,
                    active,
                    name =>
                    {
                        if (!PersistentStore.Rename(active, name))
                        {
                            Messages.Message("NGP_ProfileActionFailed".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                        }
                    }));
            }

            bool canDelete = PersistentStore.Profiles.Count > 1;
            if (Button(rect, ref x, "NGP_ProfileDelete", canDelete ? "NGP_ProfileDeleteTip" : "NGP_ProfileDeleteLastTip", canDelete))
            {
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                    "NGP_ConfirmDeleteProfile".Translate(active.name),
                    () =>
                    {
                        if (PersistentStore.Delete(active))
                        {
                            NotifySwitchedInGame();
                        }
                        else
                        {
                            Messages.Message("NGP_ProfileActionFailed".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                        }
                    },
                    destructive: true));
            }

            if (Button(rect, ref x, "NGP_ProfileOpenFolder", "NGP_ProfileOpenFolderTip"))
            {
                Application.OpenURL(PersistentStore.ProfilesFolderPath);
            }
        }

        private static bool Button(Rect strip, ref float x, string labelKey, string tipKey, bool enabled = true)
        {
            string label = labelKey.Translate();
            Rect rect = new Rect(x, strip.y, Text.CalcSize(label).x + 24f, strip.height);
            x = rect.xMax + Gap;

            TooltipHandler.TipRegionByKey(rect, tipKey);

            if (enabled)
            {
                return Widgets.ButtonText(rect, label);
            }

            GUI.color = Color.gray;
            Widgets.ButtonText(rect, label, active: false);
            GUI.color = Color.white;
            return false;
        }

        private static List<FloatMenuOption> ProfileOptions(Profile active)
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            foreach (Profile profile in PersistentStore.Profiles)
            {
                Profile local = profile;
                string label = local == active ? "NGP_ProfileActiveEntry".Translate(local.name).ToString() : local.name;
                options.Add(new FloatMenuOption(label, () =>
                {
                    if (local != PersistentStore.Profile)
                    {
                        PersistentStore.Activate(local);
                        NotifySwitchedInGame();
                    }
                }));
            }

            return options;
        }

        private static void AfterSwitch(Profile created)
        {
            if (created == null)
            {
                Messages.Message("NGP_ProfileActionFailed".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                return;
            }

            NotifySwitchedInGame();
        }

        private static void NotifySwitchedInGame()
        {
            if (Current.ProgramState == ProgramState.Playing)
            {
                Messages.Message("NGP_ProfileSwitchedInGame".Translate(PersistentStore.Profile.name), MessageTypeDefOf.NeutralEvent, historical: false);
            }
        }
    }
}
