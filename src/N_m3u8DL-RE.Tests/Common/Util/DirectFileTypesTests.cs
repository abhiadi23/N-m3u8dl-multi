using N_m3u8DL_RE.Common.Util;

namespace N_m3u8DL_RE.Tests.Common.Util;

public class DirectFileTypesTests
{
    [Theory]
    [InlineData("video/mp4", ".mp4")]
    [InlineData("video/x-matroska", ".mkv")]
    [InlineData("audio/mpeg", ".mp3")]
    [InlineData("audio/mp4", ".m4a")]
    [InlineData("application/pdf", ".pdf")]
    [InlineData("application/vnd.openxmlformats-officedocument.wordprocessingml.document", ".docx")]
    [InlineData("text/csv; charset=utf-8", ".csv")]
    [InlineData("TEXT/PLAIN", ".txt")]
    public void MapsMediaTypeToExtension(string mediaType, string expected)
    {
        Assert.Equal(expected, DirectFileTypes.GetExtensionForMediaType(mediaType));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("text/html")]
    [InlineData("application/vnd.apple.mpegurl")]
    public void UnknownMediaTypeHasNoExtension(string? mediaType)
    {
        Assert.Null(DirectFileTypes.GetExtensionForMediaType(mediaType));
    }

    [Theory]
    [InlineData("video/webm", true)]
    [InlineData("audio/flac", true)]
    [InlineData("application/octet-stream", true)]
    [InlineData("application/epub+zip", true)]
    [InlineData("text/html", false)]
    [InlineData("application/dash+xml", false)]
    [InlineData("application/vnd.apple.mpegurl", false)]
    [InlineData(null, false)]
    public void ClassifiesDirectFileMediaTypes(string? mediaType, bool expected)
    {
        Assert.Equal(expected, DirectFileTypes.IsDirectFileMediaType(mediaType));
    }

    [Theory]
    [InlineData("https://example.test/a/video.MKV?token=1", true)]
    [InlineData("https://example.test/notes.txt", true)]
    [InlineData("https://example.test/book.pdf#page=2", true)]
    [InlineData("https://example.test/index.m3u8", false)]
    [InlineData("https://example.test/manifest.mpd", false)]
    [InlineData("https://example.test/page.html", false)]
    [InlineData("https://example.test/noextension", false)]
    [InlineData("not a url", false)]
    public void DetectsKnownExtensionsInUrl(string url, bool expected)
    {
        Assert.Equal(expected, DirectFileTypes.UrlHasKnownExtension(url));
    }
}
