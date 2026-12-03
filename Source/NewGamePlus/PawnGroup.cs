using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Boundir.NewGamePlus
{
    public enum PawnGroup : byte
    {
        AdultColonist,
        Child,
        Slave,
        Guest,
        Prisoner,
        Ghoul,
        Animal,
        Mech
    }

    public static class PawnGroups
    {
        public static readonly PawnGroup[] Overridable =
        {
            PawnGroup.Child,
            PawnGroup.Slave,
            PawnGroup.Guest,
            PawnGroup.Prisoner,
            PawnGroup.Ghoul,
            PawnGroup.Animal,
            PawnGroup.Mech
        };

        public static IEnumerable<PawnGroup> OverridableInThisGame()
        {
            foreach (PawnGroup group in Overridable)
            {
                if (Exists(group))
                {
                    yield return group;
                }
            }
        }

        public static bool Exists(PawnGroup group)
        {
            switch (group)
            {
                case PawnGroup.Child:
                case PawnGroup.Mech:
                    return ModsConfig.BiotechActive;
                case PawnGroup.Slave:
                    return ModsConfig.IdeologyActive;
                case PawnGroup.Ghoul:
                    return ModsConfig.AnomalyActive;
                default:
                    return true;
            }
        }

        public static string LabelKey(PawnGroup group)
        {
            return "NGP_PawnGroup_" + group;
        }

        /// <param name="beforeTurning">Classify a pawn that is turning into a mutant as what it was before.</param>
        public static PawnGroup? Of(Pawn pawn, bool beforeTurning = false)
        {
            if (pawn == null || pawn.Dead)
            {
                return null;
            }

            if (pawn.IsPrisonerOfColony)
            {
                return PawnGroup.Prisoner;
            }

            if (pawn.Faction == null || !pawn.Faction.IsPlayer)
            {
                return null;
            }

            if (!beforeTurning && pawn.IsSubhuman)
            {
                return PawnGroup.Ghoul;
            }

            if (pawn.RaceProps.IsMechanoid)
            {
                return ModsConfig.BiotechActive ? PawnGroup.Mech : (PawnGroup?)null;
            }

            if (pawn.RaceProps.Animal)
            {
                return PawnGroup.Animal;
            }

            if (!pawn.RaceProps.Humanlike)
            {
                return null;
            }

            if (pawn.IsSlave)
            {
                return PawnGroup.Slave;
            }

            if (pawn.IsQuestLodger())
            {
                return PawnGroup.Guest;
            }

            return pawn.ageTracker.Adult ? PawnGroup.AdultColonist : PawnGroup.Child;
        }
    }
}
