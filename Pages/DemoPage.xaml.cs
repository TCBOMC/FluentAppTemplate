using FluentAppTemplate.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace FluentAppTemplate.Pages;

public sealed partial class DemoPage : Page
{
    public LocalizationService Loc => LocalizationService.Instance;

    public DemoPage()
    {
        InitializeComponent();
    }

    private void GreetButton_Click(object sender, RoutedEventArgs e)
    {
        string name = NameBox.Text.Trim();
        GreetOutput.Text = string.IsNullOrEmpty(name)
            ? Loc.Get("请先输入姓名")
            : L10n.Fmt("你好，{0}！", name);
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        NameBox.Text = string.Empty;
        GreetOutput.Text = Loc.Get("等待输入");
    }

    private void NoticeToggle_Toggled(object sender, RoutedEventArgs e)
    {
        DemoInfoBar.IsOpen = NoticeToggle.IsOn;
    }
}
