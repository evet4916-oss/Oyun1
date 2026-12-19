using System;
using UnityEngine;

namespace Mekanik3D
{
    public enum MenuLanguage
    {
        Turkish = 0,
        English = 1
    }

    public enum ColorblindMode
    {
        Off = 0,
        Protanopia = 1,
        Deuteranopia = 2,
        Tritanopia = 3
    }

    [Serializable]
    public class SettingsData
    {
        // Audio
        public float masterVolume = 0.85f;
        public float musicVolume = 0.50f;
        public float sfxVolume = 0.80f;
        public float uiVolume = 0.75f;
        public bool muteAll = false;

        // Display & Gamma
        public float gamma = 1.00f;
        public float brightness = 1.00f;
        public float contrast = 1.00f;
        public int screenModeIndex = 0;     // 0: Fullscreen, 1: Borderless, 2: Windowed
        public int resolutionIndex = -1;    // -1 means auto-pick current/highest
        public int qualityIndex = -1;       // -1 means current QualitySettings level
        public bool vSync = true;
        public int fpsLimitIndex = 1;       // 0:30, 1:60, 2:120, 3:144, 4:Unlimited
        public bool showFps = true;
        public bool particlesEnabled = true;

        // General & Accessibility
        public int language = (int)MenuLanguage.Turkish;
        public int colorblindMode = (int)ColorblindMode.Off;
        public float uiScale = 1.00f;
        public bool showTooltips = true;

        public static readonly int[] FpsLimitValues = { 30, 60, 120, 144, -1 };

        private const string PrefsPrefix = "Mekanik3D_Pref_";

        public void ResetToDefaults()
        {
            masterVolume = 0.85f;
            musicVolume = 0.50f;
            sfxVolume = 0.80f;
            uiVolume = 0.75f;
            muteAll = false;

            gamma = 1.00f;
            brightness = 1.00f;
            contrast = 1.00f;
            screenModeIndex = 0;
            qualityIndex = Mathf.Max(0, QualitySettings.names.Length - 1);
            vSync = true;
            fpsLimitIndex = 1;
            showFps = true;
            particlesEnabled = true;

            language = (int)MenuLanguage.Turkish;
            colorblindMode = (int)ColorblindMode.Off;
            uiScale = 1.00f;
            showTooltips = true;
        }

        public void StorePreferences()
        {
            PlayerPrefs.SetFloat(PrefsPrefix + "MasterVol", masterVolume);
            PlayerPrefs.SetFloat(PrefsPrefix + "MusicVol", musicVolume);
            PlayerPrefs.SetFloat(PrefsPrefix + "SfxVol", sfxVolume);
            PlayerPrefs.SetFloat(PrefsPrefix + "UiVol", uiVolume);
            PlayerPrefs.SetInt(PrefsPrefix + "MuteAll", muteAll ? 1 : 0);

            PlayerPrefs.SetFloat(PrefsPrefix + "Gamma", gamma);
            PlayerPrefs.SetFloat(PrefsPrefix + "Brightness", brightness);
            PlayerPrefs.SetFloat(PrefsPrefix + "Contrast", contrast);
            PlayerPrefs.SetInt(PrefsPrefix + "ScreenMode", screenModeIndex);
            PlayerPrefs.SetInt(PrefsPrefix + "Quality", qualityIndex);
            PlayerPrefs.SetInt(PrefsPrefix + "VSync", vSync ? 1 : 0);
            PlayerPrefs.SetInt(PrefsPrefix + "FpsLimit", fpsLimitIndex);
            PlayerPrefs.SetInt(PrefsPrefix + "ShowFps", showFps ? 1 : 0);
            PlayerPrefs.SetInt(PrefsPrefix + "Particles", particlesEnabled ? 1 : 0);

            PlayerPrefs.SetInt(PrefsPrefix + "Language", language);
            PlayerPrefs.SetInt(PrefsPrefix + "Colorblind", colorblindMode);
            PlayerPrefs.SetFloat(PrefsPrefix + "UiScale", uiScale);
            PlayerPrefs.SetInt(PrefsPrefix + "Tooltips", showTooltips ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void LoadPreferences()
        {
            masterVolume = PlayerPrefs.GetFloat(PrefsPrefix + "MasterVol", masterVolume);
            musicVolume = PlayerPrefs.GetFloat(PrefsPrefix + "MusicVol", musicVolume);
            sfxVolume = PlayerPrefs.GetFloat(PrefsPrefix + "SfxVol", sfxVolume);
            uiVolume = PlayerPrefs.GetFloat(PrefsPrefix + "UiVol", uiVolume);
            muteAll = PlayerPrefs.GetInt(PrefsPrefix + "MuteAll", muteAll ? 1 : 0) == 1;

            gamma = Mathf.Clamp(PlayerPrefs.GetFloat(PrefsPrefix + "Gamma", gamma), 0.50f, 2.20f);
            brightness = Mathf.Clamp(PlayerPrefs.GetFloat(PrefsPrefix + "Brightness", brightness), 0.60f, 1.50f);
            contrast = Mathf.Clamp(PlayerPrefs.GetFloat(PrefsPrefix + "Contrast", contrast), 0.60f, 1.50f);
            screenModeIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefsPrefix + "ScreenMode", screenModeIndex), 0, 2);
            qualityIndex = PlayerPrefs.GetInt(PrefsPrefix + "Quality", QualitySettings.GetQualityLevel());
            vSync = PlayerPrefs.GetInt(PrefsPrefix + "VSync", vSync ? 1 : 0) == 1;
            fpsLimitIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefsPrefix + "FpsLimit", fpsLimitIndex), 0, FpsLimitValues.Length - 1);
            showFps = PlayerPrefs.GetInt(PrefsPrefix + "ShowFps", showFps ? 1 : 0) == 1;
            particlesEnabled = PlayerPrefs.GetInt(PrefsPrefix + "Particles", particlesEnabled ? 1 : 0) == 1;

            language = Mathf.Clamp(PlayerPrefs.GetInt(PrefsPrefix + "Language", language), 0, 1);
            colorblindMode = Mathf.Clamp(PlayerPrefs.GetInt(PrefsPrefix + "Colorblind", colorblindMode), 0, 3);
            uiScale = Mathf.Clamp(PlayerPrefs.GetFloat(PrefsPrefix + "UiScale", uiScale), 0.85f, 1.20f);
            showTooltips = PlayerPrefs.GetInt(PrefsPrefix + "Tooltips", showTooltips ? 1 : 0) == 1;
        }
    }
}
