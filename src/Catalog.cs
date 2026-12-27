using System;
using System.IO;
using Microsoft.Win32;
using System.Net.Http;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppUpdater;

public record Entry(string File, string Id, string Name);
public class Preferences
{
    public List<Entry> Apps { get; set; } = [];
    public HashSet<string> Sent { get; set; } = [];
    public bool AlreadySent(string id, string version) => Sent.Contains(id + "@" + version);
    public void MarkSent(string id, string version) => Sent.Add(id + "@" + version);
    public bool Notify { get; set; } = true;
    public bool Background { get; set; }
    public string Theme { get; set; } = "跟随系统";
    static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AppUpdater");
    static readonly string Config = Path.Combine(Folder, "settings.json");
    public static Preferences Load() => File.Exists(Config) ?
        JsonSerializer.Deserialize<Preferences>(File.ReadAllText(Config)) ?? throw new InvalidDataException() : new();
    public void Save()
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Config + ".tmp", JsonSerializer.Serialize(this));
        File.Move(Config + ".tmp", Config, true);
    }
}

public record Candidate(string File, string Name, string? Id)
{
    public bool Selected { get; set; }
    public bool Enabled { get; init; } = true;
    public string Detail { get; init; } = "";
    public Entry? Match { get; init; }
    public string Latest { get; init; } = "";
    public string Label => Id == Catalog.WeGameId ? "WeGame   ·   腾讯客户端" : Id == null ? Name : $"{Name}   ·   {Id}";
}

public static class Catalog
{
    public const string WeGameId = "local:Tencent.WeGame";

    public static bool IsWeGame(string file)
    {
        if (!Path.GetFileName(file).Equals("wegame.exe", StringComparison.OrdinalIgnoreCase)) return false;
        try
        {
            var info = FileVersionInfo.GetVersionInfo(file);
            return string.Equals(info.ProductName?.Trim(), "WeGame", StringComparison.OrdinalIgnoreCase)
                && string.Equals(info.CompanyName?.Trim(), "Tencent", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception) { return false; }
    }

    public static string? Tool => new[]{
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WindowsApps\winget.exe"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"WinGet","winget.exe")
    }.FirstOrDefault(File.Exists);

    static readonly Dictionary<string, (string Id, string Name)> Products = new(StringComparer.OrdinalIgnoreCase)
    {
        ["weixin"] = ("Tencent.WeChat.Universal", "微信"),
        ["wechat"] = ("Tencent.WeChat", "微信"),
        ["qq"] = ("Tencent.QQ.NT", "QQ"),
        ["wemeetapp"] = ("Tencent.TencentMeeting", "腾讯会议"),
        ["wemeet"] = ("Tencent.TencentMeeting", "腾讯会议"),
        ["cloudmusic"] = ("NetEase.CloudMusic", "网易云音乐"),
        ["steam"] = ("Valve.Steam", "Steam"),
        ["feishu"] = ("ByteDance.Feishu", "飞书"),
        ["code"] = ("Microsoft.VisualStudioCode", "Visual Studio Code"),
        ["chrome"] = ("Google.Chrome", "Google Chrome"),
        ["msedge"] = ("Microsoft.Edge", "Microsoft Edge"),
        ["obs64"] = ("OBSProject.OBSStudio", "OBS Studio"),
        ["baidunetdisk"] = ("Baidu.BaiduNetdisk", "百度网盘"),
        ["jianyingpro"] = ("ByteDance.JianyingPro", "剪映专业版"),
        ["quark"] = ("Alibaba.Quark", "夸克"),
        ["thunder"] = ("Thunder.Thunder", "迅雷"),
        ["todesk"] = ("Youqu.ToDesk", "ToDesk"),
        ["bcut"] = ("Bilibili.Bcut", "必剪"),
        ["livehime"] = ("Bilibili.Livehime", "哔哩哔哩直播姬"),
        ["cc-switch"] = ("farion1231.CC-Switch", "CC Switch"),
        ["potplayermini64"] = ("Daum.PotPlayer", "PotPlayer"),
        ["vncviewer"] = ("RealVNC.VNCViewer", "RealVNC Viewer"),
        ["sgtool"] = ("Sogou.SogouInput", "搜狗输入法"),
        ["scrcpy"] = ("Genymobile.scrcpy", "scrcpy"),
        ["wireshark"] = ("WiresharkFoundation.Wireshark", "Wireshark"),
        ["firefox"] = ("Mozilla.Firefox", "Mozilla Firefox"),
        ["vlc"] = ("VideoLAN.VLC", "VLC media player"),
        ["notepad++"] = ("Notepad++.Notepad++", "Notepad++"),
        ["7zFM"] = ("7zip.7zip", "7-Zip"),
        ["everything"] = ("voidtools.Everything", "Everything"),
        ["telegram"] = ("Telegram.TelegramDesktop", "Telegram Desktop"),
        ["dingtalk"] = ("Alibaba.DingTalk", "钉钉")
    };

    public static string DisplayName(string id, string fallback) =>
        id == WeGameId ? "WeGame" :
        id.Equals("Tencent.QQ", StringComparison.OrdinalIgnoreCase) ? "QQ" :
        Products.Values.FirstOrDefault(x => x.Id.Equals(id, StringComparison.OrdinalIgnoreCase)).Name ?? fallback;

    static Dictionary<string, string> Installed()
    {
        var index = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!OperatingSystem.IsWindows()) return index;
        foreach (var root in new[] { Registry.CurrentUser, Registry.LocalMachine })
            foreach (var path in new[] { @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" })
                try
                {
                    using var parent = root.OpenSubKey(path);
                    foreach (var sub in parent?.GetSubKeyNames() ?? [])
                    {
                        try
                        {
                            using var key = parent!.OpenSubKey(sub);
                            if (key?.GetValue("DisplayName") is not string name || key.GetValue("DisplayIcon") is not string raw) continue;
                            var file = Regex.Replace(raw, @",\s*-?\d+\s*$", "").Trim().Trim('"');
                            if (file.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && Path.IsPathFullyQualified(file))
                                index[file] = name.Trim();
                        }
                        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException) { }
                    }
                }
                catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException) { }
        return index;
    }

