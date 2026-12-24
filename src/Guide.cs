// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;
using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;
using MediaBrowser.Common.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.UkTv;

public record Programme(long Start, long End, string Title);
public record GuideData(DateTimeOffset? Updated, Dictionary<string, List<Programme>> Listings);

[ApiController]
[Route("UkTv")]
[Authorize(Policy = Policies.LiveTvAccess)]
public sealed class GuideController : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("Watch")]
    public IActionResult Watch()
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        Response.Headers["Content-Security-Policy"] = "default-src 'none'; style-src 'unsafe-inline'; script-src 'unsafe-inline'; connect-src 'self'; frame-ancestors 'none'; base-uri 'none'";
        return File(typeof(GuideController).Assembly.GetManifestResourceStream("Jellyfin.Plugin.UkTv.guide.html")!, "text/html; charset=utf-8");
    }

    [HttpGet("Guide")]
    public GuideData Guide() => GuideLoader.Current;
}

internal sealed class GuideLoader(ILogger<GuideLoader> logger) : BackgroundService
{
    internal static volatile GuideData Current = new(null, new());
    private const string Feed = "https://epgshare01.online/epgshare01/epg_ripper_UK1.xml.gz";
    internal static readonly HashSet<string> Ids = new(StringComparer.Ordinal)
    {
        "BBC.One.Lon.HD.uk", "BBC.One.WM.HD.uk", "BBC.Two.HD.uk", "ITV1.HD.uk", "Channel.4.HD.uk",
        "Channel.5.HD.uk", "BBC.Four.HD.uk", "BBC.Three.HD.uk", "CBBC.HD.uk", "CBeebies.HD.uk",
        "BBC.NEWS.HD.uk", "BBC.Parliament.HD.uk", "GB.News.HD.uk", "BLAZE.uk", "CNBC.HD.uk",
        "True.Crime.uk", "TalkRadio.(TalkTV).uk", "S4C.HD.uk", "ITV2.HD.uk", "ITV3.HD.uk",
        "ITV4.HD.uk", "E4.HD.uk", "More4.HD.uk", "Film4.HD.uk", "5.USA.uk", "5STAR.uk", "5ACTION.uk"
    };

    internal static long? Timestamp(string? value)
    {
        if (value == null || value.Length != 20) return null;
        return DateTimeOffset.TryParseExact(value.Insert(18, ":"), "yyyyMMddHHmmss zzz",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var time) ? time.ToUnixTimeMilliseconds() : null;
    }

    internal static GuideData Parse(Stream xml, DateTimeOffset now)
    {
        using var reader = XmlReader.Create(xml, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Ignore, XmlResolver = null, MaxCharactersInDocument = 64000000
        });
        var listings = new Dictionary<string, List<Programme>>();
        while (!reader.EOF)
        {
            if (reader.NodeType == XmlNodeType.Element && reader.LocalName == "programme"
                && reader.GetAttribute("channel") is string id && Ids.Contains(id))
            {
                var item = (XElement)XNode.ReadFrom(reader);
                var title = ((string?)item.Element("title"))?.Trim();
                if (Timestamp((string?)item.Attribute("start")) is not long start ||
                    Timestamp((string?)item.Attribute("stop")) is not long end ||
                    end <= start || end <= now.ToUnixTimeMilliseconds() || string.IsNullOrWhiteSpace(title)) continue;
                if (!listings.TryGetValue(id, out var rows)) listings[id] = rows = new();
                rows.Add(new Programme(start, end, title));
            }
            else reader.Read();
        }
        if (listings.Count == 0) throw new InvalidDataException("No current listings.");
        foreach (var row in listings.Values) row.Sort((a, b) => a.Start.CompareTo(b.Start));
        return new GuideData(now, listings);
    }

    protected override async Task ExecuteAsync(CancellationToken token)
    {
        using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromSeconds(35), MaxResponseContentBufferSize = 16000000
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Jellyfin-UK-TV/0.3");
        while (!token.IsCancellationRequested)
        {
            var interval = TimeSpan.FromHours(4);
            try
            {
                var bytes = await client.GetByteArrayAsync(Feed, token);
                using var gzip = new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress);
                Current = Parse(gzip, DateTimeOffset.UtcNow);
                logger.LogInformation("UK TV guide refreshed for {Count} schedule IDs", Current.Listings.Count);
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                logger.LogWarning("UK TV guide refresh failed ({Reason}). Retrying in 15 minutes.", ex.GetType().Name);
                interval = TimeSpan.FromMinutes(15);
            }
            await Task.Delay(interval, token);
        }
    }
}
