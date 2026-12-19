using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Mekanik3D
{
    public class MainMenuController : MonoBehaviour
    {
        private enum SettingsTab { Audio, Video, General }

        private string _gameSceneName = "";
        private SettingsData _settings = new SettingsData();
        private SettingsTab _currentTab = SettingsTab.Audio;

        private Camera _mainCam;
        private ProceduralGearScene _gearScene;
        private GammaCameraEffect _gammaEffect;
        private Font _uiFont;

        private Canvas _canvas;
        private CanvasScaler _scaler;

        // Top-level panels
        private GameObject _mainMenuPanel;
        private GameObject _settingsOverlay;
        private GameObject _pauseOverlay;
        private GameObject _gameplayHud;

        // Settings tab contents
        private GameObject _tabAudioContent;
        private GameObject _tabVideoContent;
        private GameObject _tabGeneralContent;
        private Image _tabAudioBg, _tabVideoBg, _tabGeneralBg;
        private Text _tabAudioTxt, _tabVideoTxt, _tabGeneralTxt;

        // HUD elements
        private Text _fpsText;
        private Text _hudStatusText;
        private Text _hudHintText;
        private Text _tooltipText;
        private float _fpsTimer;
        private int _fpsFrames;
        private bool _inGameplay;
        private bool _isPaused;

        // Localized text registry
        private readonly Dictionary<string, Text> _locTexts = new Dictionary<string, Text>();

        // Resolution list (deduplicated)
        private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();

        // Dynamic widget refresh callbacks
        private readonly List<Action> _refreshWidgets = new List<Action>();

        // Palette
        private static readonly Color ColAmber = new Color(0.96f, 0.65f, 0.14f, 1f);
        private static readonly Color ColAmberSoft = new Color(0.96f, 0.65f, 0.14f, 0.22f);
        private static readonly Color ColPanelDark = new Color(0.055f, 0.070f, 0.100f, 0.90f);
        private static readonly Color ColRowBg = new Color(0.10f, 0.125f, 0.175f, 0.72f);
        private static readonly Color ColBorder = new Color(0.42f, 0.50f, 0.62f, 0.35f);
        private static readonly Color ColTextMain = new Color(0.95f, 0.96f, 0.98f, 1f);
        private static readonly Color ColTextMuted = new Color(0.68f, 0.73f, 0.80f, 1f);
        private static readonly Color ColBtnIdle = new Color(0.11f, 0.14f, 0.19f, 0.86f);
        private static readonly Color ColBtnHover = new Color(0.19f, 0.24f, 0.32f, 0.96f);

        private string _statusMessage = "";
        private float _statusMsgTimer = 0f;

        public void ConfigureAndBuild(string sceneToLoadOnStart)
        {
            _gameSceneName = sceneToLoadOnStart ?? "";
            _uiFont = GetSafeFont();
            BuildResolutionList();

            // Load preferences
            _settings.LoadPreferences();
            LocalizationManager.CurrentLanguage = (MenuLanguage)_settings.language;

            // Camera + Gamma Effect
            _mainCam = Camera.main;
            if (_mainCam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                _mainCam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }
            _gammaEffect = _mainCam.GetComponent<GammaCameraEffect>();
            if (_gammaEffect == null)
                _gammaEffect = _mainCam.gameObject.AddComponent<GammaCameraEffect>();

            // Sound engine
            if (SoundManager.Instance == null)
            {
                GameObject smObj = new GameObject("SoundManager");
                smObj.transform.SetParent(transform, false);
                smObj.AddComponent<SoundManager>();
            }

            // Procedural 3D mechanical gear backdrop
            GameObject gearObj = new GameObject("ProceduralGearBackdrop");
            gearObj.transform.SetParent(transform, false);
            _gearScene = gearObj.AddComponent<ProceduralGearScene>();
            _gearScene.Initialize(_mainCam);

            // EventSystem
            EnsureEventSystem();

            // UI Canvas (ScreenSpaceCamera so OnRenderImage Gamma & Colorblind shaders affect UI too!)
            BuildCanvas();
            BuildMainMenu();
            BuildSettingsOverlay();
            BuildGameplayHud();
            BuildPauseOverlay();
            BuildFpsBadge();

            ApplyAllSettings(false);
            SelectSettingsTab(SettingsTab.Audio);
            ShowMainMenu();
        }

        private Font GetSafeFont()
        {
            Font f = null;
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
            if (f == null)
            {
                try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
            }
            if (f == null)
            {
                try { f = Font.CreateDynamicFontFromOSFont("Arial", 16); } catch { }
            }
            return f;
        }

        private void EnsureEventSystem()
        {
#if UNITY_2023_1_OR_NEWER
            EventSystem es = FindFirstObjectByType<EventSystem>();
#else
            EventSystem es = FindObjectOfType<EventSystem>();
#endif
            if (es == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                esObj.AddComponent<EventSystem>();
                esObj.AddComponent<StandaloneInputModule>();
            }
        }

        private void BuildResolutionList()
        {
            _resolutions.Clear();
            HashSet<string> seen = new HashSet<string>();
            Resolution[] systemRes = Screen.resolutions;
            for (int i = 0; i < systemRes.Length; i++)
            {
                string key = systemRes[i].width + "x" + systemRes[i].height;
                if (seen.Add(key) && systemRes[i].width >= 800)
                {
                    _resolutions.Add(new Vector2Int(systemRes[i].width, systemRes[i].height));
                }
            }
            if (_resolutions.Count == 0)
            {
                _resolutions.Add(new Vector2Int(1280, 720));
                _resolutions.Add(new Vector2Int(1600, 900));
                _resolutions.Add(new Vector2Int(1920, 1080));
            }
            if (_settings.resolutionIndex < 0 || _settings.resolutionIndex >= _resolutions.Count)
            {
                int match = _resolutions.FindIndex(r => r.x == Screen.width && r.y == Screen.height);
                _settings.resolutionIndex = match >= 0 ? match : _resolutions.Count - 1;
            }
        }

        private void BuildCanvas()
        {
            GameObject canvasObj = new GameObject("MenuCanvas");
            canvasObj.transform.SetParent(transform, false);

            _canvas = canvasObj.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = _mainCam;
            _canvas.planeDistance = 2.0f;
            _canvas.sortingOrder = 100;

            _scaler = canvasObj.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = new Vector2(1920, 1080);
            _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            _scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();
        }

        // ---------------- UI BUILDERS ----------------

        private GameObject CreateStretchedBody(string name, Transform parent, float left, float right, float top, float bottom)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return go;
        }

        private GameObject CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return go;
        }

        private Image AddPanel(GameObject go, Color color, bool addBorder = false)
        {
            Image img = go.AddComponent<Image>();
            img.color = color;
            if (addBorder)
            {
                Outline ol = go.AddComponent<Outline>();
                ol.effectColor = ColBorder;
                ol.effectDistance = new Vector2(1f, -1f);
            }
            return img;
        }

        private Text AddText(string name, Transform parent, string text, int size, FontStyle style, Color color, TextAnchor align, string locKey = null)
        {
            GameObject go = CreateRect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Text t = go.AddComponent<Text>();
            t.font = _uiFont;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (!string.IsNullOrEmpty(locKey))
            {
                _locTexts[locKey] = t;
            }
            return t;
        }

        private Button CreateStyledButton(string name, Transform parent, string locKey, bool isPrimary, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, Action onClick)
        {
            GameObject go = CreateRect(name, parent, anchorMin, anchorMax, pivot, pos, size);
            Image bg = go.AddComponent<Image>();
            bg.color = isPrimary ? ColAmber : ColBtnIdle;

            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = isPrimary ? new Color(1f, 0.85f, 0.45f, 0.7f) : ColBorder;
            outline.effectDistance = new Vector2(1.2f, -1.2f);

            Button btn = go.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            btn.colors = cb;
            btn.targetGraphic = bg;

            Color txtColor = isPrimary ? new Color(0.08f, 0.08f, 0.09f, 1f) : ColTextMain;
            Text lbl = AddText("Label", go.transform, LocalizationManager.Get(locKey), isPrimary ? 26 : 22, FontStyle.Bold, txtColor, TextAnchor.MiddleCenter, locKey);

            // Hover & click SFX
            UIHoverHandler hover = go.AddComponent<UIHoverHandler>();
            hover.Configure(bg, isPrimary ? ColAmber : ColBtnIdle, isPrimary ? new Color(1f, 0.75f, 0.28f, 1f) : ColBtnHover);

            btn.onClick.AddListener(() =>
            {
                SoundManager.Instance?.PlayClick();
                onClick?.Invoke();
            });

            return btn;
        }

        private void BuildMainMenu()
        {
            _mainMenuPanel = CreateRect("MainMenuPanel", _canvas.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            // Left translucent vignette strip for ultra-clean contrast
            GameObject sideStrip = CreateRect("SideStrip", _mainMenuPanel.transform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(680f, 0f));
            AddPanel(sideStrip, new Color(0.035f, 0.045f, 0.068f, 0.78f), false);

            // Vertical amber rail accent
            GameObject rail = CreateRect("AmberRail", sideStrip.transform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(8f, 0f));
            AddPanel(rail, ColAmber);

            // Header brand container
            GameObject topAccent = CreateRect("TopAccent", sideStrip.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(72f, -155f), new Vector2(88f, 5f));
            AddPanel(topAccent, ColAmber);

            GameObject titleGo = CreateRect("Title", sideStrip.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(72f, -180f), new Vector2(560f, 95f));
            AddText("TitleTxt", titleGo.transform, LocalizationManager.Get("title"), 64, FontStyle.Bold, ColTextMain, TextAnchor.MiddleLeft, "title");

            GameObject subGo = CreateRect("Subtitle", sideStrip.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(74f, -268f), new Vector2(540f, 36f));
            AddText("SubTxt", subGo.transform, LocalizationManager.Get("subtitle"), 19, FontStyle.Bold, ColAmber, TextAnchor.MiddleLeft, "subtitle");

            // Main buttons (Only Start, Settings, Quit — no Continue, no Save, no Controls)
            float startY = -410f;
            float btnH = 74f;
            float gap = 22f;
            CreateStyledButton("Btn_Start", sideStrip.transform, "start", true,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(72f, startY), new Vector2(400f, btnH), StartAction);

            CreateStyledButton("Btn_Settings", sideStrip.transform, "settings", false,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(72f, startY - (btnH + gap)), new Vector2(400f, btnH), OpenSettings);

            CreateStyledButton("Btn_Quit", sideStrip.transform, "quit", false,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(72f, startY - (btnH + gap) * 2f), new Vector2(400f, btnH), QuitApplication);

            // Version footer
            GameObject verGo = CreateRect("VersionBadge", sideStrip.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(72f, 52f), new Vector2(440f, 34f));
            AddText("VerTxt", verGo.transform, LocalizationManager.Get("version_tag"), 16, FontStyle.Normal, ColTextMuted, TextAnchor.MiddleLeft, "version_tag");
        }

        private void BuildSettingsOverlay()
        {
            _settingsOverlay = CreateRect("SettingsOverlay", _canvas.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            AddPanel(_settingsOverlay, new Color(0.02f, 0.03f, 0.045f, 0.72f));

            GameObject window = CreateRect("SettingsWindow", _settingsOverlay.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1180f, 880f));
            AddPanel(window, ColPanelDark, true);

            // Amber top hairline
            GameObject topBar = CreateRect("TopBar", window.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 5f));
            AddPanel(topBar, ColAmber);

            // Header title
            GameObject headerGo = CreateRect("HeaderTitle", window.transform, new Vector2(0f, 1f), new Vector2(0.6f, 1f), new Vector2(0f, 1f), new Vector2(44f, -26f), new Vector2(0f, 56f));
            AddText("HdrTxt", headerGo.transform, LocalizationManager.Get("settings"), 36, FontStyle.Bold, ColTextMain, TextAnchor.MiddleLeft, "settings_hdr");
            _locTexts["settings_hdr"].text = LocalizationManager.Get("settings");

            // Close X button
            CreateStyledButton("Btn_CloseTop", window.transform, "close", false,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-36f, -28f), new Vector2(140f, 48f), CloseSettings);

            // Tab Strip (3 Tabs: Audio, Video & Gamma, General)
            float tabY = -104f;
            float tabW = 356f;
            float tabH = 54f;
            BuildTabButton("Tab_Audio", window.transform, new Vector2(44f, tabY), new Vector2(tabW, tabH), "tab_audio",
                out _tabAudioBg, out _tabAudioTxt, () => SelectSettingsTab(SettingsTab.Audio));
            BuildTabButton("Tab_Video", window.transform, new Vector2(44f + tabW + 12f, tabY), new Vector2(tabW, tabH), "tab_video",
                out _tabVideoBg, out _tabVideoTxt, () => SelectSettingsTab(SettingsTab.Video));
            BuildTabButton("Tab_General", window.transform, new Vector2(44f + (tabW + 12f) * 2f, tabY), new Vector2(tabW, tabH), "tab_general",
                out _tabGeneralBg, out _tabGeneralTxt, () => SelectSettingsTab(SettingsTab.General));

            // Divider line
            GameObject div = CreateRect("TabDivider", window.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -162f), new Vector2(-88f, 2f));
            AddPanel(div, ColBorder);

            // Tab body containers (exact stretch margins: left=44, right=44, top=180, bottom=126 -> height=574px)
            _tabAudioContent = CreateStretchedBody("Content_Audio", window.transform, 44f, 44f, 180f, 126f);
            _tabVideoContent = CreateStretchedBody("Content_Video", window.transform, 44f, 44f, 180f, 126f);
            _tabGeneralContent = CreateStretchedBody("Content_General", window.transform, 44f, 44f, 180f, 126f);

            PopulateAudioTab(_tabAudioContent.transform);
            PopulateVideoTab(_tabVideoContent.transform);
            PopulateGeneralTab(_tabGeneralContent.transform);

            // Tooltip / Status bar above footer
            GameObject tipGo = CreateRect("TooltipBar", window.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 88f), new Vector2(-88f, 34f));
            _tooltipText = AddText("TipTxt", tipGo.transform, "", 16, FontStyle.Italic, ColTextMuted, TextAnchor.MiddleLeft);

            // Footer divider
            GameObject fdiv = CreateRect("FooterDiv", window.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(-88f, 2f));
            AddPanel(fdiv, ColBorder);

            // Footer buttons
            CreateStyledButton("Btn_Reset", window.transform, "reset", false,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(44f, 18f), new Vector2(280f, 48f), ResetAllSettings);

            CreateStyledButton("Btn_CloseFooter", window.transform, "back", true,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-44f, 18f), new Vector2(220f, 48f), CloseSettings);

            _settingsOverlay.SetActive(false);
        }

        private void BuildTabButton(string name, Transform parent, Vector2 pos, Vector2 size, string locKey, out Image bg, out Text txt, Action onClick)
        {
            GameObject go = CreateRect(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size);
            bg = go.AddComponent<Image>();
            bg.color = ColBtnIdle;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            txt = AddText("Lbl", go.transform, LocalizationManager.Get(locKey), 20, FontStyle.Bold, ColTextMuted, TextAnchor.MiddleCenter, locKey);
            btn.onClick.AddListener(() =>
            {
                SoundManager.Instance?.PlayClick();
                onClick?.Invoke();
            });
        }

        private void SelectSettingsTab(SettingsTab tab)
        {
            _currentTab = tab;
            _tabAudioContent.SetActive(tab == SettingsTab.Audio);
            _tabVideoContent.SetActive(tab == SettingsTab.Video);
            _tabGeneralContent.SetActive(tab == SettingsTab.General);

            _tabAudioBg.color = tab == SettingsTab.Audio ? ColAmber : ColBtnIdle;
            _tabVideoBg.color = tab == SettingsTab.Video ? ColAmber : ColBtnIdle;
            _tabGeneralBg.color = tab == SettingsTab.General ? ColAmber : ColBtnIdle;

            Color darkTxt = new Color(0.08f, 0.08f, 0.09f, 1f);
            _tabAudioTxt.color = tab == SettingsTab.Audio ? darkTxt : ColTextMuted;
            _tabVideoTxt.color = tab == SettingsTab.Video ? darkTxt : ColTextMuted;
            _tabGeneralTxt.color = tab == SettingsTab.General ? darkTxt : ColTextMuted;

            RefreshTooltipText();
        }

        private void PopulateAudioTab(Transform parent)
        {
            float y = 0f;
            float rowH = 60f;
            float gap = 12f;

            AddSliderRow(parent, "Row_Master", y, rowH, "master_vol", 0f, 1f,
                () => _settings.masterVolume,
                v => { _settings.masterVolume = v; ApplyAllSettings(true); },
                v => Mathf.RoundToInt(v * 100f) + "%");
            y -= rowH + gap;

            AddSliderRow(parent, "Row_Music", y, rowH, "music_vol", 0f, 1f,
                () => _settings.musicVolume,
                v => { _settings.musicVolume = v; ApplyAllSettings(true); },
                v => Mathf.RoundToInt(v * 100f) + "%");
            y -= rowH + gap;

            AddSliderRow(parent, "Row_Sfx", y, rowH, "sfx_vol", 0f, 1f,
                () => _settings.sfxVolume,
                v => { _settings.sfxVolume = v; ApplyAllSettings(true); },
                v => Mathf.RoundToInt(v * 100f) + "%");
            y -= rowH + gap;

            AddSliderRow(parent, "Row_Ui", y, rowH, "ui_vol", 0f, 1f,
                () => _settings.uiVolume,
                v => { _settings.uiVolume = v; ApplyAllSettings(true); },
                v => Mathf.RoundToInt(v * 100f) + "%");
            y -= rowH + gap;

            AddToggleRow(parent, "Row_Mute", y, rowH, "mute_all",
                () => _settings.muteAll,
                v => { _settings.muteAll = v; ApplyAllSettings(true); });
            y -= rowH + gap;

            // Speaker mode readout row
            GameObject spRow = CreateRect("Row_Speaker", parent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(0f, rowH));
            AddPanel(spRow, ColRowBg, true);
            GameObject spLbl = CreateRect("Lbl", spRow.transform, new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), Vector2.zero);
            AddText("Txt", spLbl.transform, LocalizationManager.Get("speaker_mode"), 20, FontStyle.Normal, ColTextMain, TextAnchor.MiddleLeft, "speaker_mode");
            GameObject spVal = CreateRect("Val", spRow.transform, new Vector2(0.5f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), Vector2.zero);
            AddText("ValTxt", spVal.transform, AudioSettings.speakerMode.ToString(), 19, FontStyle.Bold, ColAmber, TextAnchor.MiddleRight);
            y -= rowH + gap + 8f;

            // Audio test button
            CreateStyledButton("Btn_TestSound", parent, "test_sound", false,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, y), new Vector2(260f, 52f), () => SoundManager.Instance?.PlayTestSound());
        }

        private void PopulateVideoTab(Transform parent)
        {
            float y = 0f;
            float rowH = 44f;
            float gap = 7f;

            // Gamma slider (highlighted prominently)
            AddSliderRow(parent, "Row_Gamma", y, rowH + 4f, "gamma", 0.50f, 2.20f,
                () => _settings.gamma,
                v => { _settings.gamma = v; ApplyAllSettings(true); },
                v => v.ToString("0.00"));
            y -= rowH + 4f + gap;

            // Live Gamma Calibration Strip (8 grayscale patches reacting directly to camera OnRenderImage!)
            GameObject calBox = CreateRect("GammaCalibrationBox", parent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(0f, 72f));
            AddPanel(calBox, new Color(0.03f, 0.03f, 0.03f, 1f), true);

            GameObject strip = CreateRect("Swatches", calBox.transform, new Vector2(0f, 0.42f), new Vector2(1f, 0.94f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-32f, 0f));
            float[] lumLevels = { 0.02f, 0.06f, 0.13f, 0.24f, 0.39f, 0.56f, 0.76f, 0.95f };
            for (int i = 0; i < lumLevels.Length; i++)
            {
                float xMin = (float)i / lumLevels.Length;
                float xMax = (float)(i + 1) / lumLevels.Length;
                GameObject sw = CreateRect("Sw_" + i, strip.transform, new Vector2(xMin, 0f), new Vector2(xMax, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-4f, 0f));
                AddPanel(sw, new Color(lumLevels[i], lumLevels[i], lumLevels[i], 1f));
            }
            GameObject hintGo = CreateRect("GammaHint", calBox.transform, new Vector2(0f, 0f), new Vector2(1f, 0.40f), new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(-32f, 0f));
            AddText("HintTxt", hintGo.transform, LocalizationManager.Get("gamma_hint"), 14, FontStyle.Normal, ColTextMuted, TextAnchor.MiddleCenter, "gamma_hint");
            y -= 72f + gap;

            AddSliderRow(parent, "Row_Brightness", y, rowH, "brightness", 0.60f, 1.50f,
                () => _settings.brightness,
                v => { _settings.brightness = v; ApplyAllSettings(true); },
                v => v.ToString("0.00"));
            y -= rowH + gap;

            AddSliderRow(parent, "Row_Contrast", y, rowH, "contrast", 0.60f, 1.50f,
                () => _settings.contrast,
                v => { _settings.contrast = v; ApplyAllSettings(true); },
                v => v.ToString("0.00"));
            y -= rowH + gap;

            AddStepperRow(parent, "Row_ScreenMode", y, rowH, "screen_mode",
                () =>
                {
                    if (_settings.screenModeIndex == 0) return LocalizationManager.Get("mode_fullscreen");
                    if (_settings.screenModeIndex == 1) return LocalizationManager.Get("mode_borderless");
                    return LocalizationManager.Get("mode_windowed");
                },
                dir =>
                {
                    _settings.screenModeIndex = (_settings.screenModeIndex + dir + 3) % 3;
                    ApplyAllSettings(true);
                });
            y -= rowH + gap;

            AddStepperRow(parent, "Row_Resolution", y, rowH, "resolution",
                () =>
                {
                    int idx = Mathf.Clamp(_settings.resolutionIndex, 0, _resolutions.Count - 1);
                    return _resolutions[idx].x + " × " + _resolutions[idx].y;
                },
                dir =>
                {
                    _settings.resolutionIndex = (_settings.resolutionIndex + dir + _resolutions.Count) % _resolutions.Count;
                    ApplyAllSettings(true);
                });
            y -= rowH + gap;

            AddStepperRow(parent, "Row_Quality", y, rowH, "quality",
                () =>
                {
                    string[] names = QualitySettings.names;
                    if (names.Length == 0) return "Default";
                    int idx = Mathf.Clamp(_settings.qualityIndex, 0, names.Length - 1);
                    return names[idx];
                },
                dir =>
                {
                    int len = Mathf.Max(1, QualitySettings.names.Length);
                    _settings.qualityIndex = (_settings.qualityIndex + dir + len) % len;
                    ApplyAllSettings(true);
                });
            y -= rowH + gap;

            AddStepperRow(parent, "Row_FpsLimit", y, rowH, "fps_limit",
                () =>
                {
                    int lim = SettingsData.FpsLimitValues[Mathf.Clamp(_settings.fpsLimitIndex, 0, SettingsData.FpsLimitValues.Length - 1)];
                    return lim < 0 ? LocalizationManager.Get("fps_unlimited") : lim + " FPS";
                },
                dir =>
                {
                    int len = SettingsData.FpsLimitValues.Length;
                    _settings.fpsLimitIndex = (_settings.fpsLimitIndex + dir + len) % len;
                    ApplyAllSettings(true);
                });
            y -= rowH + gap;

            // Dual compact toggle row (V-Sync & Show FPS)
            GameObject pair1 = CreateRect("Row_TogglePair1", parent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(0f, rowH));
            AddCompactToggle(pair1.transform, "VSyncToggle", new Vector2(0f, 0f), new Vector2(0.492f, 1f), "vsync",
                () => _settings.vSync, v => { _settings.vSync = v; ApplyAllSettings(true); });
            AddCompactToggle(pair1.transform, "ShowFpsToggle", new Vector2(0.508f, 0f), new Vector2(1f, 1f), "show_fps",
                () => _settings.showFps, v => { _settings.showFps = v; ApplyAllSettings(true); });
            y -= rowH + gap;

            AddToggleRow(parent, "Row_Particles", y, rowH, "particles",
                () => _settings.particlesEnabled,
                v => { _settings.particlesEnabled = v; ApplyAllSettings(true); });
        }

        private void PopulateGeneralTab(Transform parent)
        {
            float y = 0f;
            float rowH = 64f;
            float gap = 14f;

            AddStepperRow(parent, "Row_Language", y, rowH, "language",
                () => _settings.language == 0 ? LocalizationManager.Get("lang_tr") : LocalizationManager.Get("lang_en"),
                dir =>
                {
                    _settings.language = (_settings.language + dir + 2) % 2;
                    LocalizationManager.CurrentLanguage = (MenuLanguage)_settings.language;
                    RefreshAllLocalizedTexts();
                    ApplyAllSettings(true);
                });
            y -= rowH + gap;

            AddStepperRow(parent, "Row_Colorblind", y, rowH, "colorblind",
                () =>
                {
                    switch (_settings.colorblindMode)
                    {
                        case 1: return LocalizationManager.Get("cb_prot");
                        case 2: return LocalizationManager.Get("cb_deut");
                        case 3: return LocalizationManager.Get("cb_trit");
                        default: return LocalizationManager.Get("cb_off");
                    }
                },
                dir =>
                {
                    _settings.colorblindMode = (_settings.colorblindMode + dir + 4) % 4;
                    ApplyAllSettings(true);
                });
            y -= rowH + gap;

            AddSliderRow(parent, "Row_UiScale", y, rowH, "ui_scale", 0.85f, 1.20f,
                () => _settings.uiScale,
                v => { _settings.uiScale = v; ApplyAllSettings(true); },
                v => v.ToString("0.00") + "x");
            y -= rowH + gap;

            AddToggleRow(parent, "Row_Tooltips", y, rowH, "tooltips",
                () => _settings.showTooltips,
                v => { _settings.showTooltips = v; ApplyAllSettings(true); });
        }

        private void AddSliderRow(Transform parent, string name, float y, float height, string locKey, float min, float max,
            Func<float> getter, Action<float> setter, Func<float, string> formatter)
        {
            GameObject row = CreateRect(name, parent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(0f, height));
            AddPanel(row, ColRowBg, true);

            GameObject lblGo = CreateRect("Label", row.transform, new Vector2(0f, 0f), new Vector2(0.36f, 1f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), Vector2.zero);
            AddText("Txt", lblGo.transform, LocalizationManager.Get(locKey), 19, FontStyle.Normal, ColTextMain, TextAnchor.MiddleLeft, locKey);

            // Slider container
            GameObject sliderGo = CreateRect("Slider", row.transform, new Vector2(0.38f, 0.5f), new Vector2(0.84f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 28f));
            Slider slider = sliderGo.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;

            GameObject bgGo = CreateRect("Background", sliderGo.transform, new Vector2(0f, 0.34f), new Vector2(1f, 0.66f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            AddPanel(bgGo, new Color(0.06f, 0.08f, 0.11f, 1f));

            GameObject fillArea = CreateRect("Fill Area", sliderGo.transform, new Vector2(0f, 0.34f), new Vector2(1f, 0.66f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            GameObject fillGo = CreateRect("Fill", fillArea.transform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            AddPanel(fillGo, ColAmber);

            GameObject handleArea = CreateRect("Handle Slide Area", sliderGo.transform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            GameObject handleGo = CreateRect("Handle", handleArea.transform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20f, 6f));
            Image handleImg = AddPanel(handleGo, Color.white);

            slider.fillRect = fillGo.GetComponent<RectTransform>();
            slider.handleRect = handleGo.GetComponent<RectTransform>();
            slider.targetGraphic = handleImg;
            slider.value = getter();

            GameObject valGo = CreateRect("Value", row.transform, new Vector2(0.85f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-22f, 0f), Vector2.zero);
            Text valTxt = AddText("ValTxt", valGo.transform, formatter(getter()), 19, FontStyle.Bold, ColAmber, TextAnchor.MiddleRight);

            slider.onValueChanged.AddListener(v =>
            {
                setter(v);
                valTxt.text = formatter(v);
            });

            _refreshWidgets.Add(() =>
            {
                float cur = getter();
                slider.SetValueWithoutNotify(cur);
                valTxt.text = formatter(cur);
            });
        }

        private void AddToggleRow(Transform parent, string name, float y, float height, string locKey, Func<bool> getter, Action<bool> setter)
        {
            GameObject row = CreateRect(name, parent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(0f, height));
            AddCompactToggle(row.transform, "Inner", Vector2.zero, Vector2.one, locKey, getter, setter);
        }

        private void AddCompactToggle(Transform parent, string name, Vector2 aMin, Vector2 aMax, string locKey, Func<bool> getter, Action<bool> setter)
        {
            GameObject row = CreateRect(name, parent, aMin, aMax, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            AddPanel(row, ColRowBg, true);

            GameObject lblGo = CreateRect("Label", row.transform, new Vector2(0f, 0f), new Vector2(0.68f, 1f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), Vector2.zero);
            AddText("Txt", lblGo.transform, LocalizationManager.Get(locKey), 18, FontStyle.Normal, ColTextMain, TextAnchor.MiddleLeft, locKey);

            GameObject btnGo = CreateRect("ToggleBtn", row.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(126f, 34f));
            Image bg = btnGo.AddComponent<Image>();
            Button btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = bg;
            Text stateTxt = AddText("StateTxt", btnGo.transform, "", 16, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            Action sync = () =>
            {
                bool on = getter();
                bg.color = on ? ColAmber : new Color(0.20f, 0.24f, 0.30f, 1f);
                stateTxt.color = on ? new Color(0.08f, 0.08f, 0.09f, 1f) : ColTextMuted;
                stateTxt.text = LocalizationManager.Get(on ? "on" : "off");
            };
            sync();
            _refreshWidgets.Add(sync);

            btn.onClick.AddListener(() =>
            {
                setter(!getter());
                SoundManager.Instance?.PlayToggle();
                sync();
            });
        }

        private void AddStepperRow(Transform parent, string name, float y, float height, string locKey, Func<string> labelGetter, Action<int> onStep)
        {
            GameObject row = CreateRect(name, parent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(0f, height));
            AddPanel(row, ColRowBg, true);

            GameObject lblGo = CreateRect("Label", row.transform, new Vector2(0f, 0f), new Vector2(0.45f, 1f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), Vector2.zero);
            AddText("Txt", lblGo.transform, LocalizationManager.Get(locKey), 19, FontStyle.Normal, ColTextMain, TextAnchor.MiddleLeft, locKey);

            // Right control cluster: [<]  Value  [>]
            GameObject valGo = CreateRect("ValueBox", row.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-64f, 0f), new Vector2(290f, 34f));
            Text valTxt = AddText("ValTxt", valGo.transform, labelGetter(), 18, FontStyle.Bold, ColAmber, TextAnchor.MiddleCenter);

            Action sync = () => valTxt.text = labelGetter();
            _refreshWidgets.Add(sync);

            CreateSmallArrowButton("Prev", row.transform, new Vector2(-362f, 0f), "<", () =>
            {
                onStep(-1);
                SoundManager.Instance?.PlayClick();
                sync();
            });
            CreateSmallArrowButton("Next", row.transform, new Vector2(-18f, 0f), ">", () =>
            {
                onStep(1);
                SoundManager.Instance?.PlayClick();
                sync();
            });
        }

        private void CreateSmallArrowButton(string name, Transform parent, Vector2 pos, string symbol, Action onClick)
        {
            GameObject go = CreateRect(name, parent, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), pos, new Vector2(36f, 34f));
            Image bg = go.AddComponent<Image>();
            bg.color = ColBtnIdle;
            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = ColBorder;
            ol.effectDistance = new Vector2(1f, -1f);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            AddText("Sym", go.transform, symbol, 20, FontStyle.Bold, ColTextMain, TextAnchor.MiddleCenter);
            btn.onClick.AddListener(() => onClick?.Invoke());
        }

        private void BuildGameplayHud()
        {
            _gameplayHud = CreateRect("GameplayHUD", _canvas.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            GameObject statusBox = CreateRect("StatusBox", _gameplayHud.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(34f, -34f), new Vector2(340f, 64f));
            AddPanel(statusBox, ColPanelDark, true);
            _hudStatusText = AddText("StatusTxt", statusBox.transform, "", 19, FontStyle.Bold, ColAmber, TextAnchor.MiddleCenter);

            // Pause button top-right (below FPS badge)
            CreateStyledButton("Btn_HudPause", _gameplayHud.transform, "pause", false,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-34f, -86f), new Vector2(190f, 50f), TogglePause);

            GameObject hintBox = CreateRect("HintBox", _gameplayHud.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(260f, 40f));
            AddPanel(hintBox, new Color(0.05f, 0.07f, 0.10f, 0.72f), true);
            _hudHintText = AddText("HintTxt", hintBox.transform, LocalizationManager.Get("hint_pause"), 16, FontStyle.Normal, ColTextMuted, TextAnchor.MiddleCenter, "hint_pause");

            _gameplayHud.SetActive(false);
        }

        private void BuildPauseOverlay()
        {
            _pauseOverlay = CreateRect("PauseOverlay", _canvas.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            AddPanel(_pauseOverlay, new Color(0.02f, 0.03f, 0.05f, 0.74f));

            GameObject box = CreateRect("PauseCard", _pauseOverlay.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 520f));
            AddPanel(box, ColPanelDark, true);

            GameObject bar = CreateRect("TopAmber", box.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 5f));
            AddPanel(bar, ColAmber);

            GameObject titleGo = CreateRect("PauseTitle", box.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(0f, 64f));
            AddText("PTxt", titleGo.transform, LocalizationManager.Get("paused_title"), 38, FontStyle.Bold, ColTextMain, TextAnchor.MiddleCenter, "paused_title");

            float y = -132f;
            float h = 66f;
            float g = 18f;
            CreateStyledButton("Btn_P_Back", box.transform, "resume_pause", true,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, y), new Vector2(360f, h), TogglePause);

            CreateStyledButton("Btn_P_Settings", box.transform, "settings", false,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, y - (h + g)), new Vector2(360f, h), OpenSettings);

            CreateStyledButton("Btn_P_MainMenu", box.transform, "main_menu", false,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, y - (h + g) * 2f), new Vector2(360f, h), ReturnToMainMenu);

            CreateStyledButton("Btn_P_Quit", box.transform, "quit", false,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, y - (h + g) * 3f), new Vector2(360f, h), QuitApplication);

            _pauseOverlay.SetActive(false);
        }

        private void BuildFpsBadge()
        {
            GameObject fpsGo = CreateRect("FpsBadge", _canvas.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-34f, -34f), new Vector2(142f, 40f));
            AddPanel(fpsGo, new Color(0.05f, 0.07f, 0.10f, 0.80f), true);
            _fpsText = AddText("FpsTxt", fpsGo.transform, "FPS: 60", 17, FontStyle.Bold, ColAmber, TextAnchor.MiddleCenter);
        }

        // ---------------- ACTIONS ----------------

        private void ShowMainMenu()
        {
            _inGameplay = false;
            _isPaused = false;
            _mainMenuPanel.SetActive(true);
            _gameplayHud.SetActive(false);
            _pauseOverlay.SetActive(false);
            _settingsOverlay.SetActive(false);
            if (_gearScene != null)
            {
                _gearScene.IsGameplayView = false;
                _gearScene.IsPaused = false;
            }
        }

        private void StartAction()
        {
            if (!string.IsNullOrEmpty(_gameSceneName))
            {
                SceneManager.LoadScene(_gameSceneName);
                return;
            }

            _inGameplay = true;
            _isPaused = false;
            _mainMenuPanel.SetActive(false);
            _pauseOverlay.SetActive(false);
            _settingsOverlay.SetActive(false);
            _gameplayHud.SetActive(true);
            if (_gearScene != null)
            {
                _gearScene.IsGameplayView = true;
                _gearScene.IsPaused = false;
            }
            UpdateHudStatus();
        }

        private void OpenSettings()
        {
            _settingsOverlay.SetActive(true);
            if (_inGameplay) _pauseOverlay.SetActive(false);
            else _mainMenuPanel.SetActive(false);
            RefreshTooltipText();
        }

        private void CloseSettings()
        {
            _settingsOverlay.SetActive(false);
            if (_inGameplay)
            {
                _pauseOverlay.SetActive(_isPaused);
            }
            else
            {
                _mainMenuPanel.SetActive(true);
            }
        }

        private void TogglePause()
        {
            if (!_inGameplay) return;
            _isPaused = !_isPaused;
            _pauseOverlay.SetActive(_isPaused);
            if (_settingsOverlay.activeSelf) _settingsOverlay.SetActive(false);
            if (_gearScene != null) _gearScene.IsPaused = _isPaused;
        }

        private void ReturnToMainMenu()
        {
            ShowMainMenu();
        }

        private void ResetAllSettings()
        {
            _settings.ResetToDefaults();
            LocalizationManager.CurrentLanguage = (MenuLanguage)_settings.language;
            for (int i = 0; i < _refreshWidgets.Count; i++)
                _refreshWidgets[i]?.Invoke();
            RefreshAllLocalizedTexts();
            ApplyAllSettings(true);

            _statusMessage = LocalizationManager.Get("reset_done");
            _statusMsgTimer = 3.0f;
            RefreshTooltipText();
        }

        private void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void ApplyAllSettings(bool persist)
        {
            SoundManager.Instance?.ApplySettings(_settings);
            _gammaEffect?.ApplySettings(_settings);
            _gearScene?.SetParticlesEnabled(_settings.particlesEnabled);

            if (_scaler != null)
            {
                _scaler.referenceResolution = new Vector2(1920f / _settings.uiScale, 1080f / _settings.uiScale);
            }

            // Quality
            if (QualitySettings.names.Length > 0)
            {
                int q = Mathf.Clamp(_settings.qualityIndex, 0, QualitySettings.names.Length - 1);
                if (QualitySettings.GetQualityLevel() != q)
                    QualitySettings.SetQualityLevel(q, true);
            }

            // V-Sync & FPS cap
            QualitySettings.vSyncCount = _settings.vSync ? 1 : 0;
            int cap = SettingsData.FpsLimitValues[Mathf.Clamp(_settings.fpsLimitIndex, 0, SettingsData.FpsLimitValues.Length - 1)];
            Application.targetFrameRate = _settings.vSync ? -1 : cap;

            // Screen mode & resolution (applied safely on standalone builds)
#if !UNITY_EDITOR
            FullScreenMode mode = FullScreenMode.ExclusiveFullScreen;
            if (_settings.screenModeIndex == 1) mode = FullScreenMode.FullScreenWindow;
            else if (_settings.screenModeIndex == 2) mode = FullScreenMode.Windowed;

            if (_resolutions.Count > 0)
            {
                Vector2Int r = _resolutions[Mathf.Clamp(_settings.resolutionIndex, 0, _resolutions.Count - 1)];
                Screen.SetResolution(r.x, r.y, mode);
            }
#endif

            if (_fpsText != null && _fpsText.transform.parent != null)
            {
                _fpsText.transform.parent.gameObject.SetActive(_settings.showFps);
            }

            RefreshTooltipText();
            UpdateHudStatus();

            if (persist)
            {
                _settings.StorePreferences();
            }
        }

        private void RefreshAllLocalizedTexts()
        {
            foreach (var kvp in _locTexts)
            {
                string key = kvp.Key == "settings_hdr" ? "settings" : kvp.Key;
                if (kvp.Value != null)
                    kvp.Value.text = LocalizationManager.Get(key);
            }
            for (int i = 0; i < _refreshWidgets.Count; i++)
                _refreshWidgets[i]?.Invoke();
            UpdateHudStatus();
            RefreshTooltipText();
        }

        private void RefreshTooltipText()
        {
            if (_tooltipText == null) return;
            if (_statusMsgTimer > 0f && !string.IsNullOrEmpty(_statusMessage))
            {
                _tooltipText.color = ColAmber;
                _tooltipText.text = _statusMessage;
                return;
            }
            if (!_settings.showTooltips)
            {
                _tooltipText.text = "";
                return;
            }
            _tooltipText.color = ColTextMuted;
            switch (_currentTab)
            {
                case SettingsTab.Audio: _tooltipText.text = LocalizationManager.Get("tip_audio"); break;
                case SettingsTab.Video: _tooltipText.text = LocalizationManager.Get("tip_video"); break;
                default: _tooltipText.text = LocalizationManager.Get("tip_general"); break;
            }
        }

        private void UpdateHudStatus()
        {
            if (_hudStatusText == null) return;
            float rpm = _gearScene != null ? _gearScene.AverageRpm : 4f;
            _hudStatusText.text = LocalizationManager.Get("status_running") + " • " + rpm.ToString("0.0") + " RPM";
        }

        private void Update()
        {
            // ESC key handling
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_settingsOverlay.activeSelf)
                {
                    SoundManager.Instance?.PlayClick();
                    CloseSettings();
                }
                else if (_inGameplay)
                {
                    SoundManager.Instance?.PlayClick();
                    TogglePause();
                }
            }

            // Status toast timer
            if (_statusMsgTimer > 0f)
            {
                _statusMsgTimer -= Time.unscaledDeltaTime;
                if (_statusMsgTimer <= 0f) RefreshTooltipText();
            }

            // FPS readout
            if (_settings.showFps && _fpsText != null)
            {
                _fpsFrames++;
                _fpsTimer += Time.unscaledDeltaTime;
                if (_fpsTimer >= 0.45f)
                {
                    int fps = Mathf.RoundToInt(_fpsFrames / _fpsTimer);
                    _fpsText.text = "FPS: " + fps;
                    _fpsFrames = 0;
                    _fpsTimer = 0f;
                }
            }
        }
    }

    public class UIHoverHandler : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private Image _target;
        private Color _idleColor;
        private Color _hoverColor;

        public void Configure(Image target, Color idleColor, Color hoverColor)
        {
            _target = target;
            _idleColor = idleColor;
            _hoverColor = hoverColor;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_target != null) _target.color = _hoverColor;
            SoundManager.Instance?.PlayHover();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_target != null) _target.color = _idleColor;
        }
    }
}
