using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace AppUpdater;

public partial class SettingsWindow : Window
{
    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    readonly Preferences prefs;
    readonly Action apply;

    public SettingsWindow(MainWindow owner, Preferences settings, Action onChange)
    {
        Owner = owner;
        Resources = owner.Resources;
        prefs = settings;
        apply = onChange;
        InitializeComponent();
        Back.IsChecked = prefs.Background;
        Notify.IsChecked = prefs.Notify;
        using var key = Registry.CurrentUser.OpenSubKey(Run);
        Auto.IsChecked = key?.GetValue("AppUpdater") != null;
        Highlight();
    }

    void Highlight()
    {
        foreach (var button in Themes.Children.OfType<Button>())
        {
            bool active = (string)button.Content == prefs.Theme;
            button.SetResourceReference(BackgroundProperty, active ? "Accent" : "Soft");
            if (active) button.Foreground = Brushes.White;
            else button.SetResourceReference(ForegroundProperty, "Ink");
        }
    }

    void Finish(object sender, RoutedEventArgs e) => Close();

    void Theme(object sender, RoutedEventArgs e)
    {
        prefs.Theme = (string)((Button)sender).Content;
        apply();
        Highlight();
    }

    void Change(object sender, RoutedEventArgs e)
    {
        if (sender == Auto)
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(Run);
                if (Auto.IsChecked == true) key.SetValue("AppUpdater", $"\"{Environment.ProcessPath}\" --startup");
                else key.DeleteValue("AppUpdater", false);
            }
            catch (Exception ex) { Auto.IsChecked = !Auto.IsChecked; MessageBox.Show(this, ex.Message); }
            return;
        }
        prefs.Background = Back.IsChecked == true;
        prefs.Notify = Notify.IsChecked == true;
        apply();
    }
}
