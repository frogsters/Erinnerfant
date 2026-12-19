using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Default <see cref="IShortcutIconService"/> that fetches site favicons/touch icons with strict
/// timeout and size limits and stores them under <see cref="ShortcutIconStorageOptions.FolderPath"/> (issue #160).
/// </summary>
public sealed partial class ShortcutIconService : IShortcutIconService
{
    private const int MaxHtmlBytes = 64 * 1024;
    private const int MaxFaviconBytes = 512 * 1024;
    private const long MaxPhotoBytes = 5 * 1024 * 1024;
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(6);

    private readonly ShortcutIconStorageOptions _options;
    private readonly HttpClient _http;
    private readonly ILogger<ShortcutIconService> _logger;

    /// <summary>Initializes a new instance of the <see cref="ShortcutIconService"/> class.</summary>
    public ShortcutIconService(
        ShortcutIconStorageOptions options,
        HttpClient http,
        ILogger<ShortcutIconService> logger)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<string?> FetchAndCacheFaviconAsync(Uri pageUri, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pageUri);
        if (pageUri.Scheme != Uri.UriSchemeHttp && pageUri.Scheme != Uri.UriSchemeHttps)
        {
            return null;
        }

        var candidates = new List<Uri>();

        try
        {
            var discovered = await DiscoverIconLinksAsync(pageUri, cancellationToken).ConfigureAwait(false);
            candidates.AddRange(discovered);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogDebug(ex, "HTML icon discovery failed for {Uri}", pageUri);
        }

        var origin = new Uri(pageUri.GetLeftPart(UriPartial.Authority));
        AddIfMissing(candidates, new Uri(origin, "/apple-touch-icon.png"));
        AddIfMissing(candidates, new Uri(origin, "/favicon.png"));
        AddIfMissing(candidates, new Uri(origin, "/favicon.ico"));

        foreach (var candidate in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var saved = await TryDownloadImageAsync(candidate, cancellationToken).ConfigureAwait(false);
            if (saved is not null)
            {
                return saved;
            }
        }

