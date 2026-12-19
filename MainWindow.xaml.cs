using System;
using System.Collections.Generic;
using System.Linq;
using FluentAppTemplate.Models;
using FluentAppTemplate.Pages;
using FluentAppTemplate.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

namespace FluentAppTemplate;

public sealed partial class MainWindow : Window
{
    private readonly AppSettings _settings;

    public LocalizationService Loc => LocalizationService.Instance;

    public Frame RootFrame => rootFrame;

    public NavigationView NavigationView => NavigationViewControl;

    public MainWindow()
    {
        _settings = AppSettings.Load();
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(titleBar);
        RootGrid.RequestedTheme = ThemeToElement(_settings.Theme);
        RootGrid.ActualThemeChanged += (_, _) =>
            TitleBarHelper.ApplySystemThemeToCaptionButtons(this, RootGrid.ActualTheme);

        TitleBarHelper.ApplySystemThemeToCaptionButtons(this, RootGrid.ActualTheme);
        AppWindow.SetIcon("Assets/app.ico");

        // 恢复侧栏位置
        NavigationViewControl.PaneDisplayMode = _settings.IsLeftMode
            ? NavigationViewPaneDisplayMode.Auto
            : NavigationViewPaneDisplayMode.Top;

        ApplyLocalizationToUI();
    }

    private static ElementTheme ThemeToElement(int theme) => theme == 1 ? ElementTheme.Light
        : theme == 2 ? ElementTheme.Dark : ElementTheme.Default;

    private void RootGrid_Loaded(object sender, RoutedEventArgs e)
    {
        TitleBarHelper.ApplySystemThemeToCaptionButtons(this, RootGrid.ActualTheme);
        // 默认进入主页（Gallery 的启动行为）
        if (rootFrame.CurrentSourcePageType == null)
        {
            rootFrame.Navigate(typeof(HomePage));
            HomeItem.IsSelected = true;
        }
    }

    private void OnNavigationViewControlLoaded(object sender, RoutedEventArgs e)
    {
        // 预留：需要等导航控件加载完再做选择时使用
    }

    private void OnNavigationViewSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.IsSettingsSelected)
        {
            if (rootFrame.CurrentSourcePageType != typeof(SettingsPage))
                rootFrame.Navigate(typeof(SettingsPage));
            return;
        }

        var item = args.SelectedItemContainer;
        if (item == null) return;
        if (item == HomeItem && rootFrame.CurrentSourcePageType != typeof(HomePage))
            rootFrame.Navigate(typeof(HomePage));
        else if (item == DemoItem && rootFrame.CurrentSourcePageType != typeof(DemoPage))
            rootFrame.Navigate(typeof(DemoPage));
    }

    private void OnRootFrameNavigated(object sender, NavigationEventArgs e)
    {
        // 页面切换后的统一处理点（框架预留）
    }

    // ===== 标题栏搜索框（照官方 Gallery 的 AutoSuggestBox 实现）=====

    private sealed class SearchEntry
    {
        public string Title { get; init; } = "";
        public string Tag { get; init; } = "";

        // AutoSuggestBox 用 ToString() 显示建议项（与官方 ControlInfoDataItem 一致）
        public override string ToString() => Title;
    }

    private List<SearchEntry> SearchEntries => new()
    {
        new SearchEntry { Title = Loc.Get("主页"), Tag = "Home" },
        new SearchEntry { Title = Loc.Get("演示"), Tag = "Demo" },
        new SearchEntry { Title = Loc.Get("设置"), Tag = "Settings" },
    };

    private void OnControlsSearchBoxTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason != AutoSuggestionBoxTextChangeReason.UserInput) return;
        var query = sender.Text.Trim();
        var matches = string.IsNullOrEmpty(query)
            ? SearchEntries
            : SearchEntries.Where(e => e.Title.Contains(query, StringComparison.CurrentCultureIgnoreCase)).ToList();
        controlsSearchBox.ItemsSource = matches.Count > 0
            ? matches
            : new List<SearchEntry> { new SearchEntry { Title = Loc.Get("未找到结果"), Tag = "" } };
    }

    private void OnControlsSearchBoxQuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        var chosen = args.ChosenSuggestion as SearchEntry;
        if (chosen == null || string.IsNullOrEmpty(chosen.Tag))
        {
            var query = sender.Text.Trim();
            chosen = SearchEntries.FirstOrDefault(e =>
                e.Title.Equals(query, StringComparison.CurrentCultureIgnoreCase));
        }
        if (chosen == null || string.IsNullOrEmpty(chosen.Tag)) return;

        switch (chosen.Tag)
        {
            case "Home": NavigationViewControl.SelectedItem = HomeItem; break;
            case "Demo": NavigationViewControl.SelectedItem = DemoItem; break;
            case "Settings": NavigationViewControl.SelectedItem = NavigationViewControl.SettingsItem; break;
        }
        sender.Text = "";
    }

    private void CtrlF_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        controlsSearchBox.Focus(FocusState.Programmatic);
    }

    private void TitleBar_PaneToggleRequested(TitleBar sender, object args)
    {
        NavigationViewControl.IsPaneOpen = !NavigationViewControl.IsPaneOpen;
    }

    private void TitleBar_BackRequested(TitleBar sender, object args)
    {
        if (rootFrame.CanGoBack) rootFrame.GoBack();
    }

    /// <summary>语言切换后由设置页调用：刷新框架层文本，各页面通过 Loc 索引器自动刷新。</summary>
    internal void ApplyLocalizationToUI()
    {
        HomeItem.Content = Loc.Get("主页");
        DemoItem.Content = Loc.Get("演示");
        // AutoSuggestBox 的 PlaceholderText 是 x:Bind（一次性绑定），语言切换后需手动刷新
        controlsSearchBox.PlaceholderText = Loc.Get("搜索页面");
        controlsSearchBox.ItemsSource = null;
    }

    /// <summary>主题切换后由设置页调用。</summary>
    internal void ApplyTheme(int theme)
    {
        _settings.Theme = theme;
        RootGrid.RequestedTheme = ThemeToElement(theme);
        TitleBarHelper.ApplySystemThemeToCaptionButtons(this, RootGrid.ActualTheme);
        _settings.Save();
    }

    internal int CurrentTheme => _settings.Theme;
}
