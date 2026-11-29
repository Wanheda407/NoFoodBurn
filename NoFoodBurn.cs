using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace NoFoodBurn
{
    [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    public class NoFoodBurnPlugin : BaseUnityPlugin
    {
        public const string PluginGUID = "com.wanheda.nofoodburn";
        public const string PluginName = "No Food Burn";
        public const string PluginVersion = "1.2.0";

        public static NoFoodBurnPlugin Instance { get; private set; }

        // Station Anti-Burn Toggles
        public ConfigEntry<bool> EnableWoodenStation { get; private set; }
        public ConfigEntry<bool> EnableIronStation { get; private set; }
        public ConfigEntry<bool> EnableStoneOven { get; private set; }
        public ConfigEntry<bool> EnableModdedStations { get; private set; }

        // Sound Notification Settings
        public ConfigEntry<bool> EnableSoundNotification { get; private set; }
        public ConfigEntry<int> SoundMaxPlayCount { get; private set; }
        public ConfigEntry<float> SoundRepeatInterval { get; private set; }
        public ConfigEntry<string> SoundPrefabName { get; private set; }

        private readonly Harmony harmony = new Harmony(PluginGUID);

        private void Awake()
        {
            Instance = this;

            // --- Anti-Burn Config Section ---
            EnableWoodenStation = Config.Bind("Stations", "WoodenCookingStation", true, "Enable anti-burn for the standard wooden cooking station.");
            EnableIronStation = Config.Bind("Stations", "IronCookingStation", true, "Enable anti-burn for the upgraded iron hanging cooking station.");
            EnableStoneOven = Config.Bind("Stations", "StoneOven", true, "Enable anti-burn for the stone oven.");
            EnableModdedStations = Config.Bind("Stations", "ModdedStations", true, "Enable anti-burn for any custom cooking stations added by other mods.");

            // --- Sound Notification Config Section ---
            EnableSoundNotification = Config.Bind("AudioNotification", "EnableNotification", true, "Play a sound when food finishes cooking.");
            SoundMaxPlayCount = Config.Bind("AudioNotification", "MaxPlayCount", 3, "How many times the sound will play per finished item.");
            SoundRepeatInterval = Config.Bind("AudioNotification", "RepeatInterval", 5.0f, "Delay in seconds between repeated sound notifications.");
            SoundPrefabName = Config.Bind("AudioNotification", "SoundPrefab", "sfx_firework_explode", "Name of the built-in Valheim sound effect to play (e.g., sfx_firework_explode, sfx_gui_craftitem, sfx_coins_placed).");

            harmony.PatchAll();
            Logger.LogInfo($"{PluginName} v{PluginVersion} loaded successfully!");
        }

        internal static void LogWarning(string message)
        {
            if (Instance != null)
            {
                Instance.Logger.LogWarning(message);
            }
        }
    }

    [HarmonyPatch(typeof(CookingStation), "Awake")]
    public static class CookingStation_Awake_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(CookingStation __instance)
        {
            if (__instance == null) return;

            string prefabName = __instance.gameObject.name.ToLower();
            bool enableAntiBurn;

            if (prefabName.Contains("cookingstation_iron") || prefabName.Contains("hanging"))
            {
                enableAntiBurn = NoFoodBurnPlugin.Instance.EnableIronStation.Value;
            }
            else if (prefabName.Contains("cookingstation"))
            {
                enableAntiBurn = NoFoodBurnPlugin.Instance.EnableWoodenStation.Value;
            }
            else if (prefabName.Contains("oven"))
            {
                enableAntiBurn = NoFoodBurnPlugin.Instance.EnableStoneOven.Value;
            }
            else
            {
                enableAntiBurn = NoFoodBurnPlugin.Instance.EnableModdedStations.Value;
            }

            if (enableAntiBurn)
            {
                __instance.m_canOvercookItems = false;
            }

            // Always attach the listener; it checks the config itself, so the notification can also be toggled on while the game is running.
            if (__instance.gameObject.GetComponent<CookingNotifier>() == null)
            {
                __instance.gameObject.AddComponent<CookingNotifier>();
            }
        }
    }

    public class CookingNotifier : MonoBehaviour
    {
        // CookingStation.GetSlot(int slot, out string itemName, out float cookedTime, out Status status, out bool cheated).
        // The Status enum is not accessible from outside assembly_valheim, so the state is read through the station's own accessor and compared by name.
        private const string DoneStatusName = "Done";
        private const int FallbackSlotCount = 8;
        private const float CheckIntervalSeconds = 0.25f;

        private readonly Dictionary<int, Coroutine> _activeRoutines = new Dictionary<int, Coroutine>();
        private readonly Dictionary<int, string> _notifiedItem = new Dictionary<int, string>();

        private CookingStation _station;
        private float _nextCheckTime;

        private AudioSource _audioSource;

        private static MethodInfo _getSlotMethod;
        private static bool _lookupFailureLogged;
        private static AudioClip _cachedClip;
        private static bool _clipLookupDone;

        private void Awake()
        {
            _station = GetComponent<CookingStation>();
        }

        private void Update()
        {
            if (_station == null) return;

            NoFoodBurnPlugin plugin = NoFoodBurnPlugin.Instance;
            if (plugin == null || !plugin.EnableSoundNotification.Value)
            {
                StopAllNotifiers();
                return;
            }

            if (Time.time < _nextCheckTime) return;
            _nextCheckTime = Time.time + CheckIntervalSeconds;

            CheckSlots();
        }

        private void CheckSlots()
        {
            if (_getSlotMethod == null)
            {
                _getSlotMethod = AccessTools.Method(typeof(CookingStation), "GetSlot");
                if (_getSlotMethod == null)
                {
                    LogLookupFailureOnce("Could not find CookingStation.GetSlot, so cooking notifications are disabled.");
                    return;
                }
            }

            // m_slots holds the visual slot transforms, so it doubles as the slot count.
            int slotCount = _station.m_slots != null && _station.m_slots.Length > 0
                ? _station.m_slots.Length
                : FallbackSlotCount;

            object[] args = new object[5];

            for (int slot = 0; slot < slotCount; slot++)
            {
                args[0] = slot;
                args[1] = null;
                args[2] = 0f;
                args[3] = null;
                args[4] = null;

                try
                {
                    _getSlotMethod.Invoke(_station, args);
                }
                catch (Exception ex)
                {
                    LogLookupFailureOnce($"Reading the cooking station slot state failed: {ex.Message}");
                    return;
                }

                string itemName = args[1] as string;
                object status = args[3];

                bool isDone = !string.IsNullOrEmpty(itemName) && status != null && status.ToString() == DoneStatusName;
                RecordSlotState(slot, itemName, isDone);
            }
        }

        private void RecordSlotState(int slotIndex, string itemName, bool isDone)
        {
            if (isDone)
            {
                // Slots report "done" on every check while the food sits there, so only notify when the slot first becomes done or holds a different finished item.
                if (!_notifiedItem.TryGetValue(slotIndex, out var notifiedItem) || notifiedItem != itemName)
                {
                    _notifiedItem[slotIndex] = itemName;
                    StartNotifierForSlot(slotIndex);
                }
            }
            else if (_notifiedItem.Remove(slotIndex))
            {
                StopNotifierForSlot(slotIndex);
            }
        }

        private void StartNotifierForSlot(int slotIndex)
        {
            StopNotifierForSlot(slotIndex);
            _activeRoutines[slotIndex] = StartCoroutine(PlayNotificationRoutine(slotIndex));
        }

        private void StopNotifierForSlot(int slotIndex)
        {
            if (_activeRoutines.TryGetValue(slotIndex, out var routine) && routine != null)
            {
                StopCoroutine(routine);
            }
            _activeRoutines.Remove(slotIndex);
        }

        private void StopAllNotifiers()
        {
            if (_activeRoutines.Count == 0)
            {
                return;
            }

            foreach (var routine in _activeRoutines.Values)
            {
                if (routine != null)
                {
                    StopCoroutine(routine);
                }
            }

            _activeRoutines.Clear();
            _notifiedItem.Clear();
        }

        private IEnumerator PlayNotificationRoutine(int slotIndex)
        {
            int maxPlays = Mathf.Max(1, NoFoodBurnPlugin.Instance.SoundMaxPlayCount.Value);
            float interval = Mathf.Max(0.2f, NoFoodBurnPlugin.Instance.SoundRepeatInterval.Value);
            AudioClip clip = GetNotificationClip();

            if (clip == null)
            {
                _activeRoutines.Remove(slotIndex);
                yield break;
            }

            for (int play = 0; play < maxPlays; play++)
            {
                PlayClip(clip);

                // Realtime so the delay between plays still runs while the game is paused.
                yield return new WaitForSecondsRealtime(interval);
            }

            _activeRoutines.Remove(slotIndex);
        }

        private void PlayClip(AudioClip clip)
        {
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.playOnAwake = false;
                _audioSource.loop = false;
                _audioSource.spatialBlend = 0f;
            }

            _audioSource.PlayOneShot(clip, 1f);
        }

        /// <summary>
        /// Resolves the AudioClip of the configured sound prefab.
        /// The vanilla sound prefabs are networked objects whose ZSFX/AudioSource sit on child objects, so instantiating one plays nothing.
        /// The clip is taken from the prefab and played on a local AudioSource instead.
        /// </summary>
        private static AudioClip GetNotificationClip()
        {
            if (_clipLookupDone) return _cachedClip;

            NoFoodBurnPlugin plugin = NoFoodBurnPlugin.Instance;
            if (plugin == null || ZNetScene.instance == null) return null;

            _clipLookupDone = true;

            string prefabName = plugin.SoundPrefabName.Value;
            GameObject prefab = ZNetScene.instance.GetPrefab(prefabName);

            if (prefab == null)
            {
                NoFoodBurnPlugin.LogWarning($"Sound prefab '{prefabName}' does not exist, so the cooking notification stays silent. Set a valid name in AudioNotification.SoundPrefab (e.g. sfx_gui_craftitem).");
                return null;
            }

            ZSFX zsfx = prefab.GetComponentInChildren<ZSFX>(true);
            if (zsfx != null && zsfx.m_audioClips != null)
            {
                foreach (AudioClip clip in zsfx.m_audioClips)
                {
                    if (clip != null)
                    {
                        _cachedClip = clip;
                        break;
                    }
                }
            }

            if (_cachedClip == null)
            {
                AudioSource prefabSource = prefab.GetComponentInChildren<AudioSource>(true);
                if (prefabSource != null)
                {
                    _cachedClip = prefabSource.clip;
                }
            }

            if (_cachedClip == null)
            {
                NoFoodBurnPlugin.LogWarning($"Sound prefab '{prefabName}' has no audio clip assigned, so the cooking notification stays silent.");
            }

            return _cachedClip;
        }

        private static void LogLookupFailureOnce(string message)
        {
            if (_lookupFailureLogged) return;

            _lookupFailureLogged = true;
            NoFoodBurnPlugin.LogWarning(message);
        }
    }
}
