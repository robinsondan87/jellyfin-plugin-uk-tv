// SPDX-License-Identifier: GPL-3.0-only
using System.Text;
using System.Xml.Linq;
using Jellyfin.Plugin.UkTv;

const string Xml = """
    <tv>
      <programme channel="regional" start="20261224120000 +0000" stop="20261224130000 +0000"><title>News &amp; Weather</title></programme>
      <programme channel="regional" start="20261224130000 +0000" stop="20261224140000 +0000"><title>Afternoon</title></programme>
      <programme channel="other" start="20261224120000 +0000" stop="20261224130000 +0000"><title>Wrong region</title></programme>
    </tv>
    """;
static Channel Example() => new() { Number = 1, Name = "Test & Demo", GuideId = "regional", Stream = "https://example.org/live" };
static Lineup Build(params Channel[] channels) => Lineup.Build(channels, new MemoryStream(Encoding.UTF8.GetBytes(Xml)));
var result = Build(Example());
var guide = XElement.Parse(result.Guide);
if (result.Count != 1 || !result.Playlist.Contains("tvg-id=\"1\"") ||
    guide.Elements("programme").Count() != 2 || guide.Elements("programme").Any(p => (string?)p.Attribute("channel") != "1")
    || guide.Element("channel")?.Element("display-name")?.Value != "Test & Demo")
    throw new Exception("Incorrect guide mapping");
static void Reject(params Channel[] channels)
{
    try { Build(channels); }
    catch (InvalidDataException) { return; }
    throw new Exception("Invalid catalogue accepted");
}
Reject(Example(), Example());
var missing = Example();
missing.GuideId = "no-match";
Reject(missing);
var invalid = Example();
invalid.Stream = "file:///etc/example";
Reject(invalid);
var injected = Example();
injected.Name = "Channel\n#EXTINF";
Reject(injected);
Console.WriteLine("Lineup checks passed");
