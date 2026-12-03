using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Boundir.NewGamePlus
{
    public static class PawnAssignments
    {
        public const int FollowEveryone = 0;
        public const int Unrestricted = -1;

        private static readonly PawnGroup[] ApparelGroups = { PawnGroup.Child, PawnGroup.Slave };
        private static readonly PawnGroup[] FoodGroups = { PawnGroup.Child, PawnGroup.Slave, PawnGroup.Guest, PawnGroup.Prisoner };
        private static readonly PawnGroup[] ColonistGroups = { PawnGroup.Child, PawnGroup.Slave, PawnGroup.Guest };

        public static readonly PolicyKind<ApparelPolicy> Apparel = new PolicyKind<ApparelPolicy>
        {
            headerKey = "NGP_ColumnApparel",
            groups = ApparelGroups,
            store = data => data.apparel,
            reference = rule => rule.apparel,
            gamePolicies = game => game.outfitDatabase.AllOutfits,
            starting = game => game.outfitDatabase.DefaultOutfit(),
            has = pawn => pawn.outfits != null,
            get = pawn => pawn.outfits.CurrentApparelPolicy,
            set = (pawn, policy) => pawn.outfits.CurrentApparelPolicy = policy
        };

        public static readonly PolicyKind<FoodPolicy> Food = new PolicyKind<FoodPolicy>
        {
            headerKey = "NGP_ColumnFood",
            groups = FoodGroups,
            store = data => data.food,
            reference = rule => rule.food,
            gamePolicies = game => game.foodRestrictionDatabase.AllFoodRestrictions,
            starting = game => game.foodRestrictionDatabase.DefaultFoodRestriction(),
            has = pawn => pawn.foodRestriction != null,
            get = pawn => pawn.foodRestriction.CurrentFoodPolicy,
            set = (pawn, policy) => pawn.foodRestriction.CurrentFoodPolicy = policy
        };

        public static readonly PolicyKind<DrugPolicy> Drugs = new PolicyKind<DrugPolicy>
        {
            headerKey = "NGP_ColumnDrugs",
            groups = ColonistGroups,
            store = data => data.drugs,
            reference = rule => rule.drugs,
            gamePolicies = game => game.drugPolicyDatabase.AllPolicies,
            starting = game => game.drugPolicyDatabase.DefaultDrugPolicy(),
            has = pawn => pawn.drugs != null,
            get = pawn => pawn.drugs.CurrentPolicy,
            set = (pawn, policy) => pawn.drugs.CurrentPolicy = policy
        };

        public static readonly PolicyKind<ReadingPolicy> Reading = new PolicyKind<ReadingPolicy>
        {
            headerKey = "NGP_ColumnReading",
            groups = ColonistGroups,
            store = data => data.reading,
            reference = rule => rule.reading,
            gamePolicies = game => game.readingPolicyDatabase.AllReadingPolicies,
            starting = game => game.readingPolicyDatabase.DefaultReadingPolicy(),
            has = pawn => pawn.reading != null,
            get = pawn => pawn.reading.CurrentPolicy,
            set = (pawn, policy) => pawn.reading.CurrentPolicy = policy
        };

        public static readonly IPolicyKind[] PolicyKinds = { Apparel, Food, Drugs, Reading };

        private static readonly AccessTools.FieldRef<Pawn_PlayerSettings, Dictionary<Map, Area>> AllowedAreas = FindAllowedAreas();

        private static int resurrecting;

        public static bool Resurrecting => resurrecting > 0;

        private static AccessTools.FieldRef<Pawn_PlayerSettings, Dictionary<Map, Area>> FindAllowedAreas()
        {
            try
            {
                return AccessTools.FieldRefAccess<Pawn_PlayerSettings, Dictionary<Map, Area>>("allowedAreas");
            }
            catch (Exception e)
            {
                Log.Error("[NewGamePlus] Could not reach the per-map allowed areas of pawns. Area assignment only works on the map a pawn stands on. " + e.Message);
                return null;
            }
        }

        public static bool AreaAppliesTo(PawnGroup group)
        {
            return group != PawnGroup.Prisoner;
        }

        public static bool MedicineAppliesTo(PawnGroup group)
        {
            return group == PawnGroup.AdultColonist || Array.IndexOf(ColonistGroups, group) >= 0;
        }

        public static void Join(Pawn pawn)
        {
            if (Current.Game == null || resurrecting > 0)
            {
                return;
            }

            Transition(pawn, null, PawnGroups.Of(pawn));
        }

        public static void Transition(Pawn pawn, PawnGroup? previous, PawnGroup? next)
        {
            if (pawn == null || pawn.Dead || previous == next || Current.Game == null)
            {
                return;
            }

            try
            {
                if (PersistentStore.Profile.AnyPawnRule)
                {
                    for (int i = 0; i < PolicyKinds.Length; i++)
                    {
                        PolicyKinds[i].Transition(pawn, previous, next);
                    }

                    TransitionArea(pawn, previous, next);
                    TransitionMedicine(pawn, previous, next);
                }

                PawnSettings.Transition(pawn, previous, next);
                WorkTables.Transition(pawn, previous, next);
            }
            catch (Exception e)
            {
                Log.ErrorOnce("[NewGamePlus] Could not apply the pawn group assignments to " + pawn + ": " + e, 71394207);
            }
        }

        public static string AreaLabel(PawnGroup? group)
        {
            if (group == null || !AreaAppliesTo(group.Value))
            {
                return null;
            }

            Profile data = PersistentStore.Profile;
            PawnGroupRule rule = data.RuleFor(group.Value);
            if (rule != null)
            {
                if (rule.areaId == Unrestricted)
                {
                    return null;
                }

                AreaEntry own = data.AreaById(rule.areaId);
                if (own != null)
                {
                    return own.label;
                }
            }

            return data.AreaById(data.everyone.areaId)?.label;
        }

        private static Area GetArea(Pawn pawn, Map map)
        {
            if (AllowedAreas != null)
            {
                AllowedAreas(pawn.playerSettings).TryGetValue(map, out Area area);
                return area;
            }

            return pawn.MapHeld == map ? pawn.playerSettings.AreaRestrictionInPawnCurrentMap : null;
        }

        private static void SetArea(Pawn pawn, Map map, Area area)
        {
            if (pawn.MapHeld == map)
            {
                pawn.playerSettings.AreaRestrictionInPawnCurrentMap = area;
            }
            else if (AllowedAreas != null)
            {
                Dictionary<Map, Area> areas = AllowedAreas(pawn.playerSettings);
                if (area == null)
                {
                    areas.Remove(map);
                }
                else
                {
                    areas[map] = area;
                }
            }
        }

        private static void TransitionArea(Pawn pawn, PawnGroup? previous, PawnGroup? next)
        {
            if (pawn.playerSettings == null || !pawn.playerSettings.SupportsAllowedAreas)
            {
                return;
            }

            string from = AreaLabel(previous);
            string to = AreaLabel(next);
            if (from == to)
            {
                return;
            }

            List<Map> maps = Find.Maps;
            for (int i = 0; i < maps.Count; i++)
            {
                Map map = maps[i];
                if (!map.IsPlayerHome)
                {
                    continue;
                }

                Area fromArea = from != null ? map.areaManager.GetLabeled(from) : null;
                Area toArea = to != null ? map.areaManager.GetLabeled(to) : null;
                if (fromArea != toArea && GetArea(pawn, map) == fromArea)
                {
                    SetArea(pawn, map, toArea);
                }
            }
        }

        private static bool TryMedicine(PawnGroup? group, out ThingDef thing, out int count)
        {
            thing = null;
            count = 0;
            if (group == null || !MedicineAppliesTo(group.Value))
            {
                return false;
            }

            Profile data = PersistentStore.Profile;
            PawnGroupRule rule = data.RuleFor(group.Value);
            if (rule == null || !rule.medicineSet)
            {
                rule = data.everyone;
            }

            if (!rule.medicineSet || rule.medicine == null)
            {
                return false;
            }

            thing = rule.medicine;
            count = rule.medicineCount;
            return true;
        }

        private static void TransitionMedicine(Pawn pawn, PawnGroup? previous, PawnGroup? next)
        {
            Pawn_InventoryStockTracker stock = pawn.inventoryStock;
            if (stock == null || !TryMedicine(next, out ThingDef toThing, out int toCount))
            {
                return;
            }

            InventoryStockGroupDef group = InventoryStockGroupDefOf.Medicine;
            if (!group.thingDefs.Contains(toThing))
            {
                return;
            }

            if (!TryMedicine(previous, out ThingDef fromThing, out int fromCount))
            {
                fromThing = group.DefaultThingDef;
                fromCount = group.min;
            }

            if (stock.GetDesiredThingForGroup(group) == fromThing && stock.GetDesiredCountForGroup(group) == fromCount)
            {
                stock.SetThingForGroup(group, toThing);
                stock.SetCountForGroup(group, Math.Max(group.min, Math.Min(group.max, toCount)));
            }
        }

        public static void OnColonyMap(Map map)
        {
            if (map == null || !map.IsPlayerHome)
            {
                return;
            }

            try
            {
                AreaTransfer.CreateOn(map);
                AutoSlaughterDefaults.ApplyTo(map);

                if (!PersistentStore.Profile.AnyPawnRule)
                {
                    return;
                }

                foreach (Pawn pawn in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_OfPlayerFaction)
                {
                    if (pawn.playerSettings == null || !pawn.playerSettings.SupportsAllowedAreas)
                    {
                        continue;
                    }

                    string label = AreaLabel(PawnGroups.Of(pawn));
                    Area area = label != null ? map.areaManager.GetLabeled(label) : null;
                    if (area != null && GetArea(pawn, map) == null)
                    {
                        SetArea(pawn, map, area);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error("[NewGamePlus] Could not set up the stored areas on " + map + ": " + e);
            }
        }

        public static void SyncAfterPolicyEdit()
        {
            for (int i = 0; i < PolicyKinds.Length; i++)
            {
                PolicyKinds[i].SyncAfterEdit();
            }
        }

        // Harmony entry points.

        public static void Settled(Map map)
        {
            OnColonyMap(map);
        }

        public static void BeforeGuestStatus(Pawn ___pawn, out PawnGroup? __state)
        {
            __state = PawnGroups.Of(___pawn);
        }

        public static void AfterGuestStatus(Pawn ___pawn, PawnGroup? __state)
        {
            Transition(___pawn, __state, PawnGroups.Of(___pawn));
        }

        public static void BeforeLifeStage(int ___cachedLifeStageIndex, out int __state)
        {
            __state = ___cachedLifeStageIndex;
        }

        public static void AfterLifeStage(Pawn ___pawn, int ___cachedLifeStageIndex, int __state)
        {
            if (__state < 0 || __state == ___cachedLifeStageIndex || !___pawn.RaceProps.Humanlike)
            {
                return;
            }

            List<LifeStageAge> ages = ___pawn.RaceProps.lifeStageAges;
            if (__state >= ages.Count || ___cachedLifeStageIndex >= ages.Count)
            {
                return;
            }

            if (ages[__state].def.developmentalStage.Juvenile()
                && !ages[___cachedLifeStageIndex].def.developmentalStage.Juvenile()
                && PawnGroups.Of(___pawn) == PawnGroup.AdultColonist)
            {
                Transition(___pawn, PawnGroup.Child, PawnGroup.AdultColonist);
            }
        }

        public static void BeforeTurn(Pawn ___pawn, out PawnGroup? __state)
        {
            __state = PawnGroups.Of(___pawn, beforeTurning: true);
        }

        public static void AfterTurn(Pawn ___pawn, PawnGroup? __state)
        {
            Transition(___pawn, __state, PawnGroups.Of(___pawn));
        }

        public static void BeforeLodgerSignal(QuestPart_ExtraFaction __instance, Signal signal, out Pawn __state)
        {
            __state = null;
            if (signal.tag == __instance.inSignalRemovePawn
                && signal.args.TryGetArg("SUBJECT", out Pawn subject)
                && PawnGroups.Of(subject) == PawnGroup.Guest)
            {
                __state = subject;
            }
        }

        public static void AfterLodgerSignal(Pawn __state)
        {
            if (__state != null)
            {
                Transition(__state, PawnGroup.Guest, PawnGroups.Of(__state));
            }
        }

        public static void BeforeResurrect()
        {
            resurrecting++;
        }

        public static void AfterResurrect()
        {
            resurrecting--;
        }
    }
}
