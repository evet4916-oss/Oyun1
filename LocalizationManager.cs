using System.Collections.Generic;

namespace Mekanik3D
{
    public static class LocalizationManager
    {
        public static MenuLanguage CurrentLanguage { get; set; } = MenuLanguage.Turkish;

        private static readonly Dictionary<string, string> Tr = new Dictionary<string, string>
        {
            { "title", "MEKANİK 3D" },
            { "subtitle", "PROSEDÜREL MEKANİK SİMÜLASYON" },
            { "start", "BAŞLA" },
            { "settings", "AYARLAR" },
            { "quit", "ÇIKIŞ" },
            { "back", "GERİ DÖN" },
            { "close", "KAPAT" },
            { "reset", "VARSAYILANA DÖN" },
            { "main_menu", "ANA MENÜ" },
            { "pause", "DURAKLAT" },
            { "paused_title", "DURAKLATILDI" },
            { "resume_pause", "GERİ DÖN" },
            { "status_running", "DURUM: ÇALIŞIYOR" },
            { "hint_pause", "[ESC] Duraklat" },
            { "version_tag", "v1.0 • Unity Hazır Şablon" },

            { "tab_audio", "SES" },
            { "tab_video", "GÖRÜNTÜ & GAMMA" },
            { "tab_general", "GENEL" },

            { "master_vol", "Ana Ses" },
            { "music_vol", "Müzik" },
            { "sfx_vol", "Ses Efektleri" },
            { "ui_vol", "Arayüz Sesi" },
            { "mute_all", "Tüm Sesleri Sustur" },
            { "test_sound", "SES TESTİ" },
            { "speaker_mode", "Ses Çıkış Modu" },

            { "gamma", "Gamma" },
            { "gamma_hint", "En soldaki iki koyu kare birbirinden zar zor ayrılacak şekilde ayarlayın." },
            { "gamma_dark", "ÇOK KOYU" },
            { "gamma_mid", "ORTA TON" },
            { "gamma_bright", "PARLAK" },
            { "brightness", "Parlaklık" },
            { "contrast", "Kontrast" },
            { "screen_mode", "Ekran Modu" },
            { "mode_fullscreen", "Tam Ekran" },
            { "mode_borderless", "Çerçevesiz" },
            { "mode_windowed", "Pencere" },
            { "resolution", "Çözünürlük" },
            { "quality", "Grafik Kalitesi" },
            { "vsync", "V-Sync" },
            { "fps_limit", "FPS Limiti" },
            { "fps_unlimited", "Sınırsız" },
            { "show_fps", "FPS Sayacı" },
            { "particles", "Atmosfer Parçacıkları" },

            { "language", "Dil" },
            { "lang_tr", "Türkçe" },
            { "lang_en", "English" },
            { "colorblind", "Renk Körlüğü Filtresi" },
            { "cb_off", "Kapalı" },
            { "cb_prot", "Protanopia (Kırmızı)" },
            { "cb_deut", "Deuteranopia (Yeşil)" },
            { "cb_trit", "Tritanopia (Mavi)" },
            { "ui_scale", "Arayüz Ölçeği" },
            { "tooltips", "Bilgilendirme İpuçları" },

            { "on", "AÇIK" },
            { "off", "KAPALI" },

            { "tip_audio", "Ses seviyeleri anlık olarak sentezlenen mekanik ses motoruna uygulanır." },
            { "tip_video", "Gamma, parlaklık ve kontrast değişimleri tüm 3D sahne ve menüde canlı güncellenir." },
            { "tip_general", "Dil ve erişilebilirlik ayarları anında aktif olur." },
            { "reset_done", "Ayarlar varsayılan değerlere döndürüldü." }
        };

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            { "title", "MECHANICAL 3D" },
            { "subtitle", "PROCEDURAL MECHANICAL SIMULATION" },
            { "start", "START" },
            { "settings", "SETTINGS" },
            { "quit", "QUIT" },
            { "back", "BACK" },
            { "close", "CLOSE" },
            { "reset", "RESET DEFAULTS" },
            { "main_menu", "MAIN MENU" },
            { "pause", "PAUSE" },
            { "paused_title", "PAUSED" },
            { "resume_pause", "BACK TO VIEW" },
            { "status_running", "STATUS: RUNNING" },
            { "hint_pause", "[ESC] Pause" },
            { "version_tag", "v1.0 • Unity Ready Template" },

            { "tab_audio", "AUDIO" },
            { "tab_video", "DISPLAY & GAMMA" },
            { "tab_general", "GENERAL" },

            { "master_vol", "Master Volume" },
            { "music_vol", "Music" },
            { "sfx_vol", "Sound Effects" },
            { "ui_vol", "UI Volume" },
            { "mute_all", "Mute All Audio" },
            { "test_sound", "TEST SOUND" },
            { "speaker_mode", "Speaker Mode" },

            { "gamma", "Gamma" },
            { "gamma_hint", "Adjust until the two leftmost dark swatches are barely distinguishable." },
            { "gamma_dark", "VERY DARK" },
            { "gamma_mid", "MIDTONE" },
            { "gamma_bright", "BRIGHT" },
            { "brightness", "Brightness" },
            { "contrast", "Contrast" },
            { "screen_mode", "Display Mode" },
            { "mode_fullscreen", "Fullscreen" },
            { "mode_borderless", "Borderless" },
            { "mode_windowed", "Windowed" },
            { "resolution", "Resolution" },
            { "quality", "Graphics Quality" },
            { "vsync", "V-Sync" },
            { "fps_limit", "FPS Limit" },
            { "fps_unlimited", "Unlimited" },
            { "show_fps", "FPS Counter" },
            { "particles", "Ambient Particles" },

            { "language", "Language" },
            { "lang_tr", "Türkçe" },
            { "lang_en", "English" },
            { "colorblind", "Colorblind Filter" },
            { "cb_off", "Off" },
            { "cb_prot", "Protanopia (Red)" },
            { "cb_deut", "Deuteranopia (Green)" },
            { "cb_trit", "Tritanopia (Blue)" },
            { "ui_scale", "UI Scale" },
            { "tooltips", "Helper Tooltips" },

            { "on", "ON" },
            { "off", "OFF" },

            { "tip_audio", "Volume sliders immediately affect the procedural mechanical audio engine." },
            { "tip_video", "Gamma, brightness, and contrast update live across both the 3D scene and UI." },
            { "tip_general", "Language and accessibility options apply immediately." },
            { "reset_done", "All settings restored to defaults." }
        };

        public static string Get(string key)
        {
            var dict = CurrentLanguage == MenuLanguage.Turkish ? Tr : En;
            if (dict.TryGetValue(key, out string value))
                return value;
            if (Tr.TryGetValue(key, out value))
                return value;
            return key;
        }
    }
}
