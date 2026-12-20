namespace N_m3u8DL_RE.Common.Util
{
    public static class HTTPUtil
    {
        public static readonly HttpClient AppHttpClient = new(new SocketsHttpHandler { MaxConnectionsPerServer = 1024 }) { Timeout = TimeSpan.FromSeconds(100) };
        public static HttpRequestMessage CreateRequest(HttpMethod method, string url, HttpClient? client = null)
            => new(method, url) { Version = System.Net.HttpVersion.Version11 };
    }
}