        return null;
    }

    /// <inheritdoc />
    public async Task<string?> ImportLocalPhotoAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
        {
            return null;
        }

        try
        {
            var info = new FileInfo(sourcePath);
            if (info.Length == 0 || info.Length > MaxPhotoBytes)
            {
                _logger.LogWarning("Rejected shortcut photo of size {Size} bytes", info.Length);
                return null;
            }

            Directory.CreateDirectory(_options.FolderPath);
            var ext = NormalizeImageExtension(Path.GetExtension(sourcePath));
            var target = Path.Combine(_options.FolderPath, $"{Guid.NewGuid():N}{ext}");

            await using var input = File.OpenRead(sourcePath);
            await using var output = File.Create(target);
            await input.CopyToAsync(output, cancellationToken).ConfigureAwait(false);
            return target;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Importing local shortcut photo from {Path} failed", sourcePath);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<string?> ImportPhotoStreamAsync(Stream sourceStream, string? fileName, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sourceStream);
        try
        {
            using var ms = new MemoryStream();
            var buffer = new byte[8192];
            long total = 0;
            while (true)
            {
                var read = await sourceStream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
                if (read == 0)
                {
                    break;
                }

                total += read;
                if (total > MaxPhotoBytes)
                {
                    _logger.LogWarning("Rejected shortcut photo stream exceeding {MaxBytes} bytes", MaxPhotoBytes);
                    return null;
                }

                ms.Write(buffer, 0, read);
            }

            if (total == 0)
            {
                return null;
            }

            Directory.CreateDirectory(_options.FolderPath);
            var ext = NormalizeImageExtension(Path.GetExtension(fileName));
            var target = Path.Combine(_options.FolderPath, $"{Guid.NewGuid():N}{ext}");
            await File.WriteAllBytesAsync(target, ms.ToArray(), cancellationToken).ConfigureAwait(false);
            return target;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Importing shortcut photo stream failed");
            return null;
        }
    }

    /// <inheritdoc />
    public void DeleteIconIfOwned(string? iconPath)
    {
        if (string.IsNullOrWhiteSpace(iconPath))
        {
            return;
        }

        try
        {
            var fullFolder = Path.GetFullPath(_options.FolderPath)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var fullFile = Path.GetFullPath(iconPath);

            if (!fullFile.StartsWith(fullFolder, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (File.Exists(fullFile))
            {
                File.Delete(fullFile);
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Could not delete shortcut icon {Path}", iconPath);
        }
    }

    private async Task<List<Uri>> DiscoverIconLinksAsync(Uri pageUri, CancellationToken ct)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(RequestTimeout);

        using var request = new HttpRequestMessage(HttpMethod.Get, pageUri);
        request.Headers.TryAddWithoutValidation("Accept", "text/html,application/xhtml+xml;q=0.9,*/*;q=0.1");

        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cts.Token).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            return new List<Uri>();
        }

        var mediaType = response.Content.Headers.ContentType?.MediaType;
        if (mediaType is not null && !mediaType.Contains("html", StringComparison.OrdinalIgnoreCase))
        {
            return new List<Uri>();
        }

        var bytes = await ReadBoundedAsync(response.Content, MaxHtmlBytes, cts.Token).ConfigureAwait(false);
        if (bytes.Length == 0)
        {
            return new List<Uri>();
        }

        var html = Encoding.UTF8.GetString(bytes);
        var touchIcons = new List<Uri>();
        var standardIcons = new List<Uri>();

        foreach (Match tagMatch in LinkTagRegex().Matches(html))
        {
            var tag = tagMatch.Value;
            var relMatch = RelAttrRegex().Match(tag);
            var hrefMatch = HrefAttrRegex().Match(tag);
            if (!relMatch.Success || !hrefMatch.Success)
            {
                continue;
            }

            var rel = relMatch.Groups[1].Value;
            var href = hrefMatch.Groups[1].Value.Trim();
            if (string.IsNullOrWhiteSpace(href) || href.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!Uri.TryCreate(pageUri, href, out var resolved))
            {
                continue;
            }

            if (resolved.Scheme != Uri.UriSchemeHttp && resolved.Scheme != Uri.UriSchemeHttps)
            {
                continue;
            }

            if (rel.Contains("apple-touch-icon", StringComparison.OrdinalIgnoreCase))
            {
                AddIfMissing(touchIcons, resolved);
            }
            else if (rel.Contains("icon", StringComparison.OrdinalIgnoreCase))
            {
                AddIfMissing(standardIcons, resolved);
            }
        }

        touchIcons.AddRange(standardIcons);
        return touchIcons;
    }

    private async Task<string?> TryDownloadImageAsync(Uri iconUri, CancellationToken ct)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(RequestTimeout);

            using var request = new HttpRequestMessage(HttpMethod.Get, iconUri);
            request.Headers.TryAddWithoutValidation("Accept", "image/png,image/jpeg,image/webp,image/x-icon,image/*;q=0.8");

            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cts.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            if (response.Content.Headers.ContentLength is long len && len > MaxFaviconBytes)
            {
                return null;
            }

            var data = await ReadBoundedAsync(response.Content, MaxFaviconBytes + 1, cts.Token).ConfigureAwait(false);
            if (data.Length < 16 || data.Length > MaxFaviconBytes)
            {
                return null;
            }

            var ext = DetectRasterExtension(data);
            if (ext is null)
            {
                // Reject HTML error pages, SVGs (not supported by MAUI Image from file path) or unknown formats.
                return null;
            }

            Directory.CreateDirectory(_options.FolderPath);
            var target = Path.Combine(_options.FolderPath, $"{Guid.NewGuid():N}{ext}");
            await File.WriteAllBytesAsync(target, data, ct).ConfigureAwait(false);
            return target;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogDebug(ex, "Downloading favicon candidate {Uri} failed", iconUri);
            return null;
        }
    }

    private static async Task<byte[]> ReadBoundedAsync(HttpContent content, int maxBytes, CancellationToken ct)
    {
        await using var stream = await content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        using var ms = new MemoryStream(Math.Min(maxBytes, 16 * 1024));
        var buffer = new byte[8192];
        var total = 0;

        while (total < maxBytes)
        {
            var toRead = Math.Min(buffer.Length, maxBytes - total);
            var read = await stream.ReadAsync(buffer.AsMemory(0, toRead), ct).ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }

            ms.Write(buffer, 0, read);
            total += read;
        }

        return ms.ToArray();
    }

    private static string? DetectRasterExtension(byte[] data)
    {
        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (data.Length >= 8 && data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47)
        {
            return ".png";
        }

        // JPEG: FF D8 FF
        if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
        {
            return ".jpg";
        }

        // GIF: GIF87a / GIF89a
        if (data.Length >= 6 && data[0] == (byte)'G' && data[1] == (byte)'I' && data[2] == (byte)'F')
        {
            return ".gif";
        }

        // WebP: RIFF....WEBP
        if (data.Length >= 12
            && data[0] == (byte)'R' && data[1] == (byte)'I' && data[2] == (byte)'F' && data[3] == (byte)'F'
            && data[8] == (byte)'W' && data[9] == (byte)'E' && data[10] == (byte)'B' && data[11] == (byte)'P')
        {
            return ".webp";
        }

        // ICO: 00 00 01 00
        if (data.Length >= 4 && data[0] == 0x00 && data[1] == 0x00 && data[2] == 0x01 && data[3] == 0x00)
        {
            return ".ico";
        }

        return null;
    }

    private static string NormalizeImageExtension(string? ext) =>
        (ext ?? string.Empty).ToLowerInvariant() switch
        {
            ".png" => ".png",
            ".jpg" or ".jpeg" => ".jpg",
            ".webp" => ".webp",
            ".gif" => ".gif",
            _ => ".jpg"
        };

    private static void AddIfMissing(List<Uri> list, Uri uri)
    {
        if (!list.Contains(uri))
        {
            list.Add(uri);
        }
    }

    [GeneratedRegex(@"<link\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex LinkTagRegex();

    [GeneratedRegex(@"\brel\s*=\s*[""']([^""']+)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex RelAttrRegex();

    [GeneratedRegex(@"\bhref\s*=\s*[""']([^""']+)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex HrefAttrRegex();
}
