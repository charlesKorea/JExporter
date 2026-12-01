using System;
using System.IO;
using System.Linq;

using Newtonsoft.Json;

namespace JExporter
{
    public enum UiThemeMode
    {
        Light,
        Dark
    }

    /// <summary>Setting 탭에서 고르는 값. 파일에는 이름(문자열)으로 저장해 enum 순서가 바뀌어도 읽힌다.</summary>
    public sealed class UiSettings
    {
        public const string DefaultAccent = "Blue";

        /// <summary>MetroColorStyle 이름 중 Setting 탭에 보이는 것.</summary>
        public static readonly string[] Accents = { "Blue", "Teal", "Green", "Lime", "Orange", "Red", "Magenta", "Purple", "Yellow", "Silver" };

        public UiLanguage Language { get; set; } = UiLanguage.Korean;
        public UiThemeMode Theme { get; set; } = UiThemeMode.Light;
        public string Accent { get; set; } = DefaultAccent;

        public static string NormalizeAccent(string accent)
        {
            string match = Accents.FirstOrDefault(a => string.Equals(a, (accent ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase));
            return match ?? DefaultAccent;
        }
    }

    /// <summary>%APPDATA%\JExporter\ui-settings.json 읽기/쓰기. 실패해도 예외를 내지 않고 기본값을 쓴다.</summary>
    public static class UiSettingsStore
    {
        private sealed class Dto
        {
            public string Language { get; set; }
            public string Theme { get; set; }
            public string Accent { get; set; }
        }

        public static string DefaultPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "JExporter",
                    "ui-settings.json");
            }
        }

        public static UiSettings Load(string path)
        {
            var settings = new UiSettings();
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                    return settings;

                var dto = JsonConvert.DeserializeObject<Dto>(File.ReadAllText(path));
                if (dto == null)
                    return settings;

                UiLanguage language;
                if (Enum.TryParse(dto.Language, true, out language) && Enum.IsDefined(typeof(UiLanguage), language))
                    settings.Language = language;

                UiThemeMode theme;
                if (Enum.TryParse(dto.Theme, true, out theme) && Enum.IsDefined(typeof(UiThemeMode), theme))
                    settings.Theme = theme;

                settings.Accent = UiSettings.NormalizeAccent(dto.Accent);
            }
            catch (Exception ex)
            {
                Logger.StartupWarn("UiSettings", $"설정 파일을 읽지 못해 기본값을 씁니다: {path} ({ex.Message})");
                return new UiSettings();
            }

            return settings;
        }

        public static bool Save(string path, UiSettings settings)
        {
            if (string.IsNullOrEmpty(path) || settings == null)
                return false;

            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);

                var dto = new Dto
                {
                    Language = settings.Language.ToString(),
                    Theme = settings.Theme.ToString(),
                    Accent = UiSettings.NormalizeAccent(settings.Accent)
                };
                File.WriteAllText(path, JsonConvert.SerializeObject(dto, Formatting.Indented));
                return true;
            }
            catch (Exception ex)
            {
                Logger.StartupWarn("UiSettings", $"설정 파일을 저장하지 못했습니다: {path} ({ex.Message})");
                return false;
            }
        }
    }
}