    static void AddShortcuts(Dictionary<string, string> index, System.Threading.CancellationToken token)
    {
        if (!OperatingSystem.IsWindows()) return;
        object? shell = null;
        try
        {
            var type = Type.GetTypeFromProgID("WScript.Shell");
            if (type == null) return;
            shell = Activator.CreateInstance(type);
            if (shell == null) return;
            foreach (var special in new[] { Environment.SpecialFolder.Programs, Environment.SpecialFolder.CommonPrograms })
            {
                var dir = Environment.GetFolderPath(special);
                if (!Directory.Exists(dir)) continue;
                foreach (var link in Directory.EnumerateFiles(dir, "*.lnk", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint }))
                {
                    token.ThrowIfCancellationRequested();
                    object? shortcut = null;
                    try
                    {
                        shortcut = ((dynamic)shell).CreateShortcut(link);
                        string target = ((dynamic)shortcut).TargetPath;
                        string name = Path.GetFileNameWithoutExtension(link);
                        if (!string.IsNullOrWhiteSpace(target) && target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                           && !Auxiliary(name) && !Regex.IsMatch(name, @"设置|修复|向导|帮助|皮肤|管理器|教程|手册"))
                            index.TryAdd(target, name);
                    }
                    catch (System.Runtime.InteropServices.COMException) { }
                    finally { if (shortcut != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(shortcut); }
                }
            }
        }
        catch (Exception e) when (e is System.Runtime.InteropServices.COMException or IOException or UnauthorizedAccessException) { }
        finally { if (shell != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(shell); }
    }

    public static bool Auxiliary(string name) => Regex.IsMatch(name,
        @"^Acc sdk$|^Python$|^PyWin32$|^media_container$|^Tencent TenioDL$|^WeGame Rail$|^dotnet-format$|^ThunderStart$|^accelerator$|^Aha Doctor$|^tgp单机助手$|桌面组件|^迅雷游戏|^Debugging Tools|unins|uninstall|uninst|卸载|安装程序|辅助程序|崩溃|(?:setup|installer|helper|crash|updater|patcher|reporter|daemon|webengineprocess|notification|unpacker|redist)|(?:tray|service|proxy|repair|guard|handler|update|elevate|agent|overlay|host|bootstrap|install|runtime|stub)(?:32|64)?$|^(?:update|install|vc_redist|vcredist|crashpad|squirrel|dxsetup|setup|msiexec|cefsharp)|^dotnet$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static List<Candidate> Discover(string folder, System.Threading.CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var installed = Installed();
        AddShortcuts(installed, token);
        var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
        var found = new List<Candidate>();
        foreach (var file in Directory.EnumerateFiles(folder, "*.exe", options))
        {
            token.ThrowIfCancellationRequested();
            var stem = Path.GetFileNameWithoutExtension(file);
            if (Auxiliary(stem)) continue;
            var id = IsWeGame(file) ? WeGameId : Known(file, "");
            if (stem.Equals("qq", StringComparison.OrdinalIgnoreCase) || stem.Equals("wechat", StringComparison.OrdinalIgnoreCase)) id = Known(file, Local(file));
            installed.TryGetValue(file, out var registered);
            string? name = registered;
            if (id == null && name == null)
            {
                if (Regex.IsMatch(file, @"[\\/](?:sdk|plugins?|node_modules|resources|redist|thirdparty|__main__|dependencies|runtime|drivers|cache|appdata[\\/]local[\\/]temp)[\\/]", RegexOptions.IgnoreCase)) continue;
                var parent = Path.GetFileName(Path.GetDirectoryName(file)) ?? "";
                var compact = Regex.Replace(parent, @"[\s_\-]", "");
                var similar = compact.Equals(Regex.Replace(stem, @"[\s_\-]", ""), StringComparison.OrdinalIgnoreCase);
                if (!similar && !Path.GetFullPath(folder).TrimEnd('\\').Equals(Path.GetDirectoryName(file), StringComparison.OrdinalIgnoreCase)) continue;
                try
                {
                    var info = FileVersionInfo.GetVersionInfo(file);
                    name = info.ProductName?.Trim();
                    if (string.IsNullOrEmpty(name) || Auxiliary(name) || Auxiliary(info.FileDescription ?? "")) continue;
                    if (!similar && !name.Contains(stem, StringComparison.OrdinalIgnoreCase) && !stem.Contains(name, StringComparison.OrdinalIgnoreCase)) continue;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception) { continue; }
            }
            var title = DisplayName(id ?? "", name ?? stem);
            if (!Auxiliary(title)) found.Add(new(file, title, id));
        }
        return found.OrderByDescending(x => installed.ContainsKey(x.File)).ThenBy(x => x.File.Length)
          .DistinctBy(x => x.Id ?? x.File, StringComparer.OrdinalIgnoreCase).DistinctBy(x => x.Name, StringComparer.OrdinalIgnoreCase).OrderBy(x => x.Name).ToList();
    }

    public static string Local(string path)
    {
        try
        {
            if (Path.GetFileName(path).Equals("steam.exe", StringComparison.OrdinalIgnoreCase))
            {
                var manifest = SteamManifest(path);
                return SteamBuild(File.ReadAllText(manifest));
            }
            var info = FileVersionInfo.GetVersionInfo(path);
            if (Path.GetFileName(path).Equals("QQ.exe", StringComparison.OrdinalIgnoreCase) &&
                Regex.IsMatch(info.ProductVersion ?? "", @"^\d+(\.\d+){3}-[a-fA-F0-9]{7,40}$") &&
                info.ProductVersion!.Split('-')[0] == info.FileVersion) return info.FileVersion!;
            return string.IsNullOrWhiteSpace(info.ProductVersion) ? info.FileVersion ?? "" : info.ProductVersion.Trim();
        }
        catch { return ""; }
    }

    static readonly HttpClient Web = new() { Timeout = TimeSpan.FromSeconds(15) };
    static string SteamManifest(string file)
    {
        var folder = Path.Combine(Path.GetDirectoryName(file)!, "package");
        if (File.Exists(Path.Combine(folder, "beta"))) throw new InvalidDataException("暂不支持 Steam 测试通道");
        var win64 = Path.Combine(folder, "steam_client_win64.manifest");
        return File.Exists(win64) ? win64 : Path.Combine(folder, "steam_client_win32.manifest");
    }

    public static string SteamBuild(string text)
    {
        var match = Regex.Match(text, "^\\s*\"win(?:32|64)\"\\s*\\{\\s*\"version\"\\s*\"([0-9]{9,12})\"");
        return match.Success ? match.Groups[1].Value : throw new InvalidDataException("Steam 正式版清单无法识别");
    }

    public static bool CanOffer(string id, string local, string latest) =>
        id != WeGameId && !id.StartsWith("Tencent.WeChat", StringComparison.OrdinalIgnoreCase) && Compare(local, latest) < 0;

    static long[]? Parts(string version)
    {
        if (!Regex.IsMatch(version, @"^[vV]?[0-9]{1,16}(\.[0-9]{1,16}){0,7}(\+[\w.-]+)?$")) return null;
        return version.Split('+')[0].TrimStart('v', 'V').Split('.').Select(long.Parse).ToArray();
    }

    public static int? Compare(string local, string remote)
    {
        var a = Parts(local);
        var b = Parts(remote);
        if (a == null || b == null) return null;
        for (int i = 0; i < Math.Max(a.Length, b.Length); i++)
        {
            int diff = a.ElementAtOrDefault(i).CompareTo(b.ElementAtOrDefault(i));
            if (diff != 0) return diff;
        }
        return 0;
    }

    public static string? Known(string file, string version) => Path.GetFileNameWithoutExtension(file).ToLowerInvariant() switch
    {
        "wechat" when Compare(version, "4") >= 0 => "Tencent.WeChat.Universal",
        "qq" when Compare(version, "9.9") < 0 => "Tencent.QQ",
        _ => Products.TryGetValue(Path.GetFileNameWithoutExtension(file), out var app) ? app.Id : null
    };

    static async Task<string> Query(string field, string key)
    {
        var start = new ProcessStartInfo(Tool ?? throw new IOException("请先安装 WinGet"))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            StandardOutputEncoding = Encoding.UTF8
        };
        foreach (var arg in new[] { "show", field, key, "-e", "-s", "winget", "--versions", "--disable-interactivity" })
            start.ArgumentList.Add(arg);
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        using var limit = new System.Threading.CancellationTokenSource(25000);
        try { await process.WaitForExitAsync(limit.Token); }
        catch (OperationCanceledException) { process.Kill(true); throw new TimeoutException("查询超时"); }
        if (process.ExitCode != 0) throw new IOException("未找到唯一匹配或软件源不可用");
        return await output;
    }

