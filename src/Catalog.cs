using System;
using System.IO;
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
    public bool Recommended => Id != null || string.Equals(Path.GetFileName(Path.GetDirectoryName(File)), Name, StringComparison.OrdinalIgnoreCase);
    public string Label => Id == null ? Name : $"{Name}   ·   {Id}";
}

public static class Catalog
{
    public static string? Tool => new[]{
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WindowsApps\winget.exe"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"WinGet","winget.exe")
    }.FirstOrDefault(File.Exists);

    public static List<Candidate> Discover(string folder, System.Threading.CancellationToken token)
    {
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.ReparsePoint
        };
        var found = new List<Candidate>();
        token.ThrowIfCancellationRequested();
        foreach (var file in Directory.EnumerateFiles(folder, "*.exe", options))
        {
            token.ThrowIfCancellationRequested();
            var name = Path.GetFileNameWithoutExtension(file);
            var id = Known(file, "");
            if (id != null) id = Known(file, Local(file));
            found.Add(new(file, name, id));
        }
        return found.OrderBy(x => x.Id == null).ThenBy(x => x.Name).ThenBy(x => x.File.Length).ToList();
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
        !id.StartsWith("Tencent.WeChat", StringComparison.OrdinalIgnoreCase) && Compare(local, latest) < 0;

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
        "weixin" => "Tencent.WeChat.Universal",
        "wechat" => Compare(version, "4") >= 0 ? "Tencent.WeChat.Universal" : "Tencent.WeChat",
        "qq" => Compare(version, "9.9") >= 0 ? "Tencent.QQ.NT" : "Tencent.QQ",
        "wemeetapp" or "wemeet" => "Tencent.TencentMeeting",
        "cloudmusic" => "NetEase.CloudMusic",
        "steam" => "Valve.Steam",
        "feishu" => "ByteDance.Feishu",
        "code" => "Microsoft.VisualStudioCode",
        "chrome" => "Google.Chrome",
        "msedge" => "Microsoft.Edge",
        _ => null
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

    public static async Task<(Entry App, string Latest)> Resolve(string file, string? id = null)
    {
        if (id is null or "Tencent.QQ" or "Tencent.QQ.NT")
            id = Known(file, Local(file)) ?? id;
        if (id == "Valve.Steam")
        {
            var manifest = SteamManifest(file);
            if (!File.Exists(manifest)) throw new InvalidDataException("找不到 Steam 正式版清单");
            var url = "https://client-update.akamai.steamstatic.com/" + Path.GetFileNameWithoutExtension(manifest);
            return (new Entry(file, id, "Steam"), SteamBuild(await Web.GetStringAsync(url)));
        }
        string? name = id == null ? FileVersionInfo.GetVersionInfo(file).ProductName : null;
        if (id == null && string.IsNullOrWhiteSpace(name)) throw new InvalidDataException("缺少产品名称");
        var output = await Query(id == null ? "--name" : "--id", id ?? name!);
        return Parse(file, output, id);
    }

    public static (Entry App, string Latest) Parse(string file, string output, string? expected)
    {
        var match = Regex.Match(output, @"(?m)([^\r\n\[]+)\[([\w.-]+)\]\s*\r?\n[^\r\n]+\r?\n-{3,}\s*([^\s]+)");
        if (!match.Success || (expected != null && !expected.Equals(match.Groups[2].Value, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("无法确认软件或版本");
        string label = Regex.Replace(match.Groups[1].Value.Trim(), @"^(Found|已找到)\s*", "");
        var version = output[match.Groups[3].Index..].Split('\n').Select(x => x.Trim()).FirstOrDefault(x => Parts(x) != null);
        if (version == null) throw new InvalidDataException("未找到可识别的正式版本");
        return (new(file, match.Groups[2].Value, label), version);
    }
}
