using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Boundir.NewGamePlus
{
    public class Dialog_ManageStoredApparelPolicies : Dialog_ManageApparelPolicies
    {
        private static StoredPolicyCategory<ApparelPolicy> Store => PersistentStore.Profile.apparel;

        public Dialog_ManageStoredApparelPolicies(ApparelPolicy policy) : base(policy)
        {
        }

        protected override ApparelPolicy CreateNewPolicy()
        {
            int id = Store.NextId();
            ApparelPolicy policy = PolicyTransfer.MakeFreshApparelPolicy(id, "ApparelPolicy".Translate() + " " + id);
            Store.policies.Add(policy);
            Store.SetOpen(policy, open: true);
            return policy;
        }

        protected override void DoContentsRect(Rect rect)
        {
            base.DoContentsRect(Store.DrawOpenToggle(rect, SelectedPolicy));
        }

        protected override ApparelPolicy GetDefaultPolicy()
        {
            return Store.Default();
        }

        protected override void SetDefaultPolicy(ApparelPolicy policy)
        {
            Store.SetDefault(policy);
        }

        protected override AcceptanceReport TryDeletePolicy(ApparelPolicy policy)
        {
            return Store.TryDelete(policy);
        }

        protected override List<ApparelPolicy> GetPolicies()
        {
            return Store.policies;
        }

        public override void PostClose()
        {
            base.PostClose();
            PolicyTransfer.AfterStoredApparelEdit();
        }
    }
}