    public static async Task<(Entry App, string Latest)> Resolve(string file, string? id = null, string? candidateName = null)
    {
        if (id == WeGameId || Path.GetFileName(file).Equals("wegame.exe", StringComparison.OrdinalIgnoreCase))
        {
            if (!IsWeGame(file)) throw new InvalidDataException("未能核实腾讯 WeGame 产品信息");
            return (new Entry(file, WeGameId, "WeGame"), string.Empty);
        }
        if (id is null or "Tencent.QQ" or "Tencent.QQ.NT")
            id = Known(file, Local(file)) ?? id;
        if (id == "Valve.Steam")
        {
            var manifest = SteamManifest(file);
            if (!File.Exists(manifest)) throw new InvalidDataException("找不到 Steam 正式版清单");
            var url = "https://client-update.akamai.steamstatic.com/" + Path.GetFileNameWithoutExtension(manifest);
            return (new Entry(file, id, "Steam"), SteamBuild(await Web.GetStringAsync(url)));
        }
        if (id != null) return Parse(file, await Query("--id", id), id);
        var info = FileVersionInfo.GetVersionInfo(file);
        Installed().TryGetValue(file, out var registered);
        var names = new[] { registered, info.ProductName, candidateName }
            .Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x!.Trim()).Distinct(StringComparer.OrdinalIgnoreCase);
        foreach (var name in names)
        {
            try { return Parse(file, await Query("--name", name), null); }
            catch (IOException) when (Tool != null) { }
        }
        throw new InvalidDataException("未找到唯一正式版或软件源不可用");
    }

    public static (Entry App, string Latest) Parse(string file, string output, string? expected)
    {
        var match = Regex.Match(output, @"(?m)([^\r\n\[]+)\[([\w.-]+)\]\s*\r?\n[^\r\n]+\r?\n-{3,}\s*([^\s]+)");
        if (!match.Success || (expected != null && !expected.Equals(match.Groups[2].Value, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("无法确认软件或版本");
        string label = Regex.Replace(match.Groups[1].Value.Trim(), @"^(Found|已找到)\s*", "");
        var version = output[match.Groups[3].Index..].Split('\n').Select(x => x.Trim()).FirstOrDefault(x => Parts(x) != null);
        if (version == null) throw new InvalidDataException("未找到可识别的正式版本");
        return (new(file, match.Groups[2].Value, DisplayName(match.Groups[2].Value, label)), version);
    }
}
