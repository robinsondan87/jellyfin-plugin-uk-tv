# UK TV for Jellyfin

[![Build and test](https://github.com/robinsondan87/jellyfin-plugin-uk-tv/actions/workflows/build.yml/badge.svg)](https://github.com/robinsondan87/jellyfin-plugin-uk-tv/actions/workflows/build.yml)

A small, independent UK internet TV plugin for Jellyfin 12.4. No aerial, physical tuner or extra home automation software required.

**0.2.0 preview** · UK TV turns a private channel catalogue into Jellyfin channels and programme listings. The admin page runs in Jellyfin Web. It has two routes to watching TV.

| Route | What happens |
| --- | --- |
| Watch in Jellyfin | Import your catalogue once. UK TV generates the playlist and XMLTV files, registers both sources and refreshes the listings every four hours. Jellyfin handles channels, guide refresh and playback through its built-in Live TV support. |
| Watch with a broadcaster | Open BBC iPlayer, ITVX, Channel 4, 5, S4C Clic or U in a new browser tab. Sign in with the broadcaster where required. |

There are no bundled streams, guide feeds, credentials or subscription services. Broadcaster websites are external links. They do not become native channels. Fire TV app handoff and a viewer-facing directory are future work.

## UK TV Licence

In the UK, you need a TV Licence to watch or record live TV on any service or to watch BBC iPlayer, including on-demand programmes. See [GOV.UK](https://www.gov.uk/find-licences/tv-licence) for the rules. Follow the broadcaster’s terms and any location or account requirements. A TV Licence does not grant permission to redistribute streams or listings.

## Try the preview

1. Use a separate Jellyfin 12.4 test server. Back up its configuration before installing.
2. Download the plugin artifact from a successful [main branch build](https://github.com/robinsondan87/jellyfin-plugin-uk-tv/actions/workflows/build.yml?query=branch%3Amain) while signed in to GitHub, or build from source below.
3. Extract `Jellyfin.Plugin.UkTv.dll` into a new `UK TV_0.2.0.0` directory under the server's plugins directory. In the official Docker image this is `/config/plugins/UK TV_0.2.0.0/`. Make the file readable by Jellyfin.
4. Restart the test server and open **Dashboard → Plugins → UK TV** in Jellyfin Web as an administrator.
5. Choose your private JSON file and click **Set up channels and guide**. The first sync starts within about ten seconds, followed by a Jellyfin guide refresh.
6. Open **Live TV → Guide**. The managed playlist appears as UK TV in Live TV settings. The advanced section still accepts individual sources.

### Prepare a catalogue

Copy [catalogue.example.json](catalogue.example.json) to a private location. The example contains placeholders. Replace them with your own authorised sources.

- **GuideUrl** is the direct HTTPS URL of an XMLTV file, optionally gzip compressed. Redirects are disabled.
- **Number** is a unique positive integer. Avoid collisions with other channel numbers on your server.
- **Name** is the display name.
- **GuideId** must exactly match the corresponding XMLTV channel ID, including its regional variant. Use each ID once.
- **Stream** is an authorised HTTPS media stream that Jellyfin can play directly. Broadcaster home pages are unsuitable here.

Save the whole list together. Importing a new catalogue replaces the managed list. You can resync the saved catalogue by pressing the setup button with no file selected. When no listings match, the plugin keeps the previous generated files and retries in 15 minutes. With partial matches, channels without listings stay playable. Check the Jellyfin server log for the number of channels matched. The upstream provider determines the available date range.

For upgrades, stop Jellyfin and move the previous UK TV plugin directory outside the plugins folder before installing the new DLL. Other manually added sources are left alone.

Only configure sources you trust and are authorised to use. Jellyfin fetches addresses from the server network and stores them in its Live TV configuration. Avoid sharing tokenised playlist URLs, configuration, raw logs or screenshots containing secrets.

### Remove the preview

Select **Stop automatic sync** before removing managed sources. Remove any sources you added under Jellyfin's Live TV settings. Stop Jellyfin, remove the plugin directory and start Jellyfin again. Removing the DLL alone leaves your Live TV sources and generated files in place. Treat the UK TV plugin settings and the server data directory’s uk-tv folder as private.

## Build locally

Install the .NET 10 SDK and Node.js 22 or later. From the repository root run:

```sh
dotnet restore src --locked-mode
dotnet build src -c Release --no-restore --warnaserror
dotnet run --project tests/LineupTests.csproj -c Release
node --test tests/page.test.cjs
```

The DLL is in `src/bin/Release/net10.0/`. GitHub Actions runs the same steps on GitHub-hosted runners. Builds do not deploy to a server.

## What's next

- Show channel and guide coverage after adding a source.
- Test provider handoff on Android TV and Fire TV, including missing-app and sign-in behaviour.
- Publish a versioned Jellyfin catalogue manifest after the preview stabilises.
- Consider optional hardware tuner support later.

## Contribute

Issues and small pull requests are welcome. Include your Jellyfin version, client, expected behaviour and steps to reproduce using synthetic data. Please do not submit stream lists, broadcaster artwork or copied programme data. Run the checks above before opening a pull request.

Inspired by the approach to UK television discovery in [TellyGrid](https://github.com/lozza/TellyGrid). This project is independently implemented and unaffiliated with Jellyfin or any broadcaster.

Licensed under [GPL-3.0-only](LICENSE).
