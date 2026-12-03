using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Boundir.NewGamePlus
{
    public class WorkTableEntry : IExposable
    {
        public WorkTypeDef workType;

        public int withPassion = WorkTables.Unset;
        public int withoutPassion = WorkTables.Unset;

        public int skillAtLeast;

        public bool IsEmpty => withPassion == WorkTables.Unset && withoutPassion == WorkTables.Unset && skillAtLeast == 0;

        public void ExposeData()
        {
            Scribe_Defs.Look(ref workType, "workType");
            Scribe_Values.Look(ref withPassion, "withPassion", WorkTables.Unset);
            Scribe_Values.Look(ref withoutPassion, "withoutPassion", WorkTables.Unset);
            Scribe_Values.Look(ref skillAtLeast, "skillAtLeast", 0);
        }
    }

    public class WorkTable : IExposable
    {
        public PawnGroup group;

        public List<WorkTableEntry> entries = new List<WorkTableEntry>();

        public WorkTableEntry EntryFor(WorkTypeDef workType, bool create = false)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].workType == workType)
                {
                    return entries[i];
                }
            }

            if (!create)
            {
                return null;
            }

            WorkTableEntry entry = new WorkTableEntry { workType = workType };
            entries.Add(entry);
            return entry;
        }

        public void Prune()
        {
            entries.RemoveAll(e => e == null || e.workType == null || e.IsEmpty);
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref group, "group");
            Scribe_Collections.Look(ref entries, "entries", LookMode.Deep);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                entries = entries ?? new List<WorkTableEntry>();
                Prune();
            }
        }
    }

    public static class WorkTables
    {
        public const int Unset = -2;
        public const int Untouched = -1;
        public const int Off = 0;
        public const int Lowest = 4;

        private const int GameInitialActiveWorks = 6;
        private const int GameInitialPriority = 3;

        public static readonly PawnGroup[] Groups = { PawnGroup.Child, PawnGroup.Slave, PawnGroup.Guest };

        public static bool AppliesTo(PawnGroup group)
        {
            return group == PawnGroup.AdultColonist || Array.IndexOf(Groups, group) >= 0;
        }

        public static bool IsSkilled(WorkTypeDef workType)
        {
            return workType.relevantSkills.Count > 0;
        }

        public static WorkTable TableFor(Profile data, PawnGroup? group, bool create = false)
        {
            if (group == null || group == PawnGroup.AdultColonist)
            {
                return data.workEveryone;
            }

            for (int i = 0; i < data.workGroups.Count; i++)
            {
                if (data.workGroups[i].group == group.Value)
                {
                    return data.workGroups[i];
                }
            }

            if (!create)
            {
                return null;
            }

            WorkTable table = new WorkTable { group = group.Value };
            data.workGroups.Add(table);
            return table;
        }

        private static bool Any(Profile data)
        {
            if (data.brawlersDoNotHunt || data.workEveryone.entries.Count > 0)
            {
                return true;
            }

            for (int i = 0; i < data.workGroups.Count; i++)
            {
                if (data.workGroups[i].entries.Count > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool CanWork(Pawn pawn)
        {
            return pawn != null && !pawn.Dead && pawn.RaceProps.Humanlike && pawn.workSettings != null && pawn.workSettings.EverWork;
        }

        private static bool HasPassionOrSkill(Pawn pawn, WorkTypeDef workType, int skillAtLeast)
        {
            if (pawn.skills == null)
            {
                return false;
            }

            List<SkillDef> skills = workType.relevantSkills;
            for (int i = 0; i < skills.Count; i++)
            {
                SkillRecord skill = pawn.skills.GetSkill(skills[i]);
                if (skill == null || skill.TotallyDisabled)
                {
                    continue;
                }

                if (skill.passion != Passion.None || (skillAtLeast > 0 && skill.Level >= skillAtLeast))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// What the tables say for this pawn and work type: Untouched, Off, or a priority.
        /// </summary>
        public static int Resolve(Profile data, Pawn pawn, PawnGroup group, WorkTypeDef workType)
        {
            if (data.brawlersDoNotHunt && workType == WorkTypeDefOf.Hunting
                && pawn.story?.traits != null && pawn.story.traits.HasTrait(TraitDefOf.Brawler))
            {
                return Off;
            }

            WorkTableEntry everyone = data.workEveryone.EntryFor(workType);
            WorkTableEntry own = group == PawnGroup.AdultColonist ? null : TableFor(data, group)?.EntryFor(workType);
            if (everyone == null && own == null)
            {
                return Untouched;
            }

            bool first = true;
            if (IsSkilled(workType))
            {
                int skillAtLeast = own != null && own.skillAtLeast > 0 ? own.skillAtLeast : everyone?.skillAtLeast ?? 0;
                first = HasPassionOrSkill(pawn, workType, skillAtLeast);
            }

            int value = own == null ? Unset : first ? own.withPassion : own.withoutPassion;
            if (value == Unset && everyone != null)
            {
                value = first ? everyone.withPassion : everyone.withoutPassion;
            }

            return value == Unset ? Untouched : value;
        }

        // With manual priorities off the game only knows on and off.
        private static bool Has(Pawn pawn, WorkTypeDef workType, int value)
        {
            int current = pawn.workSettings.GetPriority(workType);
            return Find.PlaySettings.useWorkPriorities ? current == value : (current > 0) == (value > 0);
        }

        // With manual priorities off the number is still stored, so it shows once they are turned on.
        private static void Set(Pawn pawn, WorkTypeDef workType, int value)
        {
            if (!Find.PlaySettings.useWorkPriorities || pawn.workSettings.GetPriority(workType) != value)
            {
                pawn.workSettings.SetPriority(workType, value);
            }
        }

        // Mirrors Pawn_WorkSettings.EnableAndInitialize: the basics, plus the six kinds of work the pawn is best at.
        private static HashSet<WorkTypeDef> WorkTheGameWouldTurnOn(Pawn pawn)
        {
            HashSet<WorkTypeDef> on = new HashSet<WorkTypeDef>();
            foreach (WorkTypeDef workType in DefDatabase<WorkTypeDef>.AllDefs
                .Where(w => !w.alwaysStartActive && !pawn.WorkTypeIsDisabled(w))
                .OrderByDescending(w => pawn.skills?.AverageOfRelevantSkillsFor(w) ?? 1f)
                .Take(GameInitialActiveWorks))
            {
                on.Add(workType);
            }

            foreach (WorkTypeDef workType in DefDatabase<WorkTypeDef>.AllDefs)
            {
                if (workType.alwaysStartActive)
                {
                    on.Add(workType);
                }
            }

            return on;
        }

        public static void Transition(Pawn pawn, PawnGroup? previous, PawnGroup? next)
        {
            Profile data = PersistentStore.Profile;
            if (next == null || !AppliesTo(next.Value) || !CanWork(pawn) || !Any(data))
            {
                return;
            }

            List<WorkTypeDef> workTypes = DefDatabase<WorkTypeDef>.AllDefsListForReading;

            // A pawn that just joined: the game has set its work a moment ago and nothing was chosen by hand.
            if (previous == null)
            {
                for (int i = 0; i < workTypes.Count; i++)
                {
                    WorkTypeDef workType = workTypes[i];
                    if (pawn.WorkTypeIsDisabled(workType))
                    {
                        continue;
                    }

                    int value = Resolve(data, pawn, next.Value, workType);
                    if (value != Untouched)
                    {
                        Set(pawn, workType, value);
                    }
                }

                return;
            }

            if (!AppliesTo(previous.Value))
            {
                return;
            }

            HashSet<WorkTypeDef> gameWouldTurnOn = null;
            for (int i = 0; i < workTypes.Count; i++)
            {
                WorkTypeDef workType = workTypes[i];
                if (pawn.WorkTypeIsDisabled(workType))
                {
                    continue;
                }

                int from = Resolve(data, pawn, previous.Value, workType);
                if (from == Untouched || !Has(pawn, workType, from))
                {
                    continue;
                }

                int to = Resolve(data, pawn, next.Value, workType);
                if (to == Untouched)
                {
                    gameWouldTurnOn = gameWouldTurnOn ?? WorkTheGameWouldTurnOn(pawn);
                    to = gameWouldTurnOn.Contains(workType) ? GameInitialPriority : Off;
                }

                Set(pawn, workType, to);
            }
        }

        // Harmony entry points: Pawn.Notify_DisabledWorkTypesChanged.

        public static void BeforeDisabledWorkChanged(Pawn __instance, List<WorkTypeDef> ___cachedDisabledWorkTypes, out List<WorkTypeDef> __state)
        {
            __state = null;
            if (___cachedDisabledWorkTypes == null || ___cachedDisabledWorkTypes.Count == 0
                || Current.ProgramState != ProgramState.Playing || PawnAssignments.Resurrecting
                || !CanWork(__instance) || !Any(PersistentStore.Profile))
            {
                return;
            }

            __state = new List<WorkTypeDef>(___cachedDisabledWorkTypes);
        }

        public static void AfterDisabledWorkChanged(Pawn __instance, List<WorkTypeDef> __state)
        {
            if (__state == null)
            {
                return;
            }

            try
            {
                PawnGroup? group = PawnGroups.Of(__instance);
                if (group == null || !AppliesTo(group.Value) || !CanWork(__instance))
                {
                    return;
                }

                Profile data = PersistentStore.Profile;
                for (int i = 0; i < __state.Count; i++)
                {
                    WorkTypeDef workType = __state[i];
                    if (__instance.WorkTypeIsDisabled(workType))
                    {
                        continue;
                    }

                    int value = Resolve(data, __instance, group.Value, workType);
                    if (value != Untouched)
                    {
                        Set(__instance, workType, value);
                    }
                }
            }
            catch (Exception e)
            {
                Log.ErrorOnce("[NewGamePlus] Could not apply the work table to work that became available to " + __instance + ": " + e, 71394208);
            }
        }
    }
}
