using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using MindMoney.Application.Services;
using MindMoney.Desktop.Dialogs;

namespace MindMoney.Desktop.Services;

public sealed class AppEnvironment : IAppInfo
{
    public AppEnvironment()
    {
        // The environment override lets support/QA runs use an isolated copy of the
        // database (and is handy for portable installs) without touching real data.
        var overrideFolder = Environment.GetEnvironmentVariable("MINDMONEY_DATA_DIR");
        DataFolder = !string.IsNullOrWhiteSpace(overrideFolder)
            ? Path.GetFullPath(overrideFolder)
            : Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MindMoney");

        Directory.CreateDirectory(DataFolder);
        DatabasePath = Path.Combine(DataFolder, "mindmoney.db");
        SettingsPath = Path.Combine(DataFolder, "settings.json");
        LogsFolder = Path.Combine(DataFolder, "logs");
        Directory.CreateDirectory(LogsFolder);
    }

    public string DataFolder { get; }
    public string DatabasePath { get; }
    public string SettingsPath { get; }
    public string LogsFolder { get; }

    public string AppVersion =>
        typeof(AppEnvironment).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";
}

public sealed class SettingsService : ISettingsService
{
    private sealed class StoredSettings
    {
        public string Theme { get; set; } = "Light";
    }

    private readonly AppEnvironment _environment;
    private AppTheme _theme = AppTheme.Light;

    public SettingsService(AppEnvironment environment)
    {
        _environment = environment;
        Load();
    }

    public AppTheme Theme => _theme;

    public void SaveTheme(AppTheme theme)
    {
        _theme = theme;
        try
        {
            var json = JsonSerializer.Serialize(
                new StoredSettings { Theme = theme.ToString() },
                new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_environment.SettingsPath, json);
        }
        catch (IOException)
        {
            // Preferences are non-critical; keep the in-memory value.
        }
        catch (UnauthorizedAccessException)
        {
            // Same: never let a read-only settings file block the app.
        }
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(_environment.SettingsPath))
            {
                return;
            }

            var stored = JsonSerializer.Deserialize<StoredSettings>(
                File.ReadAllText(_environment.SettingsPath));
            if (stored is not null &&
                Enum.TryParse<AppTheme>(stored.Theme, ignoreCase: true, out var parsed))
            {
                _theme = parsed;
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            _theme = AppTheme.Light;
        }
    }
}

/// <summary>Static bridge so custom-painted controls can react to theme changes.</summary>
public static class ThemeHub
{
    public static event EventHandler? Changed;

    public static void NotifyChanged() => Changed?.Invoke(null, EventArgs.Empty);
}

public sealed class ThemeService : IThemeService
{
    private readonly ISettingsService _settings;
    private ResourceDictionary? _activeDictionary;

    public ThemeService(ISettingsService settings)
    {
        _settings = settings;
        Current = settings.Theme;
    }

    public AppTheme Current { get; private set; }

    public event EventHandler? ThemeChanged;

    public void Apply(AppTheme theme)
    {
        var app = System.Windows.Application.Current;
        if (app is not null)
        {
            var source = new Uri(
                theme == AppTheme.Dark
                    ? "Resources/Theme/DarkTheme.xaml"
                    : "Resources/Theme/LightTheme.xaml",
                UriKind.Relative);

            var dictionary = new ResourceDictionary { Source = source };
            if (_activeDictionary is not null)
            {
                app.Resources.MergedDictionaries.Remove(_activeDictionary);
            }

            app.Resources.MergedDictionaries.Insert(0, dictionary);
            _activeDictionary = dictionary;
        }

        var changed = Current != theme;
        Current = theme;
        _settings.SaveTheme(theme);

        if (changed)
        {
            ThemeChanged?.Invoke(this, EventArgs.Empty);
            ThemeHub.NotifyChanged();
        }
    }

    public void Toggle() => Apply(Current == AppTheme.Dark ? AppTheme.Light : AppTheme.Dark);
}

public sealed class ToastService : IToastService
{
    public event EventHandler<ToastMessage>? Shown;

    public void Show(string title, string message, ToastKind kind = ToastKind.Success)
        => Shown?.Invoke(this, new ToastMessage(title, message, kind));
}

public sealed class DialogService : IDialogService
{
    public bool Confirm(string title, string message)
        => Dialogs.AppDialog.Confirm(title, message);

    public void ShowInfo(string title, string message)
        => Dialogs.AppDialog.Info(title, message, AppDialogKind.Info);

    public void ShowError(string title, string message)
        => Dialogs.AppDialog.Info(title, message, AppDialogKind.Error);

    public void OpenFolder(string path)
    {
        if (!Directory.Exists(path))
        {
            return;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = $"\"{path}\"",
            UseShellExecute = true
        });
    }
}
