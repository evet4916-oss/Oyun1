using UnityEngine;

namespace Mekanik3D
{
    [RequireComponent(typeof(Camera))]
    [ExecuteAlways]
    public class GammaCameraEffect : MonoBehaviour
    {
        public static GammaCameraEffect Instance { get; private set; }

        [Range(0.50f, 2.20f)] public float gamma = 1.00f;
        [Range(0.60f, 1.50f)] public float brightness = 1.00f;
        [Range(0.60f, 1.50f)] public float contrast = 1.00f;
        public ColorblindMode colorblindMode = ColorblindMode.Off;

        private Material _material;
        private static readonly int GammaProp = Shader.PropertyToID("_Gamma");
        private static readonly int BrightnessProp = Shader.PropertyToID("_Brightness");
        private static readonly int ContrastProp = Shader.PropertyToID("_Contrast");
        private static readonly int ColorblindProp = Shader.PropertyToID("_ColorblindMode");

        private void OnEnable()
        {
            Instance = this;
            EnsureMaterial();
        }

        private void OnDisable()
        {
            if (_material != null)
            {
                if (Application.isPlaying)
                    Destroy(_material);
                else
                    DestroyImmediate(_material);
                _material = null;
            }
        }

        private void EnsureMaterial()
        {
            if (_material != null) return;
            Shader shader = Shader.Find("Hidden/Mekanik3D/GammaColorFilter");
            if (shader == null)
                shader = Resources.Load<Shader>("Shaders/GammaColorFilter");
            if (shader != null && shader.isSupported)
            {
                _material = new Material(shader);
                _material.hideFlags = HideFlags.HideAndDontSave;
            }
        }

        public void ApplySettings(SettingsData data)
        {
            gamma = Mathf.Clamp(data.gamma, 0.50f, 2.20f);
            brightness = Mathf.Clamp(data.brightness, 0.60f, 1.50f);
            contrast = Mathf.Clamp(data.contrast, 0.60f, 1.50f);
            colorblindMode = (ColorblindMode)Mathf.Clamp(data.colorblindMode, 0, 3);
        }

        private void OnRenderImage(RenderTexture src, RenderTexture dest)
        {
            EnsureMaterial();
            if (_material == null)
            {
                Graphics.Blit(src, dest);
                return;
            }

            _material.SetFloat(GammaProp, gamma);
            _material.SetFloat(BrightnessProp, brightness);
            _material.SetFloat(ContrastProp, contrast);
            _material.SetFloat(ColorblindProp, (float)(int)colorblindMode);
            Graphics.Blit(src, dest, _material);
        }
    }
}
