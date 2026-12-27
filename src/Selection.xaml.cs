using System.Windows.Controls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Threading;
using Microsoft.Win32;
using System.Threading.Tasks;
using System.IO;

namespace AppUpdater;

public partial class Selection : Window
{
    readonly List<Candidate> items;
    public Selection(MainWindow owner, List<Candidate> candidates, bool review = false)
    {
        Owner = owner;
        Resources = owner.Resources;
        items = candidates;
        InitializeComponent();
        if (review)
        {
            Title = Heading.Text = "核对匹配结果";
            Accept.Content = "确认添加";
            Hint.Text = "仅添加已勾选的匹配项。取消不会修改列表。";
        }
        if (review && items.Count < 5) Filter.Visibility = Visibility.Collapsed;
        Search(this, new RoutedEventArgs());
    }
    double remainder;
    void ScrollCandidates(object sender, System.Windows.Input.MouseWheelEventArgs e)
    {
        var scroll = FindViewer(List);
        if (scroll == null) return;
        var lines = SystemParameters.WheelScrollLines;
        // This ListBox scrolls in items. Carry fractional steps across wheel events.
        remainder -= e.Delta * (lines < 0 ? scroll.ViewportHeight : lines) / 240.0;
        var steps = Math.Truncate(remainder);
        remainder -= steps;
        if (steps != 0) scroll.ScrollToVerticalOffset(scroll.VerticalOffset + steps);
        e.Handled = true;
    }

    static ScrollViewer? FindViewer(DependencyObject parent)
    {
        if (parent is ScrollViewer viewer) return viewer;
        for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
            if (FindViewer(System.Windows.Media.VisualTreeHelper.GetChild(parent, i)) is { } child) return child;
        return null;
    }

    void Changed(object sender, RoutedEventArgs e)
    {
        int n = items.Count(x => x.Enabled && x.Selected);
        Count.Text = $"显示 {List.Items.Count} / {items.Count} 个程序，已选 {n} 个" + (Filter.Visibility == Visibility.Visible ? "   ·   输入名称或路径筛选" : "");
        Accept.IsEnabled = n > 0;
    }
    void Search(object sender, RoutedEventArgs e)
    {
        if (List == null) return;
        List.ItemsSource = items.Where(x =>
            (x.Label + " " + x.File + " " + x.Detail).Contains(Filter.Text.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        Changed(sender, e);
    }
    void Confirm(object sender, RoutedEventArgs e) => DialogResult = true;
}

public partial class MainWindow
{
    CancellationTokenSource? scanToken;
    void CancelScan(object sender, RoutedEventArgs e) => scanToken?.Cancel();
    async Task Review(List<Candidate> chosen, CancellationToken token)
    {
        var pending = new List<Candidate>();
        var seen = new HashSet<string>(prefs.Apps.Select(x => x.Id), StringComparer.OrdinalIgnoreCase);
        CancelButton.Visibility = Visibility.Visible;
        foreach (var x in chosen)
        {
            token.ThrowIfCancellationRequested();
            Status.Text = $"正在匹配 {pending.Count + 1}/{chosen.Count} · {x.Name}";
            try
            {
                if (!File.Exists(x.File)) throw new FileNotFoundException("主程序不存在");
                var (item, version) = await Catalog.Resolve(x.File, null, x.Name);
                var check = VersionCheck.Read(item, version);
                string local = check.Local;
                var duplicate = !seen.Add(item.Id);
                string status = duplicate ? "重复，已跳过" : "匹配成功";
                pending.Add(new Candidate(item.File, item.Name, item.Id)
                {
                    Match = item,
                    Latest = version,
                    Enabled = !duplicate,
                    Selected = !duplicate,
                    Detail = item.Id == Catalog.WeGameId ? $"{status}   ·   本机 {local}   ·   仅支持在客户端检查" : $"{status}   ·   本机 {(local.Length == 0 ? "未知" : local)}   ·   {check.Source} {check.Latest}   ·   {check.Status}"
                });
            }
            catch (Exception e)
            {
                pending.Add(x with { Enabled = false, Selected = false, Detail = "未匹配 · " + e.Message });
            }
        }
        token.ThrowIfCancellationRequested();
        CancelButton.Visibility = Visibility.Collapsed;
        Status.Text = "等待确认匹配结果";
        if (new Selection(this, pending, true).ShowDialog() != true) { Status.Text = "已取消，未添加软件"; return; }
        var accepted = pending.Where(x => x.Enabled && x.Selected && x.Match != null && File.Exists(x.File)).ToList();
        foreach (var row in accepted)
        {
            prefs.Apps.Add(row.Match!);
            Evaluate(row.Match!, row.Latest);
        }
        if (accepted.Count > 0) { Save(); Render(); }
        Status.Text = $"已添加 {accepted.Count} 款 · 未添加 {pending.Count - accepted.Count} 款";
    }
    async void Folder(object sender, RoutedEventArgs e)
    {
        if (busy) return;
        var picker = new OpenFolderDialog { Title = "选择要扫描的文件夹" };
        if (picker.ShowDialog(this) != true || busy) return;
        busy = true; Actions.IsEnabled = false;
        using var source = new CancellationTokenSource();
        scanToken = source;
        CancelButton.Visibility = Visibility.Visible;
        Status.Text = "正在扫描子文件夹…";
        try
        {
            var files = await Task.Run(() => Catalog.Discover(picker.FolderName, source.Token));
            source.Token.ThrowIfCancellationRequested();
            CancelButton.Visibility = Visibility.Collapsed;

            if (files.Count == 0) { Status.Text = "未识别到主程序，可用「添加软件」手动选择"; return; }
            files = files.Select(x => prefs.Apps.Any(a => a.File.Equals(x.File, StringComparison.OrdinalIgnoreCase) ||
                a.Id.Equals(x.Id, StringComparison.OrdinalIgnoreCase)) ? x with { Enabled = false, Detail = "已添加" } : x).ToList();
            if (new Selection(this, files).ShowDialog() != true) { Status.Text = "已取消添加"; return; }
            await Review(files.Where(x => x.Selected).ToList(), source.Token);
        }
        catch (OperationCanceledException) { Status.Text = "已取消扫描"; }
        catch (Exception ex) { Status.Text = "扫描失败 · " + ex.Message; }
        finally { busy = false; Actions.IsEnabled = true; scanToken = null; CancelButton.Visibility = Visibility.Collapsed; }
    }
}