using System;
using FluentAppTemplate.Models;
using FluentAppTemplate.Services;
using Microsoft.UI.Xaml;

namespace FluentAppTemplate;

public partial class App : Application
{
    public static MainWindow MainWindow { get; private set; }

    public App()
    {
        InitializeComponent();
        UnhandledException += OnUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (s, e) => CrashLog.Write("AppDomain", e.ExceptionObject as Exception);
    }

    private static void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        CrashLog.Write("Xaml", e.Exception);
        e.Handled = true;
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            var service = new LocalizationService();
            Resources["Loc"] = service;
            service.Initialize(AppSettings.Load().Language);

            MainWindow = new MainWindow();
            MainWindow.Activate();
        }
        catch (Exception ex)
        {
            CrashLog.Write("OnLaunched", ex);
            throw;
        }
    }
}

internal static class CrashLog
{
    public static void Write(string stage, Exception ex)
    {
        try
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "FluentAppTemplate_crash.log");
            string text = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {stage}: {ex}\r\n";
            System.IO.File.AppendAllText(path, text);
        }
        catch
        {
            // ignore logging failure
        }
    }
}
