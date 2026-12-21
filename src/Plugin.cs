using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using Newtonsoft.Json;
using NuclearOption.MissionEditorScripts;
using UnityEngine;
using UnityEngine.UI;

namespace MissionPresets
{
    [Serializable]
    public class PresetStore
    {
        public string autoApply = "";
        public List<Preset> presets = new List<Preset>();
    }

    [BepInPlugin("ortiz.missionpresets", "ORTIZ Ops - MissionPresets", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Version = "1.3.0";
        internal static ManualLogSource Log;
        internal static Plugin I;
        internal static ConfigEntry<KeyboardShortcut> ToggleKey;

        internal PresetStore Store = new PresetStore();
        private string storePath;

        private void Awake()
        {
            Log = Logger;
            I = this;
            try
            {
                string oldCfg = Path.Combine(Paths.ConfigPath, "com.nikita.missionpresets.cfg");
                if (File.Exists(oldCfg) && !File.Exists(Config.ConfigFilePath + ".migrated"))
                {
                    File.Copy(oldCfg, Config.ConfigFilePath, true);
                    File.WriteAllText(Config.ConfigFilePath + ".migrated", "copied");
                    Config.Reload();
                }
            }
            catch
            {
            }
            L.BindLanguage(Config);
            Theme.Bind(Config);
            ToggleKey = L.Bind(Config, "Controls", "Управление", "Show / hide panel", "Показать/скрыть панель", new KeyboardShortcut(KeyCode.F9),
                "Toggle presets inside Customize mission", "Показать или скрыть пресеты в окне настройки миссии");
            storePath = Path.Combine(Paths.ConfigPath, "MissionPresets", "presets.json");
            Load();
            try
            {
                new Harmony("ortiz.missionpresets").PatchAll(typeof(Plugin).Assembly);
            }
            catch (Exception e)
            {
                Log.LogError("Harmony: " + e);
            }
            Log.LogInfo($"ORTIZ Ops - MissionPresets v{Version} loaded, {Store.presets.Count} presets");
        }

        internal void Load()
        {
            try
            {
                if (File.Exists(storePath))
                {
                    Store = JsonConvert.DeserializeObject<PresetStore>(File.ReadAllText(storePath)) ?? new PresetStore();
                }
            }
            catch (Exception e)
            {
                Log.LogError("Presets load failed: " + e.Message);
                Store = new PresetStore();
            }
        }

        internal void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(storePath));
                File.WriteAllText(storePath, JsonConvert.SerializeObject(Store, Formatting.Indented));
            }
            catch (Exception e)
            {
                Log.LogError("Presets save failed: " + e.Message);
            }
        }

        internal static bool ApplyToPicker(MissionPicker picker, Preset preset, out string message)
        {
            var m = picker != null ? picker.Mission : null;
            if (m == null)
            {
                message = L.T("Select a mission first", "Сначала выбери миссию");
                return false;
            }
            try
            {
                // the game starts exactly this Mission object (SinglePlayerMenu / lobby), so editing it in place is enough
                string what = preset.ApplyTo(m);
                message = L.T($"Preset \"{preset.name}\" applied to \"{m.Name}\": {what}", $"Пресет «{preset.name}» применён к «{m.Name}»: {what}");
                Log.LogInfo(message);
                return true;
            }
            catch (Exception e)
            {
                Log.LogError("Apply failed: " + e);
                message = L.T("Error: ", "Ошибка: ") + e.Message;
                return false;
            }
        }
    }

    [HarmonyPatch(typeof(CustomizeMissionMenu), "OpenCustomizeMenu")]
    internal static class CustomizeMissionMenu_Open_Patch
    {
        private static void Prefix(CustomizeMissionMenu __instance, MissionPicker ___missionsPicker)
        {
            // CloseCustomizeMenu replaces the picker's mission with a temporary copy
            // without notifying the tabs. Reopen on that copy, just like the presets.
            if (___missionsPicker != null && ___missionsPicker.Mission != null)
                __instance.SetMission(___missionsPicker.Mission);
        }

        private static void Postfix(GameObject ___holder, Button ___closeButton, MissionPicker ___missionsPicker,
            MissionSettingsTab ___parametersTab, EnvironmentTab ___environmentTab, FactionSettingsTab ___factionTab)
        {
            if (___holder == null || ___holder.GetComponent<PresetsUI>() != null) return;
            try
            {
                var ui = ___holder.AddComponent<PresetsUI>();
                ui.Bind(___missionsPicker, ___closeButton, () =>
                {
                    var m = ___missionsPicker.Mission;
                    ___parametersTab.SetMission(m);
                    ___environmentTab.SetMission(m);
                    ___factionTab.SetMission(m);
                });
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Customize mission integration: " + e);
            }
        }
    }

    /// <summary>Auto-apply the chosen preset whenever a mission is selected.</summary>
    [HarmonyPatch(typeof(MissionPicker), nameof(MissionPicker.SelectMission))]
    internal static class MissionPicker_SelectMission_Patch
    {
        private static void Postfix(MissionPicker __instance)
        {
            try
            {
                var store = Plugin.I?.Store;
                if (store == null || string.IsNullOrEmpty(store.autoApply) || __instance.Mission == null) return;
                var p = store.presets.FirstOrDefault(x => x.name == store.autoApply);
                if (p == null) return;
                Plugin.ApplyToPicker(__instance, p, out _);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Auto-apply: " + e.Message);
            }
        }
    }
}
