// SPDX-License-Identifier: GPL-3.0-only
using System.Xml;
using System.Xml.Linq;

namespace Jellyfin.Plugin.UkTv;

public sealed class Channel
{
    public int Number { get; set; }
    public string Name { get; set; } = "";
    public string GuideId { get; set; } = "";
    public string Stream { get; set; } = "";
}

internal record Lineup(string Playlist, string Guide, int Count)
{
    public static bool TrustedFormat(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var url) && url.Scheme == "https"
        && string.IsNullOrEmpty(url.UserInfo) && !value.Any(char.IsControl);

    public static Lineup Build(Channel[] channels, Stream xml)
    {
        var byId = new Dictionary<string, Channel>(StringComparer.Ordinal);
        var numbers = new HashSet<int>();
        foreach (var channel in channels)
        {
            if (channel.Number <= 0 || !numbers.Add(channel.Number)
                || string.IsNullOrWhiteSpace(channel.GuideId) || !byId.TryAdd(channel.GuideId, channel)
                || string.IsNullOrWhiteSpace(channel.Name) || channel.Name.Any(char.IsControl)
                || channel.Name.Contains('"') || !TrustedFormat(channel.Stream))
                throw new InvalidDataException("Invalid or duplicate channel.");
        }

        using var reader = XmlReader.Create(xml, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Ignore, XmlResolver = null, MaxCharactersInDocument = 64000000
        });
        var output = new List<string> { "#EXTM3U" };
        var tv = new XElement("tv");
        var programmes = new List<XElement>();
        var mapped = new HashSet<string>();
        while (!reader.EOF)
        {
            if (reader.NodeType == XmlNodeType.Element && reader.LocalName == "programme"
                && reader.GetAttribute("channel") is string id && byId.TryGetValue(id, out var channel))
            {
                var programme = (XElement)XNode.ReadFrom(reader);
                var title = ((string?)programme.Element("title"))?.Trim();
                if (string.IsNullOrWhiteSpace(title) || title.Equals(channel.Name, StringComparison.OrdinalIgnoreCase)
                    || programme.Attribute("start") == null || programme.Attribute("stop") == null) continue;
                mapped.Add(id);
                programme.SetAttributeValue("channel", channel.Number);
                programmes.Add(programme);
            }
            else reader.Read();
        }
        if (mapped.Count == 0) throw new InvalidDataException("No matching listings.");
        foreach (var channel in channels.OrderBy(c => c.Number))
        {
            int n = channel.Number;
            tv.Add(new XElement("channel", new XAttribute("id", n), new XElement("display-name", channel.Name)));
            output.Add($"#EXTINF:-1 tvg-id=\"{n}\" tvg-chno=\"{n}\",{channel.Name}");
            output.Add(channel.Stream);
        }
        tv.Add(programmes);
        return new Lineup(string.Join("\n", output) + "\n", tv.ToString(SaveOptions.DisableFormatting), mapped.Count);
    }
}
