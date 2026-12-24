// SPDX-License-Identifier: GPL-3.0-only
using System.IO.Compression;
using MediaBrowser.Model.Tasks;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Controller.LiveTv;
using MediaBrowser.Controller.Plugins;
using MediaBrowser.Model.LiveTv;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.UkTv;

public sealed class Registration : IPluginServiceRegistrator
{
    public void RegisterServices(IServiceCollection services, IServerApplicationHost applicationHost)
    {
        services.AddHostedService<GuideLoader>();
        services.AddHostedService<AutoSetup>();
    }
}

internal sealed class AutoSetup(IServiceProvider services, ILogger<AutoSetup> log) : BackgroundService
{
    private static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(40), MaxResponseContentBufferSize = 32000000
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Settings? previous = null;
        var next = DateTime.MinValue;
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            var settings = Plugin.Instance?.Configuration;
            if (settings == null || !settings.Enabled || settings.Channels.Length == 0) continue;
            if (settings == previous && DateTime.UtcNow < next) continue;
            previous = settings;
            try
            {
                await Sync(settings, stoppingToken);
                next = DateTime.UtcNow.AddHours(4);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                log.LogWarning("UK TV sync failed ({Reason}). Check the server address and channel matches. Retrying in 15 minutes.", ex.GetType().Name);
                next = DateTime.UtcNow.AddMinutes(15);
            }
        }
    }

    private async Task Sync(Settings settings, CancellationToken token)
    {
        if (!Lineup.TrustedFormat(settings.GuideUrl)) throw new InvalidDataException("Expected HTTPS guide.");
        using var request = new HttpRequestMessage(HttpMethod.Get, settings.GuideUrl);
        request.Headers.UserAgent.ParseAdd("Jellyfin-UK-TV/0.2");
        using var response = await Client.SendAsync(request, token);
        response.EnsureSuccessStatusCode();
        var bytes = await response.Content.ReadAsByteArrayAsync(token);
        using var input = new MemoryStream(bytes);
        using var gzip = bytes is [0x1f, 0x8b, ..] ? new GZipStream(input, CompressionMode.Decompress) : null;
        var lineup = Lineup.Build(settings.Channels, (Stream?)gzip ?? input);
        if (Plugin.Instance?.Configuration != settings) return;
        using var scope = services.CreateScope();
        var config = scope.ServiceProvider.GetRequiredService<IServerConfigurationManager>();
        var folder = Path.Combine(config.ApplicationPaths.DataPath, "uk-tv");
        Directory.CreateDirectory(folder);
        var channels = Path.Combine(folder, "channels.m3u");
        var guide = Path.Combine(folder, "guide.xml");
        bool guideChanged = !File.Exists(guide) || File.ReadAllText(guide) != lineup.Guide;
        bool changed = !File.Exists(channels) || File.ReadAllText(channels) != lineup.Playlist;
        foreach (var (path, contents) in new[] { (guide, lineup.Guide), (channels, lineup.Playlist) })
        {
            await File.WriteAllTextAsync(path + ".new", contents, token);
            File.Move(path + ".new", path, true);
        }

        var options = config.GetConfiguration<LiveTvOptions>("livetv");
        var tuner = options.TunerHosts.FirstOrDefault(x => x.Url == channels && x.Type == "m3u");
        if (tuner == null || changed)
        {
            tuner = await scope.ServiceProvider.GetRequiredService<ITunerHostManager>().SaveTunerHost(
                tuner ?? new TunerHostInfo { Type = "m3u", Url = channels, FriendlyName = "UK TV" });
        }
        var listings = options.ListingProviders.FirstOrDefault(x => x.Path == guide && x.Type == "xmltv");
        if (listings == null || !listings.EnabledTuners.Contains(tuner.Id))
        {
            listings ??= new ListingsProviderInfo { Type = "xmltv", Path = guide };
            listings.EnableAllTuners = false;
            listings.EnabledTuners = [tuner.Id];
            await scope.ServiceProvider.GetRequiredService<IListingsManager>().SaveListingProvider(listings, false, false);
        }
        else if (guideChanged && !changed)
        {
            var tasks = scope.ServiceProvider.GetRequiredService<ITaskManager>();
            var refresh = tasks.ScheduledTasks.FirstOrDefault(t => t.ScheduledTask.Key == "RefreshGuide");
            if (refresh != null) tasks.QueueScheduledTask(refresh.ScheduledTask, new TaskOptions());
        }
        log.LogInformation("UK TV synced {Count} channels with programme listings", lineup.Count);
    }
}
