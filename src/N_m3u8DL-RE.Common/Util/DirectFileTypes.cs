namespace N_m3u8DL_RE.Common.Util;

/// <summary>
/// 直链文件（视频、音频、文档、压缩包、字幕）的类型表：
/// 用于判断响应是否应作为普通文件下载，以及在缺少扩展名时按 Content-Type 补全扩展名。
/// </summary>
public static class DirectFileTypes
{
    private static readonly Dictionary<string, string> MediaTypeToExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        // 视频
        ["video/mp4"] = ".mp4",
        ["video/x-matroska"] = ".mkv",
        ["video/webm"] = ".webm",
        ["video/quicktime"] = ".mov",
        ["video/x-msvideo"] = ".avi",
        ["video/x-flv"] = ".flv",
        ["video/x-ms-wmv"] = ".wmv",
        ["video/mpeg"] = ".mpg",
        ["video/3gpp"] = ".3gp",
        ["video/ogg"] = ".ogv",
        ["video/mp2t"] = ".ts",
        // 音频
        ["audio/mpeg"] = ".mp3",
        ["audio/mp3"] = ".mp3",
        ["audio/mp4"] = ".m4a",
        ["audio/x-m4a"] = ".m4a",
        ["audio/aac"] = ".aac",
        ["audio/flac"] = ".flac",
        ["audio/x-flac"] = ".flac",
        ["audio/wav"] = ".wav",
        ["audio/x-wav"] = ".wav",
        ["audio/wave"] = ".wav",
        ["audio/ogg"] = ".ogg",
        ["audio/opus"] = ".opus",
        ["audio/webm"] = ".weba",
        ["audio/x-ms-wma"] = ".wma",
        ["audio/x-matroska"] = ".mka",
        // 文档
        ["application/pdf"] = ".pdf",
        ["application/msword"] = ".doc",
        ["application/vnd.openxmlformats-officedocument.wordprocessingml.document"] = ".docx",
        ["application/vnd.ms-excel"] = ".xls",
        ["application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"] = ".xlsx",
        ["application/vnd.ms-powerpoint"] = ".ppt",
        ["application/vnd.openxmlformats-officedocument.presentationml.presentation"] = ".pptx",
        ["application/vnd.oasis.opendocument.text"] = ".odt",
        ["application/vnd.oasis.opendocument.spreadsheet"] = ".ods",
        ["application/vnd.oasis.opendocument.presentation"] = ".odp",
        ["application/epub+zip"] = ".epub",
        ["application/rtf"] = ".rtf",
        ["text/rtf"] = ".rtf",
        ["text/plain"] = ".txt",
        ["text/csv"] = ".csv",
        ["text/markdown"] = ".md",
        // 压缩包
        ["application/zip"] = ".zip",
        ["application/x-zip-compressed"] = ".zip",
        ["application/vnd.rar"] = ".rar",
        ["application/x-rar-compressed"] = ".rar",
        ["application/x-7z-compressed"] = ".7z",
        ["application/gzip"] = ".gz",
        ["application/x-gzip"] = ".gz",
        ["application/x-tar"] = ".tar",
        // 字幕
        ["text/vtt"] = ".vtt",
        ["application/x-subrip"] = ".srt",
    };

    // 仅包含不会与播放列表（m3u8/mpd/ism）混淆的扩展名；故意不含 xml、json、html。
    private static readonly HashSet<string> KnownExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".m4v", ".mkv", ".webm", ".mov", ".avi", ".flv", ".wmv", ".mpg", ".mpeg", ".3gp", ".ogv", ".ts", ".m2ts",
        ".mp3", ".m4a", ".aac", ".flac", ".wav", ".ogg", ".opus", ".weba", ".wma", ".mka", ".ac3", ".eac3",
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".odt", ".ods", ".odp", ".epub", ".rtf", ".txt", ".csv",
        ".tsv", ".md",
        ".zip", ".rar", ".7z", ".gz", ".tar", ".tgz", ".bz2", ".xz",
        ".srt", ".vtt", ".ass", ".ssa",
    };

    /// <summary>按 Content-Type 返回扩展名（含点）；未知类型返回 null。</summary>
    public static string? GetExtensionForMediaType(string? mediaType)
    {
        if (string.IsNullOrWhiteSpace(mediaType)) return null;
        // 忽略 "; charset=..." 之类的参数。
        var separator = mediaType.IndexOf(';');
        var key = (separator >= 0 ? mediaType[..separator] : mediaType).Trim();
        return MediaTypeToExtension.GetValueOrDefault(key);
    }

    /// <summary>Content-Type 是否属于应按普通文件下载的类型。</summary>
    public static bool IsDirectFileMediaType(string? mediaType)
    {
        if (string.IsNullOrWhiteSpace(mediaType)) return false;
        var separator = mediaType.IndexOf(';');
        var key = (separator >= 0 ? mediaType[..separator] : mediaType).Trim();
        return key.StartsWith("video/", StringComparison.OrdinalIgnoreCase) ||
               key.StartsWith("audio/", StringComparison.OrdinalIgnoreCase) ||
               key.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ||
               key.Equals("application/octet-stream", StringComparison.OrdinalIgnoreCase) ||
               MediaTypeToExtension.ContainsKey(key);
    }

    /// <summary>扩展名（含点，如 ".pdf"）是否为已知的直链文件类型。</summary>
    public static bool IsKnownExtension(string? extension) =>
        !string.IsNullOrEmpty(extension) && KnownExtensions.Contains(extension);

    /// <summary>URL 路径的扩展名是否为已知的直链文件类型（忽略查询串）。</summary>
    public static bool UrlHasKnownExtension(string? url)
    {
        if (string.IsNullOrEmpty(url)) return false;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return false;
        return IsKnownExtension(Path.GetExtension(uri.AbsolutePath));
    }
}
