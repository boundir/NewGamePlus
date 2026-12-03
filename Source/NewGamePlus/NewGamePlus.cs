using System.Collections.Generic;
using Verse;
using RimWorld;
using UnityEngine;

namespace Boundir.NewGamePlus
{
    public class NewGamePlus : Mod
    {
        private enum SettingsTab
        {
            General,
            Storyteller,
            World,
            Pawns,
            Work,
            Policies,
            Areas,
            Storage,
            Farming,
            Bills
        }

        /// <summary>
        /// Settings reference
        /// </summary>
        public static Settings settings;

        private static SettingsTab currentTab = SettingsTab.General;

        private static int lastDrawnFrame = -1;

        /// <summary>
        /// A mandatory constructor which resolves the reference to our settings
        /// </summary>
        /// <param name="content"></param>
        public NewGamePlus(ModContentPack content) : base(content)
        {
            settings = GetSettings<Settings>();
        }

        /// <summary>
        /// GUI part of settings: a tab bar, one tab per kind of stored setup.
        /// </summary>
        /// <param name="rect">Unity Rect with the size of the settings window.</param>
        public override void DoSettingsWindowContents(Rect rect)
        {
            PersistentStore.EnsureLoaded();

            if (Time.frameCount - lastDrawnFrame > 1)
            {
                PersistentStore.Rescan();
            }

            lastDrawnFrame = Time.frameCount;

            ProfileStripUI.Draw(new Rect(rect.x, rect.y, rect.width, ProfileStripUI.Height));

            rect.yMin += ProfileStripUI.Height + 8f + 32f;
            Widgets.DrawMenuSection(rect);
            TabDrawer.DrawTabs(rect, new List<TabRecord>
            {
                new TabRecord("NGP_TabGeneral".Translate(), () => currentTab = SettingsTab.General, currentTab == SettingsTab.General),
                new TabRecord("NGP_TabStoryteller".Translate(), () => currentTab = SettingsTab.Storyteller, currentTab == SettingsTab.Storyteller),
                new TabRecord("NGP_TabWorld".Translate(), () => currentTab = SettingsTab.World, currentTab == SettingsTab.World),
                new TabRecord("NGP_TabPawns".Translate(), () => currentTab = SettingsTab.Pawns, currentTab == SettingsTab.Pawns),
                new TabRecord("NGP_TabWork".Translate(), () => currentTab = SettingsTab.Work, currentTab == SettingsTab.Work),
                new TabRecord("NGP_TabPolicies".Translate(), () => currentTab = SettingsTab.Policies, currentTab == SettingsTab.Policies),
                new TabRecord("NGP_TabAreas".Translate(), () => currentTab = SettingsTab.Areas, currentTab == SettingsTab.Areas),
                new TabRecord("NGP_TabStorage".Translate(), () => currentTab = SettingsTab.Storage, currentTab == SettingsTab.Storage),
                new TabRecord("NGP_TabFarming".Translate(), () => currentTab = SettingsTab.Farming, currentTab == SettingsTab.Farming),
                new TabRecord("NGP_TabBills".Translate(), () => currentTab = SettingsTab.Bills, currentTab == SettingsTab.Bills)
            });

            Rect inner = rect.ContractedBy(12f);
            switch (currentTab)
            {
                case SettingsTab.Storyteller:
                    StorytellerTabUI.Draw(inner);
                    break;
                case SettingsTab.World:
                    WorldTabUI.Draw(inner);
                    break;
                case SettingsTab.Pawns:
                    PawnsTabUI.Draw(inner);
                    break;
                case SettingsTab.Policies:
                    PoliciesTabUI.Draw(inner);
                    break;
                case SettingsTab.Bills:
                    BillsTabUI.Draw(inner);
                    break;
                case SettingsTab.Areas:
                    AreasTabUI.Draw(inner);
                    break;
                case SettingsTab.Storage:
                    StorageTabUI.Draw(inner);
                    break;
                case SettingsTab.Work:
                    WorkTabUI.Draw(inner);
                    break;
                case SettingsTab.Farming:
                    FarmingTabUI.Draw(inner);
                    break;
                default:
                    PersistentStore.General.DoGeneralTab(inner);
                    break;
            }
        }

        public override void WriteSettings()
        {
            base.WriteSettings();
            PersistentStore.SaveIfLoaded();
        }

        /// <summary>
        /// Override SettingsCategory to show up in the list of settings
        /// </summary>
        /// <returns></returns>
        public override string SettingsCategory()
        {
            return "NewGamePlus".Translate();
        }
    }
}
