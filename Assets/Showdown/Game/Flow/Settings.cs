using UnityEngine;

namespace Showdown.Game
{
    /// <summary>Kalıcı oyuncu ayarları.</summary>
    public static class Settings
    {
        public static float Music { get => Get("music", 0.35f); set => Set("music", value); }
        public static float Effects { get => Get("effects", 0.8f); set => Set("effects", value); }
        public static float Camera { get => Get("camera", 1f); set => Set("camera", value); }
        /// <summary>0 normal, 1 hızlı, 2 çok hızlı.</summary>
        public static int BotSpeed { get => PlayerPrefs.GetInt("showdown.botspeed", 0); set => PlayerPrefs.SetInt("showdown.botspeed", value); }

        public static float BotTimeScale => BotSpeed == 0 ? 1f : BotSpeed == 1 ? 1.7f : 3f;

        static float Get(string key, float fallback) => PlayerPrefs.GetFloat("showdown." + key, fallback);
        static void Set(string key, float value) => PlayerPrefs.SetFloat("showdown." + key, value);
    }
}
