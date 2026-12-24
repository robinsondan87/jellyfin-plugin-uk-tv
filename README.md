# UK TV for Jellyfin

[![Build and test](https://github.com/robinsondan87/jellyfin-plugin-uk-tv/actions/workflows/build.yml/badge.svg)](https://github.com/robinsondan87/jellyfin-plugin-uk-tv/actions/workflows/build.yml)

A small, independent UK internet TV plugin for Jellyfin 12.4. No aerial, physical tuner or extra home automation software required.

**0.1.0 preview** · The first version is an administrator page in Jellyfin Web. It has two routes to watching TV.

| Route | What happens |
| --- | --- |
| Watch in Jellyfin | Add an authorised M3U playlist and optional XMLTV guide. Jellyfin handles channels, guide refresh and playback through its built-in Live TV support. |
| Watch with a broadcaster | Open BBC iPlayer, ITVX, Channel 4, 5, S4C Clic or U in a new browser tab. Sign in with the broadcaster where required. |

There are no bundled streams, guide feeds, credentials or subscription services. Broadcaster websites are external links. They do not become native channels. Fire TV app handoff and a viewer-facing directory are future work.

## Try the preview

1. Use a separate Jellyfin 12.4 test server. Back up its configuration before installing.
2. Download the plugin artifact from a successful [main branch build](https://github.com/robinsondan87/jellyfin-plugin-uk-tv/actions/workflows/build.yml?query=branch%3Amain) while signed in to GitHub, or build from source below.
3. Extract `Jellyfin.Plugin.UkTv.dll` into a new `UK TV_0.1.0.0` directory under the server's plugins directory. In the official Docker image this is `/config/plugins/UK TV_0.1.0.0/`. Make the file readable by Jellyfin.
4. Restart the test server and open **Dashboard → Plugins → UK TV** in Jellyfin Web as an administrator.
5. Choose a playlist or guide and enter an HTTPS URL or absolute Unix file path visible to the server. Add each source separately. Use HTTP(S) stream addresses inside playlists. Match the playlist `tvg-id` to the XMLTV channel ID.
6. Allow time for **Refresh Guide** to finish, then open **Live TV → Channels**. A saved source does not guarantee a playable stream.

Only configure sources you trust and are authorised to use. Jellyfin fetches addresses from the server network and stores them in its Live TV configuration. Avoid sharing tokenised playlist URLs, configuration, raw logs or screenshots containing secrets.

### Remove the preview

Remove any sources you added under Jellyfin's Live TV settings. Stop Jellyfin, remove the plugin directory and start Jellyfin again. Removing the DLL alone leaves your Live TV sources in place.

## Build locally

Install the .NET 10 SDK and Node.js 22 or later. From the repository root run:

```sh
dotnet restore src --locked-mode
dotnet build src -c Release --no-restore --warnaserror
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
