// SPDX-License-Identifier: GPL-3.0-only
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.UkTv;

public sealed class Plugin(IApplicationPaths paths, IXmlSerializer serializer)
    : BasePlugin<BasePluginConfiguration>(paths, serializer), IHasWebPages
{
    public override string Name => "UK TV";
    public override Guid Id => new("371991d2-f0b8-4da4-b001-d3df06d6942f");
    public override string Description => "Add authorised internet TV sources and visit UK broadcasters.";

    public IEnumerable<PluginPageInfo> GetPages() =>
    [
        new PluginPageInfo
        {
            Name = "UkTv",
            DisplayName = Name,
            EnableInMainMenu = true,
            MenuIcon = "live_tv",
            EmbeddedResourcePath = "Jellyfin.Plugin.UkTv.page.html"
        }
    ];
}
