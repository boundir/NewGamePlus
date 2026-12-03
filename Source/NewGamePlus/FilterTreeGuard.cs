using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Boundir.NewGamePlus
{
    public static class FilterTreeGuard
    {
        private const int ExpectedPatches = 2;

        private static readonly MethodInfo ManagerGetter = AccessTools.PropertyGetter(typeof(Find), nameof(Find.HiddenItemsManager));
        private static readonly MethodInfo HiddenMethod = AccessTools.Method(typeof(HiddenItemsManager), nameof(HiddenItemsManager.Hidden), new[] { typeof(ThingDef) });
        private static readonly MethodInfo GuardedMethod = AccessTools.Method(typeof(FilterTreeGuard), nameof(Hidden));

        private static int patched;

        public static bool CanEditFilters => Current.Game != null || patched == ExpectedPatches;

        public static bool Hidden(ThingDef def)
        {
            return Current.Game != null && Find.HiddenItemsManager.Hidden(def);
        }

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            List<CodeInstruction> list = instructions.ToList();
            string target = original.DeclaringType.Name + "." + original.Name;

            if (ManagerGetter == null || HiddenMethod == null)
            {
                Log.Error("[NewGamePlus] Could not find the hidden items lookup used by " + target + ". Stored filters can only be edited while a game is running.");
                return list;
            }

            int getters = list.Count(i => i.Calls(ManagerGetter));
            int calls = list.Count(i => i.Calls(HiddenMethod));
            if (getters != 1 || calls != 1)
            {
                Log.Error("[NewGamePlus] " + target + " matched " + getters + " hidden items getters and " + calls + " lookups, expected 1 of each. Stored filters can only be edited while a game is running.");
                return list;
            }

            foreach (CodeInstruction instruction in list)
            {
                if (instruction.Calls(ManagerGetter))
                {
                    instruction.opcode = OpCodes.Nop;
                    instruction.operand = null;
                }
                else if (instruction.Calls(HiddenMethod))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = GuardedMethod;
                }
            }

            patched++;
            return list;
        }
    }
}
