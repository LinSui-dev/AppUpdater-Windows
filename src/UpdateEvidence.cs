using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AppUpdater;

public record VersionCheck(string Local, string Latest, string Source, string Status, bool Update = false, bool Review = false, string? Detail = null)
{
    public static VersionCheck Error(Entry app, string error) => new(Catalog.Local(app.File), "", "—", "检测失败", Detail: error);

    public static VersionCheck Compare(string id, string local, string published, string? staged)
    {
        if (id == Catalog.WeGameId) return new(local, "", "客户端", "手动检查", Review: true);
        string source = id == "Valve.Steam" ? "Steam 正式清单" : "WinGet";
        if (Catalog.Compare(local, staged ?? "") < 0)
        {
            string note = string.IsNullOrEmpty(published) ? "本机已有更高版本的文件，请打开客户端确认。" : $"{source} 参考版本 {published}。实际安装状态请以客户端为准。";
            return new(local, staged!, "客户端缓存", "已有更新包", true, Detail: note);
        }
        var diff = Catalog.Compare(local, published);
        return diff switch
        {
            < 0 => new(local, published, source, "待核实", Review: true, Detail: "公开版本较高，尚未确认客户端是否已收到推送。"),
            0 => new(local, published, source, "版本一致"),
            > 0 => new(local, published, source, "本机较高"),
            _ => new(local, published, source, "无法比较", Review: true)
        };
    }

    public static VersionCheck Read(Entry app, string published)
    {
        string local = Catalog.Local(app.File).Split('+')[0];
        return Compare(app.Id, local, published, Staged(app));
    }

    // Read only known update locations. Never run anything found in a cache.
    public static string? Staged(Entry app)
    {
        try
        {
            var dir = Path.GetDirectoryName(app.File)!;
            string file;
            string? metadata = null;
            switch (app.Id)
            {
                case "Alibaba.Quark":
                    file = Path.Combine(dir, "new_quark.exe");
                    if (!File.Exists(file)) return null;
                    var values = File.ReadAllLines(Path.Combine(dir, "VERSION")).Select(l => l.Split('=', 2)).Where(a => a.Length == 2).ToDictionary(a => a[0], a => a[1]);
                    metadata = string.Join(".", new[] { "MAJOR", "MINOR", "BUILD", "PATCH" }.Select(k => values[k]));
                    break;
                case "Google.Chrome":
                    file = Path.Combine(dir, "new_chrome.exe");
                    break;
                case "NetEase.CloudMusic":
                    var netease = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NetEase", "CloudMusic", "update");
                    file = Path.Combine(netease, "orpheus_install.exe");
                    if (!File.Exists(file)) return null;
                    using (var data = JsonDocument.Parse(File.ReadAllText(Path.Combine(netease, "orpheus_install.versoninfo"))))
                        metadata = data.RootElement.GetProperty("version").GetString();
                    break;
                case "Microsoft.VisualStudioCode":
                    var cache = Path.Combine(Path.GetTempPath(), "vscode-stable-user-x64");
                    var manifest = Path.Combine(cache, "update-metadata.json");
                    if (!File.Exists(manifest) || !File.Exists(Path.Combine(dir, "unins000.exe"))) return null;
                    using (var data = JsonDocument.Parse(File.ReadAllText(manifest)))
                    {
                        var commit = data.RootElement.GetProperty("version").GetString();
                        if (!Regex.IsMatch(commit ?? "", "^[a-f0-9]{40}$")) return null;
                        metadata = data.RootElement.GetProperty("productVersion").GetString();
                        file = Path.Combine(cache, $"CodeSetup-stable-{commit}.exe");
                    }
                    break;
                default: return null;
            }
            if (!File.Exists(file)) return null;
            var modified = File.GetLastWriteTimeUtc(file);
            if (modified < DateTime.UtcNow.AddDays(-30) || modified > DateTime.UtcNow.AddMinutes(5)) return null;
            var main = FileVersionInfo.GetVersionInfo(app.File);
            var candidate = FileVersionInfo.GetVersionInfo(file);
            string version = candidate.ProductVersion?.Trim() ?? "";
            bool localizedNetEase = app.Id == "NetEase.CloudMusic" && main.ProductName == "NetEase Cloud Music" && main.CompanyName == "NetEase"
                && candidate.ProductName == "网易云音乐" && candidate.CompanyName == "网易公司";
            if (!localizedNetEase && !SameProduct(main.ProductName, main.CompanyName, candidate.ProductName, candidate.CompanyName)) return null;
            if (Catalog.Compare(version, version) != 0) return null;
            if (app.Id != "Google.Chrome" && Catalog.Compare(metadata ?? "", version) != 0) return null;
            if (app.Id is "Google.Chrome" or "Alibaba.Quark" && !Directory.Exists(Path.Combine(dir, version))) return null;
            return version;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or System.Collections.Generic.KeyNotFoundException or InvalidOperationException or ArgumentException or System.ComponentModel.Win32Exception) { return null; }
    }

    public static bool SameProduct(string? product, string? company, string? candidate, string? publisher) =>
        !string.IsNullOrWhiteSpace(product) && !string.IsNullOrWhiteSpace(company) &&
        string.Equals(product.Trim(), candidate?.Trim(), StringComparison.OrdinalIgnoreCase) &&
        string.Equals(company.Trim(), publisher?.Trim(), StringComparison.OrdinalIgnoreCase);
}
