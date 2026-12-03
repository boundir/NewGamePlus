using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Boundir.NewGamePlus
{
    public static class AreaTransfer
    {
        public static void CaptureFromGame(Game game)
        {
            Map map = Find.CurrentMap ?? game.Maps.FirstOrDefault(m => m.IsPlayerHome);
            if (map == null)
            {
                return;
            }

            Profile data = PersistentStore.Profile;
            List<AreaEntry> previous = data.areas.ToList();
            data.areas.Clear();

            foreach (Area_Allowed area in map.areaManager.AllAreas.OfType<Area_Allowed>())
            {
                // An area captured under a name already stored keeps its id, so pawn group assignments keep pointing at it.
                AreaEntry sameName = previous.Find(entry => entry.label == area.Label);
                if (sameName != null)
                {
                    previous.Remove(sameName);
                }

                data.areas.Add(new AreaEntry
                {
                    id = sameName?.id ?? data.NewAreaId(),
                    label = area.Label,
                    color = area.Color
                });
            }
        }

        public static void ImportAll(Game game)
        {
            foreach (Map map in game.Maps)
            {
                if (map.IsPlayerHome)
                {
                    CreateOn(map);
                }
            }
        }

        public static void CreateOn(Map map)
        {
            List<AreaEntry> areas = PersistentStore.Profile.areas;
            if (areas.Count == 0)
            {
                return;
            }

            int dropped = 0;
            foreach (AreaEntry entry in areas)
            {
                if (map.areaManager.GetLabeled(entry.label) != null)
                {
                    continue;
                }

                if (!map.areaManager.TryMakeNewAllowed(out Area_Allowed area))
                {
                    dropped++;
                    continue;
                }

                area.SetLabel(entry.label);
                area.SetColor(entry.color);
            }

            if (dropped > 0)
            {
                Log.Warning("[NewGamePlus] " + dropped + " stored allowed area(s) were not created on " + map
                    + ": the game allows at most 10 allowed areas per map.");
            }
        }
    }
}
