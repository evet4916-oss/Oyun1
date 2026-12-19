using UnityEngine;

namespace Mekanik3D
{
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        private AudioSource _musicSource;
        private AudioSource _sfxSource;
        private AudioSource _uiSource;

        private AudioClip _hoverClip;
        private AudioClip _clickClip;
        private AudioClip _toggleClip;
        private AudioClip _testClip;
        private AudioClip _musicClip;

        private float _master = 0.85f;
        private float _music = 0.50f;
        private float _sfx = 0.80f;
        private float _ui = 0.75f;
        private bool _muted = false;

        private const int SampleRate = 44100;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.loop = true;
            _musicSource.playOnAwake = false;
            _musicSource.spatialBlend = 0f;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _uiSource = gameObject.AddComponent<AudioSource>();
            _uiSource.playOnAwake = false;
            _uiSource.spatialBlend = 0f;

            BuildProceduralClips();
            ApplyVolumes();

            _musicSource.clip = _musicClip;
            _musicSource.Play();
        }

        private void BuildProceduralClips()
        {
            _hoverClip = CreateHoverTick();
            _clickClip = CreateMechanicalClick();
            _toggleClip = CreateToggleSnap();
            _testClip = CreateTestChime();
            _musicClip = CreateAmbientMechanicalLoop();
        }

        public void ApplySettings(SettingsData data)
        {
            _master = Mathf.Clamp01(data.masterVolume);
            _music = Mathf.Clamp01(data.musicVolume);
            _sfx = Mathf.Clamp01(data.sfxVolume);
            _ui = Mathf.Clamp01(data.uiVolume);
            _muted = data.muteAll;
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            float effMaster = _muted ? 0f : _master;
            AudioListener.volume = 1f;
            if (_musicSource != null) _musicSource.volume = effMaster * _music * 0.40f;
            if (_sfxSource != null) _sfxSource.volume = effMaster * _sfx;
            if (_uiSource != null) _uiSource.volume = effMaster * _ui;
        }

        public void PlayHover()
        {
            if (_muted || _uiSource == null || _hoverClip == null) return;
            _uiSource.PlayOneShot(_hoverClip, 0.45f);
        }

        public void PlayClick()
        {
            if (_muted || _uiSource == null || _clickClip == null) return;
            _uiSource.PlayOneShot(_clickClip, 0.80f);
        }

        public void PlayToggle()
        {
            if (_muted || _uiSource == null || _toggleClip == null) return;
            _uiSource.PlayOneShot(_toggleClip, 0.70f);
        }

        public void PlayTestSound()
        {
            if (_muted || _sfxSource == null || _testClip == null) return;
            _sfxSource.PlayOneShot(_testClip, 0.90f);
        }

        private AudioClip CreateHoverTick()
        {
            int length = (int)(SampleRate * 0.045f);
            float[] data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 95f);
                float tone = Mathf.Sin(2f * Mathf.PI * 1180f * t) * 0.4f
                           + Mathf.Sin(2f * Mathf.PI * 2360f * t) * 0.15f;
                data[i] = tone * env;
            }
            var clip = AudioClip.Create("UI_Hover", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateMechanicalClick()
        {
            int length = (int)(SampleRate * 0.09f);
            float[] data = new float[length];
            System.Random rng = new System.Random(101);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 58f);
                float thud = Mathf.Sin(2f * Mathf.PI * (260f - t * 900f) * t) * 0.55f;
                float snap = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 180f) * 0.35f;
                float ping = Mathf.Sin(2f * Mathf.PI * 820f * t) * Mathf.Exp(-t * 80f) * 0.25f;
                data[i] = Mathf.Clamp((thud + snap + ping) * env, -1f, 1f);
            }
            var clip = AudioClip.Create("UI_Click", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateToggleSnap()
        {
            int length = (int)(SampleRate * 0.075f);
            float[] data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 70f);
                float tone = Mathf.Sin(2f * Mathf.PI * (520f + t * 2400f) * t) * 0.45f;
                data[i] = tone * env;
            }
            var clip = AudioClip.Create("UI_Toggle", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateTestChime()
        {
            int length = (int)(SampleRate * 0.70f);
            float[] data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float env1 = Mathf.Exp(-t * 5.2f) * Mathf.Clamp01(t * 120f);
                float secondDelay = Mathf.Max(0f, t - 0.14f);
                float env2 = t > 0.14f ? Mathf.Exp(-secondDelay * 5.8f) * Mathf.Clamp01(secondDelay * 120f) : 0f;

                float chime1 = Mathf.Sin(2f * Mathf.PI * 440f * t) * 0.35f
                             + Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.18f;
                float chime2 = Mathf.Sin(2f * Mathf.PI * 660f * secondDelay) * 0.35f
                             + Mathf.Sin(2f * Mathf.PI * 990f * secondDelay) * 0.14f;

                data[i] = Mathf.Clamp(chime1 * env1 + chime2 * env2, -1f, 1f);
            }
            var clip = AudioClip.Create("SFX_TestChime", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateAmbientMechanicalLoop()
        {
            // Seamless 8-second industrial ambient drone pad
            float duration = 8.0f;
            int length = (int)(SampleRate * duration);
            float[] data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float lfo = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * (1f / duration) * t);

                // Exact integer cycles per 8s for click-free loop: 55 Hz (440 cyc), 82.5 Hz (660 cyc), 110 Hz (880 cyc)
                float bass = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.30f;
                float fifth = Mathf.Sin(2f * Mathf.PI * 82.5f * t) * 0.16f * lfo;
                float harmonic = Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.10f;
                float pulseMod = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 0.5f * t);
                float pad = Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.06f * pulseMod;

                data[i] = Mathf.Clamp((bass + fifth + harmonic + pad) * 0.65f, -1f, 1f);
            }
            var clip = AudioClip.Create("Music_AmbientDrone", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
