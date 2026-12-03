using System;
using System.Linq;
using RimWorld;
using Verse;

namespace Boundir.NewGamePlus
{
    public class NewGamePlusGameComponent : GameComponent
    {
        private readonly Game game;

        private string profileId;

        public NewGamePlusGameComponent(Game game)
        {
            this.game = game;
        }

        public static void Remember(Profile profile)
        {
            NewGamePlusGameComponent component = Current.Game?.GetComponent<NewGamePlusGameComponent>();
            if (component != null)
            {
                component.profileId = profile.id;
            }
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(ref profileId, "profileId");
        }

        public override void LoadedGame()
        {
            try
            {
                profileId = PersistentStore.OnGameLoaded(profileId);
            }
            catch (Exception e)
            {
                Log.Error("[NewGamePlus] Failed to switch to the profile of the loaded game: " + e);
            }
        }

        public override void StartedNewGame()
        {
            try
            {
                profileId = PersistentStore.Profile.id;

                PolicyTransfer.ImportAll(game);
                AreaTransfer.ImportAll(game);

                foreach (Pawn pawn in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_OfPlayerFaction.ToList())
                {
                    PawnAssignments.Join(pawn);
                }
            }
            catch (Exception e)
            {
                Log.Error("[NewGamePlus] Failed to apply stored policies and areas to the new game: " + e);
            }
        }
    }

    public class NewGamePlusMapComponent : MapComponent
    {
        public NewGamePlusMapComponent(Map map) : base(map)
        {
        }

        public override void MapGenerated()
        {
            PawnAssignments.OnColonyMap(map);
        }
    }
}
