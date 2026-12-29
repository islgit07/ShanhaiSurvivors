using UnityEngine;

namespace Shanhai
{
    /// <summary>Unity 版设置存档，对齐 Godot SettingsService 的音量与窗口选项。</summary>
    public static class UnitySettings
    {
        private const string MasterKey = "Shanhai.Settings.Master";
        private const string MusicKey = "Shanhai.Settings.Music";
        private const string EffectsKey = "Shanhai.Settings.Effects";
        private const string ResolutionKey = "Shanhai.Settings.Resolution";
        private const string WindowKey = "Shanhai.Settings.Window";

        public static float Master => PlayerPrefs.GetFloat(MasterKey, 1f);
        public static float Music => PlayerPrefs.GetFloat(MusicKey, 1f);
        public static float Effects => PlayerPrefs.GetFloat(EffectsKey, 1f);
        public static int ResolutionIndex => Mathf.Clamp(PlayerPrefs.GetInt(ResolutionKey, 0), 0, 3);
        public static int WindowMode => Mathf.Clamp(PlayerPrefs.GetInt(WindowKey, 0), 0, 2);
        public static readonly Vector2Int[] Resolutions =
        {
            new Vector2Int(1280, 720), new Vector2Int(1600, 900),
            new Vector2Int(1920, 1080), new Vector2Int(2560, 1440),
        };

        public static void SetMaster(float value) => Set(MasterKey, value);
        public static void SetMusic(float value) => Set(MusicKey, value);
        public static void SetEffects(float value) => Set(EffectsKey, value);

        public static void SetResolution(int index)
        {
            PlayerPrefs.SetInt(ResolutionKey, Mathf.Clamp(index, 0, Resolutions.Length - 1));
            PlayerPrefs.Save();
            ApplyWindow();
        }

        public static void SetWindowMode(int mode)
        {
            PlayerPrefs.SetInt(WindowKey, Mathf.Clamp(mode, 0, 2));
            PlayerPrefs.Save();
            ApplyWindow();
        }

        public static void ApplyWindow()
        {
            if (Application.isBatchMode) return;
            Vector2Int size = Resolutions[ResolutionIndex];
            FullScreenMode mode = WindowMode switch
            {
                1 => FullScreenMode.MaximizedWindow,
                2 => FullScreenMode.FullScreenWindow,
                _ => FullScreenMode.Windowed,
            };
            Screen.SetResolution(size.x, size.y, mode);
        }

        private static void Set(string key, float value)
        {
            PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
            PlayerPrefs.Save();
        }
    }
}
