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
    public Selection(MainWindow owner, List<Candidate> candidates)
    {
        Owner = owner;
        Resources = owner.Resources;
        items = candidates;
        InitializeComponent();
        ShowAll.IsChecked = !items.Any(x => x.Recommended);
        Search(this, new RoutedEventArgs());
        Changed(this, new RoutedEventArgs());
    }
    void Changed(object sender, RoutedEventArgs e)
    {
        int n = items.Count(x => x.Selected);
        Count.Text = $"显示 {List.Items.Count} / {items.Count} 个程序，已选 {n} 个   ·   输入名称或路径筛选";
        Accept.IsEnabled = n > 0;
    }
    void Search(object sender, RoutedEventArgs e)
    {
        if (List == null) return;
        List.ItemsSource = items.Where(x => (ShowAll.IsChecked == true || x.Recommended || Filter.Text.Trim().Length > 0) &&
            (x.Label + " " + x.File).Contains(Filter.Text.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        Changed(sender, e);
    }
    void Confirm(object sender, RoutedEventArgs e) => DialogResult = true;
}

public partial class MainWindow
{
    CancellationTokenSource? scanToken;
    void CancelScan(object sender, RoutedEventArgs e) => scanToken?.Cancel();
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
            files.RemoveAll(x => prefs.Apps.Any(a => a.File.Equals(x.File, StringComparison.OrdinalIgnoreCase)));
            if (files.Count == 0) { Status.Text = "没有发现新的可执行文件"; return; }
            if (new Selection(this, files).ShowDialog() != true) { Status.Text = "已取消添加"; return; }
            var chosen = files.Where(x => x.Selected).ToList();
            int added = 0, duplicates = 0, failed = 0;
            CancelButton.Visibility = Visibility.Visible;
            foreach (var x in chosen)
            {
                if (source.IsCancellationRequested) break;
                Status.Text = $"正在匹配 {added + duplicates + failed + 1}/{chosen.Count} · {x.Name}";
                try
                {
                    if (!File.Exists(x.File)) throw new FileNotFoundException();
                    var (item, version) = await Catalog.Resolve(x.File);
                    if (source.IsCancellationRequested) break;
                    if (prefs.Apps.Any(a => a.Id.Equals(item.Id, StringComparison.OrdinalIgnoreCase))) { duplicates++; continue; }
                    prefs.Apps.Add(item); Evaluate(item, version); added++;
                }
                catch (Exception) { failed++; }
            }
            if (added > 0) { Save(); Render(); }
            Status.Text = $"已添加 {added} 款 · 重复 {duplicates} 款 · 未匹配 {failed} 款 · 未处理 {chosen.Count - added - duplicates - failed} 款";
            Ready();
        }
        catch (OperationCanceledException) { Status.Text = "已取消扫描"; }
        catch (Exception ex) { Status.Text = "扫描失败 · " + ex.Message; }
        finally { busy = false; Actions.IsEnabled = true; scanToken = null; CancelButton.Visibility = Visibility.Collapsed; }
    }
}