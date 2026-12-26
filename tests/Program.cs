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
Console.WriteLine("12 checks passed");
if (args.Contains("--live"))
    foreach (var file in new[] { "Weixin", "QQ", "wemeetapp", "cloudmusic", "Steam", "Feishu" })
    {
        var result = await Catalog.Resolve(file + ".exe", Catalog.Known(file + ".exe", "10"));
        Console.WriteLine(result);
    }
