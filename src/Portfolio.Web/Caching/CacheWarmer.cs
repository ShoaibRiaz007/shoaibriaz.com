using System.Net;
using System.Xml.Linq;
using Microsoft.AspNetCore.OutputCaching;

namespace Portfolio.Caching;

/// <summary>
/// Keeps every public page ready in the output cache, so no visitor waits for the free database to wake up. Requests
/// each page of the sitemap from this same server at startup, shortly after an admin change, and twice a day.
/// </summary>
public sealed class CacheWarmer : BackgroundService
{
    /// <summary>Longer than <see cref="Interval"/>, so pages are replaced before they expire.</summary>
    public static readonly TimeSpan PageLifetime = TimeSpan.FromHours(24);
    public static readonly TimeSpan Interval = TimeSpan.FromHours(12);
    /// <summary>Lets a burst of edits finish first. The second clearing after it also drops any page that was being
    /// built from the old content while the change was saved.</summary>
    private static readonly TimeSpan SettleTime = TimeSpan.FromSeconds(5);

    private readonly SemaphoreSlim _changed = new(0, 1);
    private readonly IOutputCacheStore _cache;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly ILogger<CacheWarmer> _log;
    private readonly Uri _self;

    public CacheWarmer(IOutputCacheStore cache, IHostApplicationLifetime lifetime, IConfiguration config, ILogger<CacheWarmer> log)
    {
        _cache = cache; _lifetime = lifetime; _log = log;
        _self = new Uri($"http://127.0.0.1:{config["PORT"] ?? "8080"}");
    }

    /// <summary>Call after a content change.</summary>
    public void ContentChanged()
    {
        try { _changed.Release(); }
        catch (SemaphoreFullException) { /* a refresh is already waiting to run */ }
    }

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var onStarted = _lifetime.ApplicationStarted.Register(started.SetResult);
        await started.Task.WaitAsync(stop);

        using var http = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false }) { Timeout = TimeSpan.FromMinutes(1) };
        while (!stop.IsCancellationRequested)
        {
            try
            {
                await _cache.EvictByTagAsync("content", stop);
                var pages = await WarmAsync(http, _self, stop);
                _log.LogInformation("{Count} public pages are ready in the cache.", pages);
            }
            catch (Exception ex) when (!stop.IsCancellationRequested)
            {
                // Visitors still get their pages, only slower.
                _log.LogWarning(ex, "The public pages could not be prepared.");
            }
            if (await _changed.WaitAsync(Interval, stop)) await Task.Delay(SettleTime, stop);
        }
    }

    /// <summary>Requests every page under the address visitors use (cached pages are kept per host and scheme) and
    /// returns how many answered.</summary>
    public static async Task<int> WarmAsync(HttpClient http, Uri self, CancellationToken ct)
    {
        var (status, sitemap) = await GetAsync(http, self, new Uri(self, "/sitemap.xml"), ct);
        if (status != HttpStatusCode.OK) throw new HttpRequestException($"The sitemap answered {(int)status}.");
        var pages = XDocument.Parse(sitemap).Descendants().Where(e => e.Name.LocalName == "loc").Select(e => new Uri(e.Value)).ToList();
        if (pages.Count == 0) return 0;

        var ready = 0;
        // The home page is first in the sitemap; the 3D island needs /api/site.
        foreach (var page in pages.Take(1).Append(new Uri(pages[0], "/api/site")).Concat(pages.Skip(1))
                     .Append(new Uri(pages[0], "/sitemap.xml")).Append(new Uri(pages[0], "/robots.txt")))
        {
            if ((await GetAsync(http, self, page, ct)).Status == HttpStatusCode.OK) ready++;
        }
        return ready;
    }

    private static async Task<(HttpStatusCode Status, string Body)> GetAsync(HttpClient http, Uri self, Uri page, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(self, page.PathAndQuery));
        request.Headers.Host = page.Authority;
        request.Headers.Add("X-Forwarded-Proto", page.Scheme);
        using var response = await http.SendAsync(request, ct);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(ct));
    }
}
