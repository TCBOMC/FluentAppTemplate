using System;
using FluentAppTemplate.Models;
using FluentAppTemplate.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace FluentAppTemplate.Pages;

public sealed partial class SettingsPage : Page
{
    private readonly AppSettings _settings;
    private bool _ready;

    public LocalizationService Loc => LocalizationService.Instance;

    public string Version
    {
        get
        {
            var v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            if (v == null) return string.Empty;
            return v.Revision > 0
                ? $"{v.Major}.{v.Minor}.{v.Build}.{v.Revision}"
                : $"{v.Major}.{v.Minor}.{v.Build}";
        }
    }

    public SettingsPage()
    {
        _settings = AppSettings.Load();
        InitializeComponent();
        Loaded += OnSettingsPageLoaded;
        Loc.LanguageChanged += OnLanguageChanged;
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        Loc.LanguageChanged -= OnLanguageChanged;
        base.OnNavigatedFrom(e);
    }

    private void OnSettingsPageLoaded(object sender, RoutedEventArgs e)
    {
        _ready = false;

        // 先填充选项文本再设置选中项：否则选中项 Content 为空时，ComboBox 会显示空白
        ReloadThemeText();

        // 主题：0 跟随系统 / 1 浅色 / 2 深色
        themeMode.SelectedIndex = Math.Clamp(_settings.Theme, 0, 2);

        // 导航位置
        navigationLocation.SelectedIndex = _settings.IsLeftMode ? 0 : 1;

        // 启动时检查更新
        checkUpdatesToggle.IsOn = _settings.CheckForUpdates;

        // 语言列表
        languageMode.ItemsSource = Loc.Languages;
        string selected = string.IsNullOrEmpty(_settings.Language)
            ? LocalizationService.SystemLanguage
            : Loc.CurrentLanguage;
        foreach (var opt in Loc.Languages)
        {
            if (string.Equals(opt.Code, selected, System.StringComparison.OrdinalIgnoreCase))
            {
                languageMode.SelectedItem = opt;
                break;
            }
        }

        _ready = true;
    }

    private void themeMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready || themeMode.SelectedIndex < 0) return;
        (App.MainWindow as MainWindow)?.ApplyTheme(themeMode.SelectedIndex);
    }

    private void navigationLocation_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready || navigationLocation.SelectedIndex < 0) return;
        _settings.IsLeftMode = navigationLocation.SelectedIndex == 0;
        _settings.Save();
        ApplyNavigationMode(_settings.IsLeftMode);
    }

    private void checkUpdatesToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        _settings.CheckForUpdates = checkUpdatesToggle.IsOn;
        _settings.Save();
    }

    private void languageMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready || languageMode.SelectedItem is not LanguageOption opt) return;
        _settings.Language = opt.Code;
        _settings.Save();
        Loc.SetLanguage(opt.Code);
    }

    private void OnLanguageChanged(object sender, System.EventArgs e)
    {
        // 语言切换后刷新本页由代码设置的文本（x:Bind OneWay 项会自动刷新）
        ReloadThemeText();
        Bindings?.Update();
        (App.MainWindow as MainWindow)?.ApplyLocalizationToUI();
    }

    private void ReloadThemeText()
    {
        if (themeMode.Items.Count >= 3)
        {
            ((ComboBoxItem)themeMode.Items[0]).Content = Loc.Get("跟随系统");
            ((ComboBoxItem)themeMode.Items[1]).Content = Loc.Get("浅色");
            ((ComboBoxItem)themeMode.Items[2]).Content = Loc.Get("深色");
        }
        // 导航位置项的文本
        if (navigationLocation.Items.Count >= 2)
        {
            ((ComboBoxItem)navigationLocation.Items[0]).Content = Loc.Get("左侧");
            ((ComboBoxItem)navigationLocation.Items[1]).Content = Loc.Get("顶部");
        }
    }

    private static void ApplyNavigationMode(bool isLeftMode)
    {
        if (App.MainWindow is not MainWindow window) return;
        window.NavigationView.PaneDisplayMode = isLeftMode
            ? NavigationViewPaneDisplayMode.Auto
            : NavigationViewPaneDisplayMode.Top;
    }
}
