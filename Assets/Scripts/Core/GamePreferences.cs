using System;
using UnityEngine;

namespace AnutoTD.Core
{
    public static class GamePreferences
    {
        private const string MusicKey = "Settings.MusicVolume";
        private const string EffectsKey = "Settings.EffectsVolume";
        private const string HealthKey = "Settings.EnemyHealthBars";
        private static bool loaded;
        private static float musicVolume;
        private static float effectsVolume;
        private static bool showEnemyHealth;
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() { loaded = false; Changed = null; }

        private static void Load()
        {
            if (loaded) return;
            musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 0.3f));
            effectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsKey, 0.5f));
            showEnemyHealth = PlayerPrefs.GetInt(HealthKey, 1) != 0;
            loaded = true;
        }

        public static float MusicVolume { get { Load(); return musicVolume; } }
        public static float EffectsVolume { get { Load(); return effectsVolume; } }
        public static bool ShowEnemyHealth { get { Load(); return showEnemyHealth; } }

        public static void SetMusic(float value)
        {
            Load(); musicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MusicKey, musicVolume);
            Changed?.Invoke();
        }

        public static void SetEffects(float value)
        {
            Load(); effectsVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(EffectsKey, effectsVolume);
            Changed?.Invoke();
        }

        public static void SetEnemyHealth(bool visible)
        {
            Load(); showEnemyHealth = visible;
            PlayerPrefs.SetInt(HealthKey, visible ? 1 : 0);
            Changed?.Invoke();
        }

        public static void RestoreDefaults()
        {
            SetMusic(0.3f); SetEffects(0.5f); SetEnemyHealth(true);
        }

        public static void Save() { PlayerPrefs.Save(); }
    }
}
