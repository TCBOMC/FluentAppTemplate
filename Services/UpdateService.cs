using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace FluentAppTemplate.Services;

/// <summary>检测到的新版本信息。</summary>
public sealed class UpdateInfo
{
    public string Version { get; init; } = "";
    public string Tag { get; init; } = "";
    public string ReleaseUrl { get; init; } = "";
    public string AssetName { get; init; } = "";
    public string DownloadUrl { get; init; } = "";
}

/// <summary>
/// 基于 GitHub Releases 的更新检查与安装包下载。
/// 目标仓库在 <see cref="GitHubRepository"/> 中配置，检查时读取该仓库的最新 Release。
/// 所有检查失败（断网、超时、限流、无更新）都静默返回 null，不抛出异常。
/// </summary>
public static class UpdateService
{
    /// <summary>更新来源仓库（owner/repo）：换项目时改成你自己的仓库即可。</summary>
    public const string GitHubRepository = "TCBOMC/FluentAppTemplate";

    private static readonly string LatestReleaseApi =
        "https://api.github.com/repos/" + GitHubRepository + "/releases/latest";

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("FluentAppTemplate-Updater");
        return client;
    }

    /// <summary>当前程序版本（取自程序集版本，四段式）。</summary>
    public static Version CurrentVersion
    {
        get
        {
            var v = Assembly.GetExecutingAssembly().GetName().Version;
            return v == null ? new Version(0, 0, 0, 0) : Normalize(v);
        }
    }

    /// <summary>当前版本显示文本：修订号为 0 时显示三段式。</summary>
    public static string CurrentVersionText => FormatVersion(CurrentVersion);

    public static string FormatVersion(Version v)
    {
        if (v == null) return string.Empty;
        return v.Revision > 0
            ? $"{v.Major}.{v.Minor}.{v.Build}.{v.Revision}"
            : $"{v.Major}.{v.Minor}.{v.Build}";
    }

    /// <summary>
    /// 静默检查 GitHub 最新 Release。无更新、无安装包或连接失败时返回 null。
    /// </summary>
    public static async Task<UpdateInfo> CheckForUpdateAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(10));

            using var request = new HttpRequestMessage(HttpMethod.Get, LatestReleaseApi);
            request.Headers.Accept.ParseAdd("application/vnd.github+json");

            using HttpResponseMessage response = await Http.SendAsync(request, timeout.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return null;

            string json = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
            using JsonDocument doc = JsonDocument.Parse(json);
            JsonElement root = doc.RootElement;

            if (root.TryGetProperty("draft", out JsonElement draft) && draft.ValueKind == JsonValueKind.True) return null;
            if (root.TryGetProperty("prerelease", out JsonElement pre) && pre.ValueKind == JsonValueKind.True) return null;

            string tag = root.TryGetProperty("tag_name", out JsonElement tagElement) ? tagElement.GetString() : null;
            Version remote = ParseVersion(tag);
            if (remote == null || remote <= CurrentVersion) return null;

            string releaseUrl = root.TryGetProperty("html_url", out JsonElement urlElement) ? urlElement.GetString() : "";
            string assetName = null;
            string downloadUrl = null;

            if (root.TryGetProperty("assets", out JsonElement assets) && assets.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement asset in assets.EnumerateArray())
                {
                    string name = asset.TryGetProperty("name", out JsonElement n) ? n.GetString() : null;
                    string url = asset.TryGetProperty("browser_download_url", out JsonElement u) ? u.GetString() : null;
                    if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(url)) continue;
                    if (!name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) continue;

                    bool isSetup = name.Contains("Setup", StringComparison.OrdinalIgnoreCase);
                    if (downloadUrl == null || isSetup)
                    {
                        assetName = name;
                        downloadUrl = url;
                        if (isSetup) break;
                    }
                }
            }

            // 没有可用的安装包时不提示
            if (string.IsNullOrWhiteSpace(downloadUrl)) return null;

            return new UpdateInfo
            {
                Version = FormatVersion(remote),
                Tag = tag,
                ReleaseUrl = releaseUrl ?? "",
                AssetName = assetName,
                DownloadUrl = downloadUrl,
            };
        }
        catch (Exception)
        {
            // 静默失败：断网、超时、限流、返回格式异常等都不提示
            return null;
        }
    }

    /// <summary>下载安装包到临时目录，返回本地文件路径。</summary>
    public static async Task<string> DownloadInstallerAsync(
        UpdateInfo info,
        IProgress<double> progress = null,
        CancellationToken cancellationToken = default)
    {
        if (info == null || string.IsNullOrWhiteSpace(info.DownloadUrl))
            throw new ArgumentException("Invalid update info.", nameof(info));

        string dir = Path.Combine(Path.GetTempPath(), "FluentAppTemplate", "update");
        Directory.CreateDirectory(dir);
        string fileName = string.IsNullOrWhiteSpace(info.AssetName)
            ? $"FluentAppTemplate_Setup_{info.Version}.exe"
            : Path.GetFileName(info.AssetName);
        string destination = Path.Combine(dir, fileName);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(30));

        using var request = new HttpRequestMessage(HttpMethod.Get, info.DownloadUrl);
        using HttpResponseMessage response = await Http
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        long total = response.Content.Headers.ContentLength ?? -1;
        await using Stream source = await response.Content.ReadAsStreamAsync(timeout.Token).ConfigureAwait(false);
        await using var target = new FileStream(
            destination, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);

        byte[] buffer = new byte[81920];
        long received = 0;
        int read;
        while ((read = await source.ReadAsync(buffer.AsMemory(0, buffer.Length), timeout.Token).ConfigureAwait(false)) > 0)
        {
            await target.WriteAsync(buffer.AsMemory(0, read), timeout.Token).ConfigureAwait(false);
            received += read;
            if (total > 0) progress?.Report((double)received / total);
        }

        progress?.Report(1d);
        return destination;
    }

    /// <summary>启动已下载的安装包。</summary>
    public static void LaunchInstaller(string installerPath)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = installerPath,
            UseShellExecute = true,
        });
    }

    /// <summary>解析 "v1.2.3" / "1.2.3-beta" 形式的标签为版本号；无法解析时返回 null。</summary>
    internal static Version ParseVersion(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag)) return null;
        string s = tag.Trim();
        if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase)) s = s[1..];
        int cut = s.IndexOfAny(new[] { '-', '+', ' ' });
        if (cut >= 0) s = s[..cut];
        string[] parts = s.Split('.');
        if (parts.Length < 1 || parts.Length > 4) return null;

        int[] nums = new int[4];
        for (int i = 0; i < parts.Length; i++)
        {
            if (!int.TryParse(parts[i], out int n) || n < 0) return null;
            nums[i] = n;
        }
        return new Version(nums[0], nums[1], nums[2], nums[3]);
    }

    private static Version Normalize(Version v) =>
        new Version(
            Math.Max(v.Major, 0),
            Math.Max(v.Minor, 0),
            Math.Max(v.Build, 0),
            Math.Max(v.Revision, 0));
}
