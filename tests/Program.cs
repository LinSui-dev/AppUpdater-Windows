using AppUpdater;
using System;
using System.Linq;
static void Check(bool ok) { if (!ok) throw new Exception("Check failed"); }
Check(Catalog.Compare("1.9", "1.10") < 0);
Check(Catalog.Compare("v1.0", "1.0.0") == 0);
Check(Catalog.Compare("1.0-beta", "1") == null);
Check(Catalog.Compare("", "1") == null);
Check(Catalog.Compare("4.1", "3.9") > 0);
Check(Catalog.Known("QQ.exe", "9.9.1") == "Tencent.QQ.NT");
Check(Catalog.Known("WeChat.exe", "3.9") == "Tencent.WeChat");
Check(Catalog.Parse("x", "Found Foo [A.B]\r\nVersion\r\n----------\r\n1.0\r\n0.9", "A.B").Latest == "1.0");
try { Catalog.Parse("x", "unknown", null); throw new Exception(); } catch (System.IO.InvalidDataException) { }
var prefs = new Preferences();
prefs.MarkSent("foo", "2");
var restored = System.Text.Json.JsonSerializer.Deserialize<Preferences>(System.Text.Json.JsonSerializer.Serialize(prefs))!;
Check(restored.AlreadySent("foo", "2"));
Check(!restored.AlreadySent("foo", "3"));
Check(!restored.AlreadySent("bar", "2"));
Check(!VersionCheck.Compare("Tencent.WeChat.Universal", "4.2.1.57", "4.2.2.13", null).Notify);
Check(VersionCheck.Compare("Tencent.QQ.NT", "9.9.18.33800", "9.9.38.55173", null).Update);
Check(Catalog.SteamBuild("\"win64\" { \"version\" \"1782866176\" }") == "1782866176");
Check(Catalog.Parse("x", "Found Foo [A.B]\nVersion\n----------\n2.0-beta\n1.9", "A.B").Latest == "1.9");
Check(Catalog.DisplayName("Tencent.WeChat.Universal", "Weixin") == "微信");
Check(Catalog.DisplayName("Tencent.TencentMeeting", "Tencent Meeting") == "腾讯会议");
Check(Catalog.DisplayName("ByteDance.Feishu", "Feishu") == "飞书");
Check(Catalog.Known("obs64.exe", "") == "OBSProject.OBSStudio");
Check(new[] { "Uninstall", "unins000", "CrashpadHandler", "WeixinUpdate", "ABChelper64", "QtWebEngineProcess" }.All(Catalog.Auxiliary));
Check(!VersionCheck.Compare(Catalog.WeGameId, "1", "2", null).Update);
Check(!Catalog.IsWeGame(Environment.ProcessPath!));
Check(VersionCheck.Compare("Alibaba.Quark", "7.6", "7.7", "7.8").Latest == "7.8");
Check(VersionCheck.Compare("Google.Chrome", "2", "4", "3").Update);
Check(!VersionCheck.Compare("Google.Chrome", "2", "4", "2").Notify);
Check(!VersionCheck.Compare("Google.Chrome", "2", "4", "1").Notify);
Check(!VersionCheck.Compare("Google.Chrome", "2", "4", "3-beta").Notify);
Check(!VersionCheck.Compare("Tencent.QQ.NT", "1", "2", null).Notify);
Check(!VersionCheck.SameProduct("Chrome", "Google", "Chrome", "Other"));
Check(!VersionCheck.SameProduct("Chrome", "Google", "Other", "Google"));
Check(VersionCheck.Compare("demo", "2", "3", null).Status == "需要更新");
Check(VersionCheck.Compare("demo", "2", "2", null).Status == "无需更新");
Check(VersionCheck.Compare("demo", "3", "2", null).Status == "无需更新");
Check(VersionCheck.Compare("demo", "2", "", null).Status == "—");
Check(VersionCheck.Compare("demo", "2", "4", "3").Notify);
Check(VersionCheck.Compare("demo", "2", "4", "3-beta").Update);
Console.WriteLine("37 checks passed");
if (args.Contains("--local"))
{
    foreach (var a in Preferences.Load().Apps)
    {
        var r = await Catalog.Resolve(a.File, a.Id);
        var local = Catalog.Local(a.File);
        var check = VersionCheck.Read(r.App, r.Latest); Console.WriteLine($"{r.App.Id} {local} -> {check.Latest} {check.Source} {check.Status} cache={VersionCheck.Staged(r.App)}");
    }
}
if (args.Contains("--live"))
    foreach (var file in new[] { "Weixin", "QQ", "wemeetapp", "cloudmusic", "Feishu" })
    {
        var result = await Catalog.Resolve(file + ".exe", Catalog.Known(file + ".exe", "10"));
        Console.WriteLine(result);
    }

if (args.Contains("--scan"))
{
    var root = args[Array.IndexOf(args, "--scan") + 1];
    var list = Catalog.Discover(root, default);
    Console.WriteLine($"Candidates {list.Count}: " + string.Join(", ", list.Select(x => x.Name)));
    foreach (var item in list.Where(x => x.Id != null).DistinctBy(x => x.Id))
    {
        if (args.Contains("--match"))
        {
            try { var resolved = await Catalog.Resolve(item.File); Console.WriteLine($"{item.Name} => {resolved.App.Name} {resolved.Latest}"); }
            catch (Exception ex) { Console.WriteLine($"{item.Name} failed: {ex.Message}"); }
            continue;
        }
        if (item.Id == Catalog.WeGameId)
        {
            var wg = await Catalog.Resolve(item.File);
            Check(wg.App.Id == Catalog.WeGameId && wg.Latest == "");
            Console.WriteLine($"WeGame {Catalog.Local(item.File)}");
        }
        if (item.Id == "Tencent.TencentMeeting") Console.WriteLine(await Catalog.Resolve(item.File));
        Console.WriteLine(item.Id);
    }
    Check(list.Select(x => x.File).Distinct().Count() == list.Count);
    Check(list.All(x => !x.Selected));
    try { Catalog.Discover(root, new System.Threading.CancellationToken(true)); throw new Exception(); } catch (OperationCanceledException) { }
}