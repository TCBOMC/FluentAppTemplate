using System;
using System.IO;
using System.Text.Json;
using FluentAppTemplate.Services;

namespace FluentAppTemplate.Models;

public sealed class AppSettings
{
    public int Theme { get; set; } = 0;   // 0 = 跟随系统, 1 = 浅色, 2 = 深色
    public string Language { get; set; } = LocalizationService.SystemLanguage; // "" = 跟随系统
    public bool IsLeftMode { get; set; } = true; // true = 侧栏在左, false = 顶部
    public bool CheckForUpdates { get; set; } = true; // 启动时是否静默检查更新

    private static string SettingsDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FluentAppTemplate");

    private static string SettingsPath => Path.Combine(SettingsDir, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath));
                if (s != null)
                {
                    s.Theme = Math.Clamp(s.Theme, 0, 2);
                    s.Language ??= LocalizationService.SystemLanguage;
                    return s;
                }
            }
        }
        catch
        {
            // ignore corrupt settings
        }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(SettingsDir);
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(this,
                new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // ignore save failures
        }
    }
}
