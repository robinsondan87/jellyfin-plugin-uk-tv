// SPDX-License-Identifier: GPL-3.0-only
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.UkTv;

public sealed class Settings : BasePluginConfiguration
{
    public string GuideUrl { get; set; } = string.Empty;
    public Channel[] Channels { get; set; } = [];
    public bool Enabled { get; set; }
}

public sealed class Plugin : BasePlugin<Settings>, IHasWebPages
{
    public static Plugin? Instance { get; private set; }
    public Plugin(IApplicationPaths paths, IXmlSerializer serializer) : base(paths, serializer)
    {
        Instance = this;
    }

    public override string Name => "UK TV";
    public override Guid Id => new("371991d2-f0b8-4da4-b001-d3df06d6942f");
    public override string Description => "Browse the built-in UK TV guide, open broadcaster websites and connect authorised streams.";

    public IEnumerable<PluginPageInfo> GetPages() =>
    [
        new PluginPageInfo
        {
            Name = "UkTvGuide",
            DisplayName = "UK TV Guide",
            EnableInMainMenu = true,
            MenuIcon = "live_tv",
            EmbeddedResourcePath = "Jellyfin.Plugin.UkTv.guide.html"
        },
        new PluginPageInfo
        {
            Name = "UkTv",
            DisplayName = "UK TV settings",
            EnableInMainMenu = true,
            MenuIcon = "settings",
            EmbeddedResourcePath = "Jellyfin.Plugin.UkTv.page.html"
        }
    ];
}
