using System.Reflection;
using HarmonyLib;
using UnityModManagerNet;

namespace BetterSolder
{
    public static class Main
    {
        private static UnityModManager.ModEntry Instance { get; set; } = null!;

        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            Instance = modEntry;
            new Harmony(modEntry.Info.Id).PatchAll(Assembly.GetExecutingAssembly());
            Log("Loaded");
            return true;
        }

        public static void Log(string message) => Instance.Logger.Log(message);

        public static void Error(string message) => Instance.Logger.Error(message);
    }
}
