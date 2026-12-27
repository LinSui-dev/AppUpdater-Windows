using AppUpdater;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Reflection;

class Smoke
{
    [STAThread]
    static void Main(string[] args)
    {
        var app = new Application();
        var w = new MainWindow();
        if (w.WindowState != WindowState.Maximized || w.Icon == null) throw new Exception("默认窗口或图标异常");
        var flags = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.NonPublic;
        var prefs = (Preferences)typeof(MainWindow).GetField("prefs", flags).GetValue(w);
        var original = prefs.Apps.ToArray();
        prefs.Apps.Clear();
        prefs.Background = false;
        void Call(string name, params object[] parameters) => typeof(MainWindow).GetMethod(name, flags).Invoke(w, parameters);
        void Snapshot(string name, Window window = null, int width = 760, int height = 540)
        {
            var root = (Panel)(window ?? w).Content;
            root.Background = w.Background;
            root.Measure(new Size(width, height)); root.Arrange(new Rect(0, 0, width, height)); root.UpdateLayout();
            var bmp = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(root);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            Directory.CreateDirectory("artifacts");
            using var file = File.Create("artifacts/" + name + ".png");
            png.Save(file);
        }
        prefs.Theme = "浅色"; Call("Paint"); Call("Render"); Snapshot("empty");
        if (Array.IndexOf(args, "--preview") >= 0)
        {
            foreach (var entry in original)
            {
                var found = System.Threading.Tasks.Task.Run(() => Catalog.Resolve(entry.File, entry.Id)).GetAwaiter().GetResult();
                prefs.Apps.Add(found.App);
                Call("Evaluate", found.App, found.Latest);
            }
            Call("Render"); ((TextBlock)w.FindName("Status")).Text = $"上次检查 {DateTime.Now:HH:mm}"; Snapshot("library-light", null, 1440, 990);
            prefs.Theme = "深色"; Call("Paint"); Snapshot("library-dark", null, 1440, 990);
            Snapshot("library-narrow", null, 700, 660);
            w.Close(); return;
        }
        var a = new Entry(args.Length == 1 ? args[0] : Environment.ProcessPath, Catalog.WeGameId, "WeGame");
        var b = new Entry(Environment.ProcessPath, "test.two", "示例应用");
        prefs.Apps.Add(b); prefs.Apps.Add(a);
        Call("Evaluate", a, ""); Call("Evaluate", b, "2.0");
        prefs.Theme = "深色"; Call("Paint"); Call("Render");
        var rows = (StackPanel)w.FindName("Rows");
        if (rows.Children.Count != 2 || !Equals(((Border)rows.Children[0]).Tag, b)) throw new Exception("排序错误");
        var manual = (Grid)((Border)rows.Children[1]).Child;
        if (args.Length == 1 && ((Button)((StackPanel)manual.Children[0]).Children[0]).Content.ToString() != "打开 WeGame")
            throw new Exception("缺少 WeGame 检查入口");
        Snapshot("wide", null, 1600, 900);
        if (rows.ActualWidth < 1500) throw new Exception("列表仍有限宽");
        Snapshot("list");
        w.ShowInTaskbar = false; w.Opacity = 0; w.Show();
        var trial = new Preferences { Theme = "深色" };
        int changes = 0;
        var settings = new SettingsWindow(w, trial, () => changes++) { Opacity = 0 };
        settings.Show();
        var themes = (System.Windows.Controls.Primitives.UniformGrid)settings.FindName("Themes");
        if (((Button)themes.Children[2]).Background != w.Resources["Accent"]) throw new Exception("主题高亮失败");
        Snapshot("settings", settings, 392, 332);
        ((Button)themes.Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (trial.Theme != "浅色" || changes != 1) throw new Exception("主题应用失败");
        settings.Close();
        var dialog = new Selection(w, [new Candidate("test.exe", "测试软件", "Example.Test")]);
        var list = (ListBox)dialog.FindName("List");
        ((TextBox)dialog.FindName("Filter")).Text = "missing";
        if (list.Items.Count != 0) throw new Exception("搜索未过滤");
        ((TextBox)dialog.FindName("Filter")).Text = "test";
        if (list.Items.Count != 1) throw new Exception("搜索未恢复");
        dialog.Close();
        var match = new Candidate(@"D:\Apps\WeMeet\WeMeetApp.exe", "腾讯会议", "Tencent.TencentMeeting")
        {
            Selected = true,
            Detail = "匹配成功   ·   本机 3.50.0.441   ·   发布 3.50.0.441"
        };
        var failed = new Candidate(@"D:\Apps\Example.exe", "示例软件", null)
        {
            Enabled = false,
            Detail = "未匹配 · 未找到唯一匹配或软件源不可用"
        };
        var review = new Selection(w, [match, failed], true);
        Snapshot("review", review);
        if (!((Button)review.FindName("Accept")).IsEnabled) throw new Exception("有效匹配不可选");
        review.Opacity = 0;
        review.Dispatcher.InvokeAsync(() => review.DialogResult = false);
        if (review.ShowDialog() != false || prefs.Apps.Count != 2) throw new Exception("取消失败");
        var invalid = new Selection(w, [failed], true);
        if (((Button)invalid.FindName("Accept")).IsEnabled) throw new Exception("失败项可提交");
        invalid.Close();
        ScrollViewer FindScroll(DependencyObject o)
        {
            if (o is ScrollViewer v) return v;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++)
            {
                var child = FindScroll(VisualTreeHelper.GetChild(o, i));
                if (child != null) return child;
            }
            return null;
        }
        void Wheel(ScrollViewer viewer, double expected)
        {
            var args = new System.Windows.Input.MouseWheelEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, -120)
            {
                RoutedEvent = UIElement.PreviewMouseWheelEvent,
                Source = viewer
            };
            viewer.RaiseEvent(args); viewer.UpdateLayout();
            if (Math.Abs(viewer.VerticalOffset - expected) > 0.1) throw new Exception($"滚动偏移异常 {viewer.VerticalOffset}, 预期 {expected}");
            Console.WriteLine($"Wheel: {viewer.VerticalOffset} / {viewer.ScrollableHeight}");
        }

