using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Boundir.NewGamePlus
{
    /// <summary>
    /// A named, complete set of everything stored except the bills. One file per profile.
    /// </summary>
    public class Profile : IExposable
    {
        public string id;

        /// <summary>
        /// The file name without its extension. Not written inside the file.
        /// </summary>
        public string name;

        public GeneralSettings general = new GeneralSettings();

        public StorytellerPreset storytellerPreset = new StorytellerPreset();

        public List<AreaEntry> areas = new List<AreaEntry>();

        public StoredPolicyCategory<ApparelPolicy> apparel = new StoredPolicyCategory<ApparelPolicy>();
        public StoredPolicyCategory<FoodPolicy> food = new StoredPolicyCategory<FoodPolicy>();
        public StoredPolicyCategory<DrugPolicy> drugs = new StoredPolicyCategory<DrugPolicy>();
        public StoredPolicyCategory<ReadingPolicy> reading = new StoredPolicyCategory<ReadingPolicy>();

        public List<FactionRewardOverride> factionRewards = new List<FactionRewardOverride>();

        public StoredWorldSettings world = new StoredWorldSettings();

        public BiotechDefaults biotech = new BiotechDefaults();

        public PawnGroupRule everyone = new PawnGroupRule();

        public List<PawnGroupRule> pawnGroups = new List<PawnGroupRule>();

        public List<StoredStorageSettings> storage = new List<StoredStorageSettings>();

        // Null when night owls get the schedule of their pawn group.
        public List<TimeAssignmentDef> nightOwlSchedule;

        public WorkTable workEveryone = new WorkTable();

        public List<WorkTable> workGroups = new List<WorkTable>();

        public bool brawlersDoNotHunt;

        public StoredFarming farming = new StoredFarming();

        public bool AnyZoneStorage
        {
            get
            {
                for (int i = 0; i < storage.Count; i++)
                {
                    if (storage[i].IsZone)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public StoredStorageSettings StorageFor(StorageSettingsPreset zone)
        {
            string name = zone.ToString();
            for (int i = 0; i < storage.Count; i++)
            {
                if (storage[i].building == null && storage[i].zone == name)
                {
                    return storage[i];
                }
            }

            return null;
        }

        public bool AnyPawnRule => pawnGroups.Count > 0 || !everyone.IsEmpty;

        public PawnGroupRule RuleFor(PawnGroup group, bool create = false)
        {
            for (int i = 0; i < pawnGroups.Count; i++)
            {
                if (pawnGroups[i].group == group)
                {
                    return pawnGroups[i];
                }
            }

            if (!create)
            {
                return null;
            }

            PawnGroupRule rule = new PawnGroupRule { group = group };
            pawnGroups.Add(rule);
            return rule;
        }

        public AreaEntry AreaById(int id)
        {
            if (id <= 0)
            {
                return null;
            }

            for (int i = 0; i < areas.Count; i++)
            {
                if (areas[i].id == id)
                {
                    return areas[i];
                }
            }

            return null;
        }

        public int NewAreaId()
        {
            int highest = 0;
            for (int i = 0; i < areas.Count; i++)
            {
                if (areas[i].id > highest)
                {
                    highest = areas[i].id;
                }
            }

            return highest + 1;
        }

        public StoredStorageSettings StorageFor(ThingDef building)
        {
            for (int i = 0; i < storage.Count; i++)
            {
                if (storage[i].building == building)
                {
                    return storage[i];
                }
            }

            return null;
        }

        public FactionRewardOverride FactionRewardFor(FactionDef faction)
        {
            for (int i = 0; i < factionRewards.Count; i++)
            {
                if (factionRewards[i].faction == faction)
                {
                    return factionRewards[i];
                }
            }

            return null;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref id, "id");
            Scribe_Deep.Look(ref general, "general");
            Scribe_Deep.Look(ref storytellerPreset, "storytellerPreset");
            Scribe_Collections.Look(ref areas, "areas", LookMode.Deep);
            Scribe_Deep.Look(ref apparel, "apparel");
            Scribe_Deep.Look(ref food, "food");
            Scribe_Deep.Look(ref drugs, "drugs");
            Scribe_Deep.Look(ref reading, "reading");
            Scribe_Collections.Look(ref factionRewards, "factionRewards", LookMode.Deep);
            Scribe_Collections.Look(ref storage, "storage", LookMode.Deep);
            Scribe_Deep.Look(ref everyone, "everyone");
            Scribe_Deep.Look(ref world, "world");
            Scribe_Deep.Look(ref biotech, "biotech");
            Scribe_Collections.Look(ref pawnGroups, "pawnGroups", LookMode.Deep);
            Scribe_Collections.Look(ref nightOwlSchedule, "nightOwlSchedule", LookMode.Def);
            Scribe_Deep.Look(ref workEveryone, "workEveryone");
            Scribe_Collections.Look(ref workGroups, "workGroups", LookMode.Deep);
            Scribe_Values.Look(ref brawlersDoNotHunt, "brawlersDoNotHunt", false);
            Scribe_Deep.Look(ref farming, "farming");

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                general = general ?? new GeneralSettings();
                storytellerPreset = storytellerPreset ?? new StorytellerPreset();

                areas = areas ?? new List<AreaEntry>();
                if (areas.RemoveAll(a => a == null || a.label.NullOrEmpty()) > 0)
                {
                    PersistentStore.NotifyPrunedOnLoad();
                }

                foreach (AreaEntry area in areas)
                {
                    if (area.id <= 0)
                    {
                        area.id = NewAreaId();
                    }
                }

                world = world ?? new StoredWorldSettings();
                biotech = biotech ?? new BiotechDefaults();
                everyone = everyone ?? new PawnGroupRule();
                pawnGroups = pawnGroups ?? new List<PawnGroupRule>();
                pawnGroups.RemoveAll(rule => rule == null || rule.IsEmpty);

                apparel = apparel ?? new StoredPolicyCategory<ApparelPolicy>();
                food = food ?? new StoredPolicyCategory<FoodPolicy>();
                drugs = drugs ?? new StoredPolicyCategory<DrugPolicy>();
                reading = reading ?? new StoredPolicyCategory<ReadingPolicy>();

                factionRewards = factionRewards ?? new List<FactionRewardOverride>();
                if (factionRewards.RemoveAll(o => o == null || o.faction == null) > 0)
                {
                    PersistentStore.NotifyPrunedOnLoad();
                }

                storage = storage ?? new List<StoredStorageSettings>();
                if (storage.RemoveAll(s => s == null || (s.building == null && !s.IsZone)) > 0)
                {
                    PersistentStore.NotifyPrunedOnLoad();
                }

                nightOwlSchedule = Schedules.Sanitized(nightOwlSchedule);
                workEveryone = workEveryone ?? new WorkTable();
                workGroups = workGroups ?? new List<WorkTable>();
                workGroups.RemoveAll(table => table == null || table.entries.Count == 0);
                farming = farming ?? new StoredFarming();
            }
        }
    }
}
