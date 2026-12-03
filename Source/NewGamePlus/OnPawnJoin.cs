using RimWorld;
using Verse;

namespace Boundir.NewGamePlus
{
    public static class OnPawnJoin
    {
        // Harmony postfix on StoryWatcher_PopAdaptation.Notify_PawnEvent.
        public static void HostilityResponse(Pawn p, PopAdaptationEvent ev)
        {
            // The game also raises this event when a pawn is resurrected; a returning pawn keeps what it had.
            if (ev != PopAdaptationEvent.GainedColonist || PawnAssignments.Resurrecting)
            {
                return;
            }

            PawnAssignments.Join(p);
        }
    }
}
