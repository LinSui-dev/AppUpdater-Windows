using System;
using System.Diagnostics;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace AppUpdater;

public partial class MainWindow : Window
{
    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    readonly Preferences prefs = Preferences.Load();
    readonly Forms.NotifyIcon tray = new() { Text = "软件更新管家", Icon = System.Drawing.SystemIcons.Application };
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromHours(6) };
    readonly Dictionary<Entry, (string Text, bool Update, string Latest)> results = [];
    bool busy, exit;

    [STAThread]
    public static void Main(string[] args)
    {
        using var mutex = new System.Threading.Mutex(true, @"Local\AppUpdater.Desktop", out bool first);
        using var signal = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, @"Local\AppUpdater.Show");
        if (!first) { if (!args.Contains("--startup")) signal.Set(); return; }
        try
        {
            var app = new Application();
            var window = new MainWindow();
            var handle = System.Threading.ThreadPool.RegisterWaitForSingleObject(signal, (_, _) => window.Dispatcher.InvokeAsync(window.Open), null, -1, false);
            app.Startup += async (_, _) =>
            {
                bool silent = args.Contains("--startup");
                if (!silent) window.Open();
                await window.Scan();
            };
            app.Run();
            handle.Unregister(null);
        }
        catch (Exception e) { MessageBox.Show(e.Message, "无法启动软件更新管家"); }
        GC.KeepAlive(mutex);
    }

    public MainWindow()
    {
        InitializeComponent();
        Paint();
        Back.IsChecked = prefs.Background;
        Notify.IsChecked = prefs.Notify;
        Auto.IsChecked = Registry.CurrentUser.OpenSubKey(Run)?.GetValue("AppUpdater") != null;
        tray.ContextMenuStrip = new Forms.ContextMenuStrip();
        tray.ContextMenuStrip.Items.Add("打开软件更新管家", null, (_, _) => Open());
        tray.ContextMenuStrip.Items.Add("退出", null, (_, _) => Quit());
        tray.DoubleClick += (_, _) => Open();
        tray.BalloonTipClicked += (_, _) => Open();
        tray.Visible = true;
        Closing += (_, e) => { if (!exit && prefs.Background) { e.Cancel = true; Hide(); } };
        Closed += (_, _) => { timer.Stop(); tray.Dispose(); SystemEvents.UserPreferenceChanged -= ColorsChanged; };
        SystemEvents.UserPreferenceChanged += ColorsChanged;
        timer.Tick += async (_, _) => await Scan();
        timer.IsEnabled = prefs.Background;
        Render();
    }

    void Open() { Show(); WindowState = WindowState.Normal; Activate(); }
    void Quit() { exit = true; Close(); }
    void ColorsChanged(object sender, UserPreferenceChangedEventArgs e) => Dispatcher.InvokeAsync(Paint);
    void Paint()
    {
        bool dark = prefs.Theme == "深色" || (prefs.Theme == "跟随系统" &&
            Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is 0);
        void ColorFor(string key, string light, string night) => Resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(dark ? night : light));
        ColorFor("Paper", "#FAFBFD", "#161922");
        ColorFor("Ink", "#172237", "#F4F6FF");
        ColorFor("Soft", "#E6EDF8", "#30384A");
        ColorFor("Muted", "#51627B", "#B9C7DD");
        ColorFor("Accent", "#245DCD", "#3267D2");
        foreach (var button in Themes.Children.OfType<Button>())
        {
            bool active = (string)button.Content == prefs.Theme;
            button.SetResourceReference(BackgroundProperty, active ? "Accent" : "Soft");
            if (active) button.Foreground = Brushes.White;
            else button.SetResourceReference(ForegroundProperty, "Ink");
        }
    }
    void Save() { try { prefs.Save(); } catch (Exception e) { MessageBox.Show("保存失败，重启后可能丢失更改。\n" + e.Message); } }
    void Theme(object sender, RoutedEventArgs e) { prefs.Theme = (string)((Button)sender).Content; Paint(); Save(); }
    void Change(object sender, RoutedEventArgs e)
    {
        if (sender == Auto) try
            {
                using var key = Registry.CurrentUser.CreateSubKey(Run);
                if (Auto.IsChecked == true) key.SetValue("AppUpdater", $"\"{Environment.ProcessPath}\" --startup");
                else key.DeleteValue("AppUpdater", false);
            }
            catch (Exception ex) { Auto.IsChecked = !Auto.IsChecked; MessageBox.Show(ex.Message); }
        timer.IsEnabled = prefs.Background = Back.IsChecked == true;
        prefs.Notify = Notify.IsChecked == true;
        Save();
    }
    void Toggle(object sender, RoutedEventArgs e)
    {
        bool settings = Settings.Visibility != Visibility.Visible;
        Settings.Visibility = settings ? Visibility.Visible : Visibility.Collapsed;
        Library.Visibility = Actions.Visibility = Summary.Visibility = settings ? Visibility.Collapsed : Visibility.Visible;
        TitleText.Text = settings ? "设置" : "我的软件";
        Options.Content = settings ? "返回" : "设置";
    }
    void GetTool(object sender, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo("https://apps.microsoft.com/detail/9nblggh4nns1") { UseShellExecute = true }); }
        catch { MessageBox.Show("请在 Microsoft Store 安装应用安装程序。"); }
    }
    bool Ready()
    {
        bool ok = Catalog.Tool != null;
        Install.Visibility = ok ? Visibility.Collapsed : Visibility.Visible;
        if (!ok) Status.Text = "请先安装 WinGet（应用安装程序），再刷新。";
        return ok;
    }
    async void Add(object sender, RoutedEventArgs e)
    {
        if (busy) return;
        Ready();
        var picker = new OpenFileDialog { Filter = "应用程序 (*.exe)|*.exe", Title = "选择要管理的软件主程序" };
        if (picker.ShowDialog(this) != true || busy) return;
        var file = picker.FileName;
        if (!file.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return;
        busy = true; Actions.IsEnabled = false; Status.Text = "正在匹配 WinGet 软件源…";
        try
        {
            var (item, latest) = await Catalog.Resolve(file);
            if (prefs.Apps.Any(a => a.Id == item.Id)) { Status.Text = "这款软件已添加"; return; }
            Status.Text = "已取消添加";
            if (MessageBox.Show(this, $"请确认所选文件对应 {item.Name}（{item.Id}）\n\n{file}\n发布版本 {latest}", "添加软件", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            prefs.Apps.Add(item);
            Evaluate(item, latest);
            Save(); Render(); Status.Text = "已添加 " + item.Name;
        }
        catch (Exception ex) { Status.Text = "暂时无法添加 · " + ex.Message; }
        finally { busy = false; Actions.IsEnabled = true; }
    }

    void Evaluate(Entry item, string latest)
    {
        string local = Catalog.Local(item.File).Split('+')[0];
        int? diff = Catalog.Compare(local, latest);
        bool offer = Catalog.CanOffer(item.Id, local, latest);
        string label = diff switch { null => "无法比较", < 0 => "可更新", 0 => "已是最新", _ => "本机版本较高" };
        if (diff < 0 && !offer) label = "公开版较高 · 请以微信内检查为准";
        if (item.Id == "Valve.Steam") label += " · 客户端构建";
        results[item] = ($"{label}    {(local == "" ? "未知" : local)}    →    {latest}", offer, latest);
    }
    async void Refresh(object sender, RoutedEventArgs e) => await Scan();
    async Task Scan()
    {
        if (busy) return;
        Ready();
        busy = true; Actions.IsEnabled = false; Status.Text = "正在检查更新…";
        try
        {
            foreach (var item in prefs.Apps.ToArray())
            {
                if (!File.Exists(item.File)) { results[item] = ("文件不存在，请移除后重新添加", false, ""); continue; }
                try
                {
                    var (resolved, latest) = await Catalog.Resolve(item.File, item.Id);
                    if (resolved.Id != item.Id)
                    {
                        if (prefs.Apps.Any(x => x.Id == resolved.Id))
                        {
                            results[item] = ("与已有软件重复，请移除本项", false, "");
                            continue;
                        }
                        results.Remove(item);
                        prefs.Apps[prefs.Apps.IndexOf(item)] = resolved;
                        Save();
                    }
                    Evaluate(resolved.Id == item.Id ? item : resolved, latest);
                }
                catch (Exception e) { results[item] = ("检测失败 · " + e.Message, false, ""); }
            }
            Render();
            Status.Text = $"上次检查 {DateTime.Now:HH:mm}";
            Ready();
            var fresh = prefs.Apps.Where(a => results[a].Update && !prefs.AlreadySent(a.Id, results[a].Latest)).ToList();
            if (prefs.Notify && fresh.Count > 0)
            {
                tray.ShowBalloonTip(5000, $"{fresh.Count} 款软件可更新", string.Join("、", fresh.Select(a => a.Name).Take(4)), Forms.ToolTipIcon.Info);
                foreach (var a in fresh) prefs.MarkSent(a.Id, results[a].Latest);
                Save();
            }
        }
        catch (Exception e) { Status.Text = e.Message; }
        finally { busy = false; Actions.IsEnabled = true; }
    }

    void Render()
    {
        Rows.Children.Clear();
        Empty.Visibility = prefs.Apps.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        Summary.Text = $"已管理 {prefs.Apps.Count} 款   ·   {results.Values.Count(v => v.Update)} 款可更新";
        foreach (var app in prefs.Apps.OrderByDescending(a => results.GetValueOrDefault(a).Update))
        {
            var state = results.GetValueOrDefault(app);
            var row = new DockPanel { Margin = new Thickness(0, 14, 0, 14) };
            Button Action(string label, RoutedEventHandler action)
            {
                var b = new Button { Content = label, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
                b.Click += action; DockPanel.SetDock(b, Dock.Right); row.Children.Add(b); return b;
            }
            Action("移除", (_, _) =>
            {
                if (busy) { Status.Text = "请等待检查完成"; return; }
                prefs.Apps.Remove(app); results.Remove(app); Save(); Render();
            });
            if (state.Update)
            {
                var go = Action("去更新", (_, _) =>
                {
                    try
                    {
                        if (!app.File.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || !File.Exists(app.File)) throw new IOException();
                        Process.Start(new ProcessStartInfo(app.File) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(app.File)! });
                        Status.Text = "请在原软件中检查更新，若无更新入口请自行更新。";
                    }
                    catch { MessageBox.Show("无法打开软件，请自行更新。"); }
                });
                go.SetResourceReference(BackgroundProperty, "Accent"); go.Foreground = Brushes.White;
            }
            var icon = new Image { Width = 44, Height = 44, Margin = new Thickness(0, 0, 16, 0) };
            try
            {
                using var ico = System.Drawing.Icon.ExtractAssociatedIcon(app.File);
                if (ico != null) icon.Source = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(ico.Handle, Int32Rect.Empty, System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
            }
            catch { }
            row.Children.Add(icon);
            var info = new StackPanel { ToolTip = app.Id + "\n" + app.File };
            info.Children.Add(new TextBlock { Text = app.Name, FontSize = 17, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
            var detail = new TextBlock { Text = state.Text ?? "等待检查", Margin = new Thickness(0, 5, 0, 0), TextWrapping = TextWrapping.Wrap };
            detail.SetResourceReference(ForegroundProperty, "Muted"); info.Children.Add(detail);
            row.Children.Add(info); Rows.Children.Add(row);
        }
    }
}
