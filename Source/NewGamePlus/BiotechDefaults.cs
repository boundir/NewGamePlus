using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Boundir.NewGamePlus
{
    public class BiotechDefaults : IExposable
    {
        public XenotypeDef startingXenotype;
        public string startingCustomXenotype;

        public PregnancyApproach pregnancyApproach = PregnancyApproach.Normal;

        public AutofeedMode feedBirthParent = AutofeedMode.Childcare;
        public AutofeedMode feedParentLactating = AutofeedMode.Childcare;
        public AutofeedMode feedParent = AutofeedMode.Childcare;
        public AutofeedMode feedOtherLactating = AutofeedMode.Childcare;
        public AutofeedMode feedOther = AutofeedMode.Childcare;

        public List<ThingDef> disallowedBabyFoods = new List<ThingDef>();

        public MechWorkModeDef mechFirst;
        public MechWorkModeDef mechSecond;
        public MechWorkModeDef mechFurther;

        public bool AnyFeedingChoice => feedBirthParent != AutofeedMode.Childcare
            || feedParentLactating != AutofeedMode.Childcare
            || feedParent != AutofeedMode.Childcare
            || feedOtherLactating != AutofeedMode.Childcare
            || feedOther != AutofeedMode.Childcare;

        public AutofeedMode FeedingFor(bool isBirthParent, bool isParent, bool isLactating)
        {
            if (isBirthParent)
            {
                return feedBirthParent;
            }

            if (isParent)
            {
                return isLactating ? feedParentLactating : feedParent;
            }

            return isLactating ? feedOtherLactating : feedOther;
        }

        public void ExposeData()
        {
            Scribe_Defs.Look(ref startingXenotype, "startingXenotype");
            Scribe_Values.Look(ref startingCustomXenotype, "startingCustomXenotype");
            Scribe_Values.Look(ref pregnancyApproach, "pregnancyApproach", PregnancyApproach.Normal);
            Scribe_Values.Look(ref feedBirthParent, "feedBirthParent", AutofeedMode.Childcare);
            Scribe_Values.Look(ref feedParentLactating, "feedParentLactating", AutofeedMode.Childcare);
            Scribe_Values.Look(ref feedParent, "feedParent", AutofeedMode.Childcare);
            Scribe_Values.Look(ref feedOtherLactating, "feedOtherLactating", AutofeedMode.Childcare);
            Scribe_Values.Look(ref feedOther, "feedOther", AutofeedMode.Childcare);
            Scribe_Collections.Look(ref disallowedBabyFoods, "disallowedBabyFoods", LookMode.Def);
            Scribe_Defs.Look(ref mechFirst, "mechFirst");
            Scribe_Defs.Look(ref mechSecond, "mechSecond");
            Scribe_Defs.Look(ref mechFurther, "mechFurther");

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                disallowedBabyFoods = disallowedBabyFoods ?? new List<ThingDef>();
                disallowedBabyFoods.RemoveAll(food => food == null);
            }
        }
    }

    public static class BiotechDefaultsTransfer
    {
        private static BiotechDefaults Stored => PersistentStore.Profile.biotech;

        public static CustomXenotype CustomXenotypeNamed(string name)
        {
            if (name.NullOrEmpty())
            {
                return null;
            }

            List<CustomXenotype> customs = CharacterCardUtility.CustomXenotypesForReading;
            for (int i = 0; i < customs.Count; i++)
            {
                if (customs[i].name == name)
                {
                    return customs[i];
                }
            }

            return null;
        }

        // Only the Baseliner the game forces by default is replaced; a xenotype required by the scenario is set on the request afterwards.
        public static void AfterDefaultStartingRequest(ref PawnGenerationRequest __result)
        {
            if (!ModsConfig.BiotechActive || __result.ForcedXenotype != XenotypeDefOf.Baseliner)
            {
                return;
            }

            BiotechDefaults stored = Stored;
            CustomXenotype custom = CustomXenotypeNamed(stored.startingCustomXenotype);
            if (custom != null)
            {
                __result.ForcedXenotype = null;
                __result.ForcedCustomXenotype = custom;
            }
            else if (stored.startingXenotype != null)
            {
                __result.ForcedXenotype = stored.startingXenotype;
            }
        }

        public static void BeforePregnancyApproach(Pawn_RelationsTracker __instance, Pawn partner, Dictionary<Pawn, PregnancyApproach> ___pregnancyApproaches)
        {
            PregnancyApproach approach = Stored.pregnancyApproach;
            if (approach == PregnancyApproach.Normal || partner?.relations == null || ___pregnancyApproaches == null || ___pregnancyApproaches.ContainsKey(partner))
            {
                return;
            }

            __instance.SetPregnancyApproach(partner, approach);
        }

        public static void AfterBirth(Thing birtherThing, Thing __result)
        {
            if (!(__result is Pawn baby) || baby.Faction == null || !baby.Faction.IsPlayer)
            {
                return;
            }

            BiotechDefaults stored = Stored;

            if (stored.AnyFeedingChoice && baby.mindState != null)
            {
                Pawn mother = baby.GetMother();
                Pawn father = baby.GetFather();

                foreach (Pawn feeder in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_OfPlayerFaction)
                {
                    if (feeder == baby || !feeder.RaceProps.Humanlike || ChildcareUtility.CanSuckle(feeder, out _)
                        || feeder.IsWorkTypeDisabledByAge(WorkTypeDefOf.Childcare, out _))
                    {
                        continue;
                    }

                    AutofeedMode mode = stored.FeedingFor(
                        isBirthParent: feeder == birtherThing,
                        isParent: feeder == mother || feeder == father,
                        isLactating: feeder.health.hediffSet.HasHediff(HediffDefOf.Lactating));

                    if (mode != AutofeedMode.Childcare)
                    {
                        baby.mindState.SetAutofeeder(feeder, mode);
                    }
                }
            }

            if (baby.foodRestriction != null)
            {
                for (int i = 0; i < stored.disallowedBabyFoods.Count; i++)
                {
                    baby.foodRestriction.SetBabyFoodAllowed(stored.disallowedBabyFoods[i], allowed: false);
                }
            }
        }

        public static void AfterControlGroupCreated(Pawn_MechanitorTracker tracker, ref MechWorkModeDef ___workMode)
        {
            // The same constructor runs while a save loads; the saved mode then replaces whatever is set here.
            if (tracker == null || Scribe.mode != LoadSaveMode.Inactive)
            {
                return;
            }

            BiotechDefaults stored = Stored;
            int index = tracker.controlGroups.Count;
            MechWorkModeDef mode = index == 0 ? stored.mechFirst : index == 1 ? stored.mechSecond : stored.mechFurther;
            if (mode != null)
            {
                ___workMode = mode;
            }
        }
    }
}
