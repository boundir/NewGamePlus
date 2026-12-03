using RimWorld;
using Verse;

namespace Boundir.NewGamePlus
{
    public static class ProductionBills
    {
        public static void OnNewBill(ref Bill __result)
        {
            if (__result == null)
            {
                return;
            }

            GeneralSettings settings = PersistentStore.General;

            if (__result is Bill_Production bill)
            {
                BillStoreModeDef storeMode = settings.BillStoreMode;
                if (storeMode != null)
                {
                    bill.SetStoreMode(storeMode);
                }

                if (bill.recipe?.workSkill != null && settings.billSkillRange != GeneralSettings.UntouchedSkillRange)
                {
                    bill.allowedSkillRange = settings.billSkillRange;
                }
            }

            __result.ingredientSearchRadius = settings.billSearchRadius;
        }
    }
}
