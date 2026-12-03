using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Boundir.NewGamePlus
{
    public interface IPolicyKind
    {
        string HeaderKey { get; }

        bool AppliesTo(PawnGroup group);

        /// <summary>Label of the stored starting policy, or null when the kind is untouched.</summary>
        string StartingLabel { get; }

        /// <summary>Label of the stored policy this rule points at, or null when it follows everyone.</summary>
        string OverrideLabel(PawnGroupRule rule);

        List<FloatMenuOption> Options(PawnGroup group);

        void Transition(Pawn pawn, PawnGroup? previous, PawnGroup? next);

        void SyncAfterEdit();

        void ResolveAfterCapture();
    }

    public class PolicyKind<T> : IPolicyKind where T : Policy
    {
        public string headerKey;
        public PawnGroup[] groups;
        public Func<Profile, StoredPolicyCategory<T>> store;
        public Func<PawnGroupRule, StoredPolicyRef> reference;
        public Func<Game, List<T>> gamePolicies;
        public Func<Game, T> starting;
        public Func<Pawn, bool> has;
        public Func<Pawn, T> get;
        public Action<Pawn, T> set;

        public string HeaderKey => headerKey;

        public string StartingLabel => store(PersistentStore.Profile).Default()?.label;

        public bool AppliesTo(PawnGroup group)
        {
            return Array.IndexOf(groups, group) >= 0;
        }

        private T Stored(PawnGroupRule rule)
        {
            if (rule == null)
            {
                return null;
            }

            StoredPolicyRef policyRef = reference(rule);
            if (!policyRef.IsSet)
            {
                return null;
            }

            List<T> policies = store(PersistentStore.Profile).policies;
            for (int i = 0; i < policies.Count; i++)
            {
                if (policies[i].id == policyRef.id)
                {
                    return policies[i];
                }
            }

            return null;
        }

        public string OverrideLabel(PawnGroupRule rule)
        {
            return Stored(rule)?.label;
        }

        public List<FloatMenuOption> Options(PawnGroup group)
        {
            Profile data = PersistentStore.Profile;
            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption("NGP_SameAsEveryone".Translate(), () => reference(data.RuleFor(group, create: true)).Clear())
            };

            List<T> policies = store(data).policies;
            if (policies.Count == 0)
            {
                options.Add(new FloatMenuOption("NGP_NoStoredPolicies".Translate(), null));
            }

            foreach (T policy in policies)
            {
                T local = policy;
                options.Add(new FloatMenuOption(local.label, () => reference(data.RuleFor(group, create: true)).Set(local)));
            }

            return options;
        }

        private T Target(Game game, PawnGroup? group)
        {
            if (group != null && AppliesTo(group.Value))
            {
                T stored = Stored(PersistentStore.Profile.RuleFor(group.Value));
                if (stored != null)
                {
                    List<T> policies = gamePolicies(game);
                    for (int i = 0; i < policies.Count; i++)
                    {
                        if (policies[i].label == stored.label)
                        {
                            return policies[i];
                        }
                    }
                }
            }

            return starting(game);
        }

        public void Transition(Pawn pawn, PawnGroup? previous, PawnGroup? next)
        {
            if (!has(pawn))
            {
                return;
            }

            Game game = Current.Game;
            T from = Target(game, previous);
            T to = Target(game, next);
            if (to == null || from == to)
            {
                return;
            }

            if (get(pawn) == from)
            {
                set(pawn, to);
            }
        }

        private void ForEachRef(Action<StoredPolicyRef> action)
        {
            foreach (PawnGroupRule rule in PersistentStore.Profile.pawnGroups)
            {
                StoredPolicyRef policyRef = reference(rule);
                if (policyRef.IsSet)
                {
                    action(policyRef);
                }
            }
        }

        public void SyncAfterEdit()
        {
            List<T> policies = store(PersistentStore.Profile).policies;
            ForEachRef(delegate (StoredPolicyRef policyRef)
            {
                T policy = policies.Find(p => p.id == policyRef.id);
                if (policy != null)
                {
                    policyRef.label = policy.label;
                }
                else
                {
                    policyRef.Clear();
                }
            });
        }

        public void ResolveAfterCapture()
        {
            List<T> policies = store(PersistentStore.Profile).policies;
            ForEachRef(delegate (StoredPolicyRef policyRef)
            {
                T policy = policies.Find(p => p.label == policyRef.label);
                if (policy != null)
                {
                    policyRef.id = policy.id;
                }
                else
                {
                    policyRef.Clear();
                }
            });
        }
    }
}
