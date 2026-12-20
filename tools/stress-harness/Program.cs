using System.Net;
using System.Security.Cryptography;
using System.Collections.Concurrent;
using N_m3u8DL_RE.Common.Entity;
using N_m3u8DL_RE.DownloadManager;

var sizeMiB = int.Parse(args.ElementAtOrDefault(0) ?? "96");
var blockMiB = int.Parse(args.ElementAtOrDefault(1) ?? "0");   // 0 = library default
var threads = int.Parse(args.ElementAtOrDefault(2) ?? "8");
var mode = args.ElementAtOrDefault(3) ?? "faults";
var faults = mode == "faults";
var storm = mode == "storm";
var t0 = System.Diagnostics.Stopwatch.StartNew();
int peakStorm = 0, peakAfter = 0, stormHits = 0;
System.Diagnostics.Stopwatch? stormStart = null;

var data = new byte[sizeMiB * 1024 * 1024];
new Random(42).NextBytes(data);
var expected = Convert.ToHexString(SHA256.HashData(data));

var port = Random.Shared.Next(20000, 40000);
var listener = new HttpListener();
listener.Prefixes.Add($"http://127.0.0.1:{port}/");
listener.Start();

var perStart = new ConcurrentDictionary<long, int>();
int inflight = 0, maxInflight = 0, injected = 0, rangeReqs = 0, fullReqs = 0;
var rnd = new Random(7);
object rl = new();
double R() { lock (rl) return rnd.NextDouble(); }
int RI(int n) { lock (rl) return rnd.Next(n); }

async Task Handle(HttpListenerContext ctx)
{
    var cur = Interlocked.Increment(ref inflight);
    int snap; do { snap = maxInflight; } while (cur > snap && Interlocked.CompareExchange(ref maxInflight, cur, snap) != snap);
    try
    {
        var res = ctx.Response;
        res.AddHeader("Accept-Ranges", "bytes");
        res.AddHeader("ETag", "\"v1\"");
        var rh = ctx.Request.Headers["Range"];
        if (rh == null)
        {
            Interlocked.Increment(ref fullReqs);
            res.ContentLength64 = data.Length;
            try { await res.OutputStream.WriteAsync(data.AsMemory(0, Math.Min(data.Length, 64 * 1024))); await Task.Delay(50); } catch { }
            try { res.Abort(); } catch { }
            return;
        }
        Interlocked.Increment(ref rangeReqs);
        var parts = rh.Replace("bytes=", "").Split('-');
        long from = long.Parse(parts[0]), to = long.Parse(parts[1]);
        if (to >= data.Length) to = data.Length - 1;
        if (from != 0 || to != 0) perStart.AddOrUpdate(from, 1, (_, v) => v + 1);
        await Task.Delay(RI(150));
        if (storm)
        {
            if (stormStart == null) Interlocked.CompareExchange(ref stormStart, System.Diagnostics.Stopwatch.StartNew(), null);
            var el = stormStart!.Elapsed.TotalSeconds;
            var inStorm = el < 3.0;
            if (inStorm) { if (cur > peakStorm && el > 1.0) peakStorm = cur; }
            else if (cur > peakAfter) peakAfter = cur;
            if (inStorm && R() < 0.6) { Interlocked.Increment(ref stormHits); res.StatusCode = 429; res.Close(); return; }
        }
        if (faults)
        {
            var r = R();
            if (r < 0.04) { Interlocked.Increment(ref injected); res.StatusCode = 429; res.AddHeader("Retry-After", "0"); res.Close(); return; }
            if (r < 0.08) { Interlocked.Increment(ref injected); res.StatusCode = 503; res.Close(); return; }
            if (r < 0.11) { Interlocked.Increment(ref injected); res.StatusCode = 200; res.Close(); return; } // bad range answer
        }
        res.StatusCode = 206;
        res.AddHeader("Content-Range", $"bytes {from}-{to}/{data.Length}");
        res.ContentLength64 = to - from + 1;
        var len = (int)(to - from + 1);
        if (faults && R() < 0.04 && len > 4096)
        {
            Interlocked.Increment(ref injected);
            await res.OutputStream.WriteAsync(data.AsMemory((int)from, len / 3));
            res.Abort(); return;
        }
        await res.OutputStream.WriteAsync(data.AsMemory((int)from, len));
        res.Close();
    }
    catch { }
    finally { Interlocked.Decrement(ref inflight); }
}

_ = Task.Run(async () => { while (true) { var c = await listener.GetContextAsync(); _ = Task.Run(() => Handle(c)); } });

var url = $"http://127.0.0.1:{port}/file.mkv";
using var client = new HttpClient(new SocketsHttpHandler { MaxConnectionsPerServer = 1024 }) { Timeout = TimeSpan.FromSeconds(100) };
var resp = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
var stream = await resp.Content.ReadAsStreamAsync();
using var source = new WebSourceResult("", url, resp, stream);
var outPath = Path.Combine(Path.GetTempPath(), $"harness-{Guid.NewGuid():N}.mkv");
var mgr = blockMiB == 0 ? new BinaryDownloadManager(client, readTimeout: TimeSpan.FromSeconds(15))
                        : new BinaryDownloadManager(client, blockSize: blockMiB * 1024 * 1024, readTimeout: TimeSpan.FromSeconds(15));
long net = 0;
var sw = System.Diagnostics.Stopwatch.StartNew();
await mgr.DownloadAsync(source, outPath, new(), threads, 8, onDownloaded: d => net = d);
sw.Stop();
var actual = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(outPath)));
File.Delete(outPath);
var dupStarts = perStart.Count(kv => kv.Value > 1);
var totalDupReqs = perStart.Sum(kv => kv.Value - 1);
Console.WriteLine($"size={sizeMiB}MiB block={(blockMiB == 0 ? "default" : blockMiB + "MiB")} threads={threads} faults={faults}");
Console.WriteLine($"hash match      : {actual == expected}");
Console.WriteLine($"progress ended  : {net == data.Length} ({net})");
Console.WriteLine($"max in-flight   : {maxInflight} (threads={threads})");
Console.WriteLine($"range requests  : {rangeReqs}, full GETs: {fullReqs}, injected faults: {injected}");
Console.WriteLine($"blocks fetched >1x: {dupStarts}, extra requests: {totalDupReqs} (must be <= injected faults)");
Console.WriteLine($"elapsed         : {sw.Elapsed.TotalSeconds:0.0}s");
if (storm) Console.WriteLine($"storm 429s: {stormHits}, peak in-flight 1-3s into storm: {peakStorm}, peak after storm: {peakAfter}");
listener.Stop();
Environment.Exit(actual == expected && totalDupReqs <= injected + stormHits && net == data.Length ? 0 : 1);
