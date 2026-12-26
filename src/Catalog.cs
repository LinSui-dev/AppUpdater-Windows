using System;
using System.IO;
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

public static class Catalog
{
    public static string? Tool => new[]{
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WindowsApps\winget.exe"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"WinGet","winget.exe")
    }.FirstOrDefault(File.Exists);

    public static string Local(string path)
    {
        try
        {
            var info = FileVersionInfo.GetVersionInfo(path);
            return string.IsNullOrWhiteSpace(info.ProductVersion) ? info.FileVersion ?? "" : info.ProductVersion.Trim();
        }
        catch { return ""; }
    }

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
        id ??= Known(file, Local(file));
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
        return (new(file, match.Groups[2].Value, label), match.Groups[3].Value);
    }
}
