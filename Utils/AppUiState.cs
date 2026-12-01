namespace JExporter
{
    /// <summary>AutoCAD 세션 동안 공유하는 화면 설정. 처음 쓸 때 ui-settings.json 에서 읽는다.</summary>
    public static class AppUiState
    {
        private static readonly UiSettings _settings = UiSettingsStore.Load(UiSettingsStore.DefaultPath);

        public static UiLanguage CurrentLanguage
        {
            get { return _settings.Language; }
            set { _settings.Language = value; }
        }

        public static UiThemeMode Theme
        {
            get { return _settings.Theme; }
            set { _settings.Theme = value; }
        }

        public static string Accent
        {
            get { return _settings.Accent; }
            set { _settings.Accent = UiSettings.NormalizeAccent(value); }
        }

        public static bool IsDark
        {
            get { return _settings.Theme == UiThemeMode.Dark; }
        }

        public static void Save()
        {
            UiSettingsStore.Save(UiSettingsStore.DefaultPath, _settings);
        }
    }
}
