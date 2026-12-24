# UK TV for Jellyfin

[![Build and test](https://github.com/robinsondan87/jellyfin-plugin-uk-tv/actions/workflows/build.yml/badge.svg)](https://github.com/robinsondan87/jellyfin-plugin-uk-tv/actions/workflows/build.yml)

A small, independent UK internet TV plugin for Jellyfin 12.4. No aerial, physical tuner or extra home automation software required.

**0.3.0 preview** · Browse 26 UK channels in a searchable web guide, with now, next and upcoming programmes. No import is needed for the guide. BBC One offers London and West Midlands schedules. Other regional variations may differ.

The server automatically requests the UK1 XMLTV feed from [EPGShare01](https://epgshare01.online/) at startup and every four hours. It retains the last successful result in memory and retries after 15 minutes on failure. Coverage and accuracy depend on the provider.

- **Broadcaster links** open websites including ITVX, Channel 4 and 5's live guide. You may need to choose Live, sign in or have a subscription. TV app launch is unverified.
- **Open in Jellyfin** appears for a unique matching native channel by name. You need a Jellyfin Web session for that channel. The guide does not supply streaming rights or install video feeds. It is separate from Jellyfin's native Live TV grid.

## UK TV Licence

In the UK, you need a TV Licence to watch or record live TV on any service or to watch BBC iPlayer, including on-demand programmes. See [GOV.UK](https://www.gov.uk/find-licences/tv-licence) for the rules. Follow the broadcaster’s terms and any location or account requirements. A TV Licence does not grant permission to redistribute streams or listings.

## Try the preview

1. Use a separate Jellyfin 12.4 test server. Back up its configuration before installing.
2. Download the ZIP from [GitHub releases](https://github.com/robinsondan87/jellyfin-plugin-uk-tv/releases) or build from source below. For an upgrade, stop Jellyfin and move the previous UK TV plugin directory outside the plugins folder first.
3. Extract only `Jellyfin.Plugin.UkTv.dll` into a new `UK TV_0.3.0.0` directory under the server's plugins directory. In the official Docker image use `/config/plugins/UK TV_0.3.0.0/`. Give the Jellyfin service account ownership and write access to the directory.
4. Restart Jellyfin. Open `/UkTv/Watch` under your Jellyfin server base URL over HTTPS. Choose **Sign in with Quick Connect** and enter the code in your signed-in Jellyfin profile under **Quick Connect**. The account needs Live TV access. The page holds your token in memory. Use **Sign out** before leaving.
5. Administrators can also open **UK TV Guide** from Jellyfin Web's dashboard menu. For optional native playback open **UK TV settings**, choose your private catalogue and select **Set up channels and guide**. After refresh, check **Live TV → Guide**.

### Optional native catalogue

Copy [catalogue.example.json](catalogue.example.json) to a private location. The example contains placeholders. Replace them with your own authorised sources.

- **GuideUrl** is the direct HTTPS URL of an XMLTV file, optionally gzip compressed. Redirects are disabled.
- **Number** is a unique positive integer. Avoid collisions with other channel numbers on your server.
- **Name** is the display name.
- **GuideId** must exactly match the corresponding XMLTV channel ID, including its regional variant. Use each ID once.
- **Stream** is an authorised HTTPS media stream that Jellyfin can play directly. Broadcaster home pages are unsuitable here.

Save the whole list together. Importing a new catalogue replaces the managed list. You can resync the saved catalogue by pressing the setup button with no file selected. When no listings match, the plugin keeps the previous generated files and retries in 15 minutes. With partial matches, channels without listings stay playable. Check the Jellyfin server log for the number of channels matched. The upstream provider determines the available date range.

Other manually added sources are left alone.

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
