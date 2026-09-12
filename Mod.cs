using System;
using System.Reflection;
using Colossal.Logging;
using Game;
using Game.Modding;
using Game.SceneFlow;
using HarmonyLib;
using SubBuildingDemolitionFix.Systems;

namespace SubBuildingDemolitionFix
{
    public class Mod : IMod
    {
        public static ILog log = LogManager.GetLogger($"{nameof(SubBuildingDemolitionFix)}.{nameof(Mod)}").SetShowsErrorsInUI(false);
        public const string HarmonyId = "rodrigmatrix.SubBuildingDemolitionFix";
        private Harmony m_Harmony;

        public void OnLoad(UpdateSystem updateSystem)
        {
            log.Info(nameof(OnLoad));

            if (GameManager.instance.modManager.TryGetExecutableAsset(this, out var asset))
            {
                log.Info($"Current mod asset at {asset.path}");
            }

            // Register ECS system in ModificationEnd phase
            updateSystem.UpdateAt<SubBuildingDemolitionSystem>(SystemUpdatePhase.ModificationEnd);

            // Apply Harmony patches
            try
            {
                m_Harmony = new Harmony(HarmonyId);
                m_Harmony.PatchAll(Assembly.GetExecutingAssembly());
                log.Info("Harmony patches applied successfully");
            }
            catch (Exception ex)
            {
                log.Error(ex, "Failed to apply Harmony patches");
            }
        }

        public void OnDispose()
        {
            log.Info(nameof(OnDispose));
            try
            {
                m_Harmony?.UnpatchAll(HarmonyId);
                m_Harmony = null;
            }
            catch (Exception ex)
            {
                log.Error(ex, "Failed to unpatch Harmony patches");
            }
        }
    }
}
