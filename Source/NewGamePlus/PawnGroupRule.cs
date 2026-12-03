using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Boundir.NewGamePlus
{
    public class StoredPolicyRef : IExposable
    {
        public int id = -1;
        public string label;

        public bool IsSet => id >= 0;

        public void Set(Policy policy)
        {
            id = policy.id;
            label = policy.label;
        }

        public void Clear()
        {
            id = -1;
            label = null;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref id, "id", -1);
            Scribe_Values.Look(ref label, "label");
        }
    }

    public class PawnGroupRule : IExposable
    {
        public const int SelfTendOn = 1;
        public const int SelfTendOff = 2;

        public PawnGroup group;

        public StoredPolicyRef apparel = new StoredPolicyRef();
        public StoredPolicyRef food = new StoredPolicyRef();
        public StoredPolicyRef drugs = new StoredPolicyRef();
        public StoredPolicyRef reading = new StoredPolicyRef();

        public int areaId;

        public bool medicineSet;
        public ThingDef medicine;
        public int medicineCount;

        // Null when the row has no schedule of its own.
        public List<TimeAssignmentDef> schedule;

        public bool threatSet;
        public HostilityResponseMode threat = HostilityResponseMode.Flee;

        // 0 when the row has nothing of its own.
        public int selfTend;

        public bool IsEmpty => !apparel.IsSet && !food.IsSet && !drugs.IsSet && !reading.IsSet && areaId == 0 && !medicineSet
            && schedule == null && !threatSet && selfTend == 0;

        public void ExposeData()
        {
            Scribe_Values.Look(ref group, "group");
            Scribe_Deep.Look(ref apparel, "apparel");
            Scribe_Deep.Look(ref food, "food");
            Scribe_Deep.Look(ref drugs, "drugs");
            Scribe_Deep.Look(ref reading, "reading");
            Scribe_Values.Look(ref areaId, "areaId", 0);
            Scribe_Values.Look(ref medicineSet, "medicineSet", false);
            Scribe_Defs.Look(ref medicine, "medicine");
            Scribe_Values.Look(ref medicineCount, "medicineCount", 0);
            Scribe_Collections.Look(ref schedule, "schedule", LookMode.Def);
            Scribe_Values.Look(ref threatSet, "threatSet", false);
            Scribe_Values.Look(ref threat, "threat", HostilityResponseMode.Flee);
            Scribe_Values.Look(ref selfTend, "selfTend", 0);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                apparel = apparel ?? new StoredPolicyRef();
                food = food ?? new StoredPolicyRef();
                drugs = drugs ?? new StoredPolicyRef();
                reading = reading ?? new StoredPolicyRef();

                if (medicine == null)
                {
                    medicineSet = false;
                }

                schedule = Schedules.Sanitized(schedule);
            }
        }
    }
}