        var many = new System.Collections.Generic.List<Candidate>();
        for (int i = 0; i < 80; i++)
        {
            prefs.Apps.Add(new Entry(Environment.ProcessPath, "app" + i, "软件 " + i));
            many.Add(new Candidate("sample.exe", "软件 " + i, null));
        }
        Call("Render"); w.UpdateLayout(); Wheel(FindScroll(rows.Parent), 24);
        var body = (ScrollViewer)w.FindName("Body");
        var offset = body.VerticalOffset;
        for (int i = 0; i < 2; i++)
        {
            bool opened = false;
            w.Dispatcher.InvokeAsync(() =>
            {
                foreach (Window child in w.OwnedWindows)
                    if (child is SettingsWindow popup)
                    {
                        opened = true;
                        ((Button)popup.FindName("Done")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        break;
                    }
            }, System.Windows.Threading.DispatcherPriority.Loaded);
            Call("OpenSettings", w, new RoutedEventArgs());
            if (!opened || !body.IsVisible || Math.Abs(body.VerticalOffset - offset) > 0.1) throw new Exception("弹窗未正确保留列表");
        }
        var longList = new Selection(w, many) { Opacity = 0, ShowInTaskbar = false };
        longList.Show(); longList.UpdateLayout();
        Wheel(FindScroll((ListBox)longList.FindName("List")), Math.Floor((SystemParameters.WheelScrollLines < 0 ? FindScroll((ListBox)longList.FindName("List")).ViewportHeight : SystemParameters.WheelScrollLines) / 2.0)); longList.Close();
        w.Close();
        Console.WriteLine("Window smoke passed");
    }
}
