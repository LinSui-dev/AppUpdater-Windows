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
        prefs.Apps.Clear();
        prefs.Background = false;
        void Call(string name, params object[] parameters) => typeof(MainWindow).GetMethod(name, flags).Invoke(w, parameters);
        void Snapshot(string name, Window window = null)
        {
            var root = (Panel)(window ?? w).Content;
            root.Background = w.Background;
            root.Measure(new Size(760, 540)); root.Arrange(new Rect(0, 0, 760, 540)); root.UpdateLayout();
            var bmp = new RenderTargetBitmap(760, 540, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(root);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            Directory.CreateDirectory("artifacts");
            using var file = File.Create("artifacts/" + name + ".png");
            png.Save(file);
        }
        prefs.Theme = "浅色"; Call("Paint"); Call("Render"); Snapshot("empty");
        var a = new Entry(args.Length==1?args[0]:Environment.ProcessPath, Catalog.WeGameId, "WeGame");
        var b = new Entry(Environment.ProcessPath, "test.two", "示例应用");
        prefs.Apps.Add(a); prefs.Apps.Add(b);
        Call("Evaluate", a, ""); Call("Evaluate", b, "2.0");
        prefs.Theme = "深色"; Call("Paint"); Call("Render");
        var rows = (StackPanel)w.FindName("Rows");
        if (rows.Children.Count != 3 || ((TextBlock)((StackPanel)((DockPanel)rows.Children[0]).Children[^1]).Children[0]).Text != b.Name)
            throw new Exception("排序错误");
        if (args.Length==1 && ((Button)((DockPanel)rows.Children[2]).Children[1]).Content.ToString()!="打开 WeGame")
            throw new Exception("缺少 WeGame 检查入口");
        Snapshot("list");
        Call("Toggle", w, new RoutedEventArgs()); Snapshot("settings");
        var themes = (StackPanel)w.FindName("Themes");
        if (((Button)themes.Children[2]).Background != w.Resources["Accent"]) throw new Exception("主题高亮失败");
        w.ShowInTaskbar = false; w.Opacity = 0; w.Show();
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
        Call("Toggle", w, new RoutedEventArgs());
        var many = new System.Collections.Generic.List<Candidate>();
        for (int i = 0; i < 80; i++)
        {
            prefs.Apps.Add(new Entry(Environment.ProcessPath, "app" + i, "软件 " + i));
            many.Add(new Candidate("sample.exe", "软件 " + i, null));
        }
        Call("Render"); w.UpdateLayout(); Wheel(FindScroll(rows.Parent), 24);
        var longList = new Selection(w, many) { Opacity = 0, ShowInTaskbar = false };
        longList.Show(); longList.UpdateLayout();
        Wheel(FindScroll((ListBox)longList.FindName("List")), Math.Floor((SystemParameters.WheelScrollLines < 0 ? FindScroll((ListBox)longList.FindName("List")).ViewportHeight : SystemParameters.WheelScrollLines) / 2.0)); longList.Close();
        w.Close();
        Console.WriteLine("Window smoke passed");
    }
}
