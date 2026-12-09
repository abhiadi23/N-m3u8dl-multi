# N-m3u8dl-multi

A fork of **[N_m3u8DL-RE](https://github.com/nilaoda/N_m3u8DL-RE)** by **[nilaoda](https://github.com/nilaoda)**, with extra support for downloading plain video, audio and document files directly.

> **All credit for the core project goes to nilaoda and the original contributors.**
> The streaming engine, parsers, decryption, muxing, CLI and everything not listed under "What's added" below are their work. This fork only adds a small layer on top. If you want the official, actively maintained tool, use the original repository.

---

## What's added in this fork

The original tool is built for streaming manifests (HLS `.m3u8`, DASH `.mpd`, MSS `.ism`). It already has a direct-download path for plain files, but it recognised only a short list of file types. This fork widens that list so more files are downloaded as-is, with no mux step.

| Category | Formats |
| --- | --- |
| Video | mp4, mkv, webm, mov, avi, flv, wmv, mpg/mpeg, 3gp, ogv, ts |
| Audio | mp3, m4a, aac, flac, wav, ogg, opus, wma, mka, weba |
| Documents | pdf, doc, docx, xls, xlsx, ppt, pptx, odt, ods, odp, epub, rtf, txt, csv, md |
| Archives | zip, rar, 7z, gz, tar |
| Subtitles | srt, vtt (ass and ssa when the URL ends in them) |

### How it works

- **`DirectFileTypes.cs` (new):** a lookup table of content types and file extensions for the formats above.
- **`HTTPUtil.cs`:** a response is treated as a direct file download when its content type is a known file type, it carries a `Content-Disposition: attachment` header, or the URL ends in a known file extension. Playlist detection still runs first, so `.m3u8` and `.mpd` links behave exactly as before. `.xml`, `.json` and `.html` are deliberately not treated as files.
- **`BinaryDownloadRunner.cs`:** when a URL has no file extension, the saved name now gets one from the content type (for example `.pdf`, `.mkv`, `.mp3`) instead of `.bin`.
- **Tests:** `DirectFileTypesTests.cs` covers the type mapping and URL detection.

### Behaviour change

An `audio/mp4` response with no extension in its URL is now saved as `.m4a` instead of `.mp4`.

### Status

The new type-detection code was compiled and checked in isolation with a .NET SDK. The full solution build, the complete xunit suite and real network downloads have not been run for this fork yet. Please build and test before depending on it, and open an issue if something breaks.

---

## Usage

Direct file downloads use the same command as the original tool:

```bash
# A video file
N-m3u8dl-multi "https://example.com/video.mkv" --save-dir out

# A document
N-m3u8dl-multi "https://example.com/report.pdf" --save-name report

# Several connections, custom header, speed limit
N-m3u8dl-multi "https://example.com/music.flac" --thread-count 8 -H "Referer: https://example.com" --max-speed 5M
```

Streaming URLs (`.m3u8`, `.mpd`, `.ism`) work as in the original, including track selection, decryption, live recording and muxing with `-M format=mkv` or `-M format=mp4`.

Mux, decryption, range and save-pattern options are rejected for direct file downloads, so the saved file is exactly what the server sent.

For the full option list, run `--help` or see the original documentation in [README.en.md](README.en.md) (English) and [README.zh-CN.md](README.zh-CN.md) (Chinese).

> The executable and project names inside the code are still `N_m3u8DL-RE`. Use whichever name your build produces.

---

## Building from source

Requires the [.NET SDK](https://dotnet.microsoft.com/download) version used by the project (see `src/N_m3u8DL-RE/N_m3u8DL-RE.csproj`).

```bash
cd src/N_m3u8DL-RE
dotnet build -c Release

# Run the tests
cd ../N_m3u8DL-RE.Tests
dotnet test
```

Muxing and decryption need external tools, as in the original: [FFmpeg](https://ffmpeg.org/), optionally [mkvmerge](https://mkvtoolnix.download/), [mp4decrypt](https://www.bento4.com/) or [shaka-packager](https://github.com/shaka-project/shaka-packager). Plain direct downloads do not need them.

---

## Credits and license

- **Original project:** [nilaoda/N_m3u8DL-RE](https://github.com/nilaoda/N_m3u8DL-RE), Copyright (c) 2022 nilaoda.
- **Fork additions:** [abhiadi23](https://github.com/abhiadi23).

This project is released under the **MIT License**, the same as the original. The `LICENSE` file keeps the original copyright notice, as the license requires.

Only download content you have the right to save. This tool does not bypass DRM, and you are responsible for how you use it.
