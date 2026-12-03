using UnityEngine;

namespace Player.Scripts.Managers
{
    /// <summary>Persistent player-facing preferences, separate from developer tuning assets.</summary>
    public static class PlayerControllerPreferences
    {
        private const string PreferencesKey = "AdvancedTPSFPSController.UserPreferences";
        private static bool _loaded;

        [System.Serializable]
        public sealed class Preferences
        {
            [Range(0.1f, 3f)] public float CameraSensitivityMultiplier = 1f;
            public bool InvertCameraY;
            public bool EnableHeadBob = true;
        }

        public static Preferences Current { get; private set; } = new();

        public static void Load()
        {
            if (_loaded)
                return;

            var json = PlayerPrefs.GetString(PreferencesKey, string.Empty);
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    Current = JsonUtility.FromJson<Preferences>(json) ?? new Preferences();
                }
                catch
                {
                    Current = new Preferences();
                }
            }

            Current.CameraSensitivityMultiplier = Mathf.Clamp(Current.CameraSensitivityMultiplier, 0.1f, 3f);
            _loaded = true;
        }

        public static void Save()
        {
            Load();
            Current.CameraSensitivityMultiplier = Mathf.Clamp(Current.CameraSensitivityMultiplier, 0.1f, 3f);
            PlayerPrefs.SetString(PreferencesKey, JsonUtility.ToJson(Current));
            PlayerPrefs.Save();
        }

        public static void Reset()
        {
            Current = new Preferences();
            _loaded = true;
            Save();
        }

        public static void SetCameraSensitivity(float multiplier)
        {
            Load();
            Current.CameraSensitivityMultiplier = Mathf.Clamp(multiplier, 0.1f, 3f);
            Save();
        }

        public static void SetInvertCameraY(bool inverted)
        {
            Load();
            Current.InvertCameraY = inverted;
            Save();
        }

        public static void SetHeadBobEnabled(bool enabled)
        {
            Load();
            Current.EnableHeadBob = enabled;
            Save();
        }
    }
}