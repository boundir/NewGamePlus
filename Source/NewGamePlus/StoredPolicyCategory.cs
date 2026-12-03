using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Boundir.NewGamePlus
{
    public class StoredPolicyCategory<T> : IExposable where T : Policy
    {
        public List<T> policies = new List<T>();

        public List<int> allowAllIds = new List<int>();

        public bool Active => policies.Count > 0;

        public bool IsOpen(T policy)
        {
            return allowAllIds.Contains(policy.id);
        }

        public void SetOpen(T policy, bool open)
        {
            if (!open)
            {
                allowAllIds.Remove(policy.id);
            }
            else if (!allowAllIds.Contains(policy.id))
            {
                allowAllIds.Add(policy.id);
            }
        }

        public Rect DrawOpenToggle(Rect contentRect, T selected)
        {
            if (selected == null)
            {
                return contentRect;
            }

            bool open = IsOpen(selected);
            bool wasOpen = open;
            Utils.OpenFilterToggle(new Rect(contentRect.x, contentRect.y, 110f, 24f), ref open);
            if (open != wasOpen)
            {
                SetOpen(selected, open);
            }

            contentRect.yMin += 28f;
            return contentRect;
        }

        public void PruneOpenIds()
        {
            allowAllIds.RemoveAll(id => !policies.Any(p => p.id == id));
        }

        public int NextId()
        {
            return policies.Any() ? policies.Max(p => p.id) + 1 : 1;
        }

        public T Default()
        {
            return policies.Count > 0 ? policies[0] : null;
        }

        public void SetDefault(T policy)
        {
            int index = policies.IndexOf(policy);
            if (index > 0)
            {
                T previousDefault = policies[0];
                policies[0] = policy;
                policies[index] = previousDefault;
            }
        }

        public AcceptanceReport TryDelete(T policy)
        {
            if (policies.Count <= 1)
            {
                return new AcceptanceReport("NGP_CannotDeleteLastPolicy".Translate());
            }

            if (Default() == policy)
            {
                return new AcceptanceReport("NGP_CannotDeleteDefaultPolicy".Translate());
            }

            policies.Remove(policy);
            return AcceptanceReport.WasAccepted;
        }

        public void Clear()
        {
            policies.Clear();
            allowAllIds.Clear();
        }

        public void ExposeData()
        {
            Scribe_Collections.Look(ref policies, "policies", LookMode.Deep);
            Scribe_Collections.Look(ref allowAllIds, "allowAllIds", LookMode.Value);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (policies == null)
                {
                    policies = new List<T>();
                }

                if (allowAllIds == null)
                {
                    allowAllIds = new List<int>();
                }

                if (policies.RemoveAll(p => p == null) > 0)
                {
                    PersistentStore.NotifyPrunedOnLoad();
                }
            }
        }
    }
}
