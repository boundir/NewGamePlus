using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Boundir.NewGamePlus
{
    public static class Schedules
    {
        public const int Hours = 24;

        private static readonly List<TimeAssignmentDef> untouched = new List<TimeAssignmentDef>();

        private static TraitDef nightOwl;
        private static bool nightOwlResolved;

        private static AccessTools.FieldRef<List<TimeAssignmentDef>> gameClipboard;
        private static bool gameClipboardResolved;

        /// <summary>
        /// The schedule the game gives a pawn. Not to be changed by the caller.
        /// </summary>
        public static List<TimeAssignmentDef> Untouched
        {
            get
            {
                if (untouched.Count == 0)
                {
                    // Mirrors the Pawn_TimetableTracker constructor.
                    for (int hour = 0; hour < Hours; hour++)
                    {
                        untouched.Add(hour > 5 && hour <= 21 ? TimeAssignmentDefOf.Anything : TimeAssignmentDefOf.Sleep);
                    }
                }

                return untouched;
            }
        }

        public static TraitDef NightOwl
        {
            get
            {
                if (!nightOwlResolved)
                {
                    nightOwlResolved = true;
                    nightOwl = DefDatabase<TraitDef>.GetNamedSilentFail("NightOwl");
                }

                return nightOwl;
            }
        }

        public static bool IsNightOwl(Pawn pawn)
        {
            TraitDef trait = NightOwl;
            return trait != null && pawn.story?.traits != null && pawn.story.traits.HasTrait(trait);
        }

        public static List<TimeAssignmentDef> Sanitized(List<TimeAssignmentDef> schedule)
        {
            if (schedule == null || schedule.Count != Hours)
            {
                return null;
            }

            for (int hour = 0; hour < Hours; hour++)
            {
                if (schedule[hour] == null)
                {
                    schedule[hour] = TimeAssignmentDefOf.Anything;
                }
            }

            return schedule;
        }

        public static bool Same(List<TimeAssignmentDef> a, List<TimeAssignmentDef> b)
        {
            if (a == null || b == null || a.Count != b.Count)
            {
                return false;
            }

            for (int hour = 0; hour < a.Count; hour++)
            {
                if (a[hour] != b[hour])
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// What the copy button of the game's Schedule tab last copied, or null.
        /// </summary>
        public static List<TimeAssignmentDef> CopiedInGame()
        {
            if (!gameClipboardResolved)
            {
                gameClipboardResolved = true;
                try
                {
                    gameClipboard = AccessTools.StaticFieldRefAccess<List<TimeAssignmentDef>>(AccessTools.Field(typeof(PawnColumnWorker_CopyPasteTimetable), "clipboard"));
                }
                catch (Exception e)
                {
                    Log.Warning("[NewGamePlus] Could not reach the schedule copied in the game's Schedule tab. \"Paste copied schedule\" is disabled. " + e.Message);
                }
            }

            if (gameClipboard == null)
            {
                return null;
            }

            List<TimeAssignmentDef> copied = gameClipboard();
            return copied != null && copied.Count == Hours ? copied : null;
        }
    }

    /// <summary>
    /// The schedule, threat response and self-tend a pawn group gets.
    /// </summary>
    public static class PawnSettings
    {
        public static bool AppliesTo(PawnGroup group)
        {
            return PawnAssignments.MedicineAppliesTo(group);
        }

        private static bool Applies(PawnGroup? group)
        {
            return group != null && AppliesTo(group.Value);
        }

        /// <summary>
        /// Null when the pawn gets the game's untouched schedule.
        /// </summary>
        public static List<TimeAssignmentDef> ScheduleFor(Pawn pawn, PawnGroup group)
        {
            Profile data = PersistentStore.Profile;
            if (data.nightOwlSchedule != null && Schedules.IsNightOwl(pawn))
            {
                return data.nightOwlSchedule;
            }

            return data.RuleFor(group)?.schedule ?? data.everyone.schedule;
        }

        public static HostilityResponseMode ThreatFor(PawnGroup group)
        {
            Profile data = PersistentStore.Profile;
            PawnGroupRule rule = data.RuleFor(group);
            return rule != null && rule.threatSet ? rule.threat : data.general.threatResponseMode;
        }

        public static bool SelfTendFor(PawnGroup group)
        {
            Profile data = PersistentStore.Profile;
            PawnGroupRule rule = data.RuleFor(group);
            int value = rule != null && rule.selfTend != 0 ? rule.selfTend : data.everyone.selfTend;
            return value == PawnGroupRule.SelfTendOn;
        }

        public static void Transition(Pawn pawn, PawnGroup? previous, PawnGroup? next)
        {
            if (!Applies(next) || !pawn.RaceProps.Humanlike)
            {
                return;
            }

            bool had = Applies(previous);

            if (pawn.timetable != null)
            {
                List<TimeAssignmentDef> from = (had ? ScheduleFor(pawn, previous.Value) : null) ?? Schedules.Untouched;
                List<TimeAssignmentDef> to = ScheduleFor(pawn, next.Value) ?? Schedules.Untouched;
                List<TimeAssignmentDef> times = pawn.timetable.times;
                if (!Schedules.Same(from, to) && Schedules.Same(times, from))
                {
                    for (int hour = 0; hour < Schedules.Hours; hour++)
                    {
                        times[hour] = to[hour];
                    }
                }
            }

            Pawn_PlayerSettings settings = pawn.playerSettings;
            if (settings == null)
            {
                return;
            }

            HostilityResponseMode fromThreat = had ? ThreatFor(previous.Value) : HostilityResponseMode.Flee;
            HostilityResponseMode toThreat = ThreatFor(next.Value);
            if (fromThreat != toThreat && settings.hostilityResponse == fromThreat
                && !(toThreat == HostilityResponseMode.Attack && pawn.WorkTagIsDisabled(WorkTags.Violent)))
            {
                settings.hostilityResponse = toThreat;
            }

            bool fromTend = had && SelfTendFor(previous.Value);
            bool toTend = SelfTendFor(next.Value);
            if (fromTend != toTend && settings.selfTend == fromTend && !(toTend && pawn.WorkTypeIsDisabled(WorkTypeDefOf.Doctor)))
            {
                settings.selfTend = toTend;
            }
        }
    }
}
