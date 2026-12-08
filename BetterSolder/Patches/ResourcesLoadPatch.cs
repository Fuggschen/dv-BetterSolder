using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace BetterSolder.Patches
{
    // The game spawns bought and saved items with Resources.Load(itemPrefabName); ours are not in Resources.
    [HarmonyPatch]
    public static class ResourcesLoadPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return typeof(Resources).GetMethods()
                .Where(method => method.Name == nameof(Resources.Load)
                                 && method.ReturnType == typeof(Object)
                                 && method.GetParameters().Length == 1
                                 && method.GetParameters()[0].ParameterType == typeof(string));
        }

        private static bool Prefix(string path, ref Object? __result)
        {
            if (!ReelFactory.IsOurs(path))
            {
                return true;
            }

            __result = ReelFactory.Load(path);
            return false;
        }
    }
}
