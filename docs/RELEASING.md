# Releasing Sonora

No tag to push by hand: the [Release workflow](../.github/workflows/release.yml) publishes on its own.

| What you do | What is published |
|---|---|
| Merge a pull request into `main` | A **beta**, automatically: `1.4.1-beta.1`, `1.4.1-beta.2`… (the next patch after the latest stable release). Changes that only touch documentation, `docs/`, `.github/`, `tools/` or `website/` do not trigger one. |
| GitHub › **Actions › Release › Run workflow** (branch `main`), pick `patch`, `minor` or `major`, channel `stable` | A **stable** release: the latest stable version plus that step (v1.4.0 + `minor` = v1.5.0). It lists everything since the previous stable release, betas included. |
| The same button with channel `beta`, or a typed version such as `2.0.0-beta.1` | A beta with the number you want. A typed version replaces the step and the channel. |
| Push a tag (`git tag v1.0.0 && git push origin v1.0.0`) | That exact version, as before. |

To make a beta stable: once it has been tested, run the workflow with `stable`. Nothing is rebuilt from the tag of the beta; the stable build is made from the current `main`, so only merge what you want to ship.

Releases are only built from `main`. Only one release runs at a time.

The workflow tests, publishes, packs with [Velopack](https://velopack.io) and creates a GitHub release with:

| Asset | For |
|---|---|
| `SonoraApp-win-Setup.exe` | The installer. Installs for the current user (no administrator rights), adds the Start menu entry and the uninstaller, and installs the .NET 10 Desktop Runtime and WebView2 if they are missing. |
| `SonoraApp-win-Portable.zip` | No installation: unzip anywhere and run `Sonora.exe`. Needs the .NET 10 Desktop Runtime and WebView2 to be installed already. |
| `SonoraApp-<version>-full.nupkg`, `…-delta.nupkg`, `releases.win.json`, `RELEASES` | What the in-app updater reads. **Do not delete them** from a release. |

The release notes are the commit subjects since the previous tag, so write them for a reader.

[CHANGELOG.md](../CHANGELOG.md) is written by hand and shown in the app (*What's new*), where *Next version* takes the number of the build: add what users will notice under *Next version* in the pull request that changes it, and give that section its number and date before a stable release.

## Beta releases

Two update channels exist, chosen in *Settings › Updates*:

| Channel | Gets |
|---|---|
| **Stable** (default) | Ordinary releases only. |
| **Beta** | Versions still being tested, **and** every stable release (a tester moves on to the next stable version by itself). |

A version with a pre-release part (`1.5.0-beta.1`) is a beta; anything else is stable. This is decided by the version alone, whichever way the release is started.

What differs for a beta, handled by the workflow:

- Files are named `SonoraApp-beta-win-Setup.exe`, `SonoraApp-<version>-beta-full.nupkg`, and the updater reads `releases.beta.json` (stable keeps `releases.win.json`).
- The GitHub release is a **pre-release**, so "latest release" and the stable channel never see it. Do not edit it into a normal release.
- Delta updates are built against the previous release of the same channel.
- The release notes of a stable release list everything since the previous *stable* tag, betas included; a beta lists what is new since the last tag.

Someone who goes from Beta back to Stable while running a beta is offered the latest stable release, even though its number is lower.

## How updates work

An installed Sonora asks GitHub for the latest release of its channel when it opens (at most once an hour, and it can be switched off in *Settings › Updates*) and has a button for a manual check. When there is a newer version it says so; installing is always the user's click. Velopack then downloads the package (a small delta when possible), Sonora closes, the files are replaced and the new version starts.

A copy that was not installed by the installer (a build from source, `dotnet run`) never updates itself and sends no request on opening: its settings page links to the releases page instead.

## Naming: why `SonoraApp`

The package id is `SonoraApp` and not `Sonora` on purpose. Velopack owns its install folder, `%LOCALAPPDATA%\SonoraApp`, and removes it on uninstall. Sonora's own data (settings, library cache, Spotify session) lives in `%LOCALAPPDATA%\Sonora`, which must not be touched by an update or an uninstall.

## Code signing

An unsigned installer works but Windows SmartScreen warns about an unknown publisher. Signing is optional and the workflow does it when it finds the right secrets (*Settings › Secrets and variables › Actions*):

| Option | Secrets |
|---|---|
| **Azure Trusted Signing** (called Artifact Signing in some places). A Microsoft service, around US$10 a month, with a one-off identity check of the publisher. | `AZURE_SIGNING_METADATA` (the contents of the `metadata.json` file with the endpoint, account and certificate profile names), `AZURE_TENANT_ID`, `AZURE_CLIENT_ID`, `AZURE_CLIENT_SECRET` (a service principal allowed to sign) |
| **Any other signing tool** (a certificate in a cloud HSM, `signtool` parameters…) | `VPK_SIGN_PARAMS`, passed to Velopack's `--signParams` |

If neither is set the release is built unsigned. Even a signed app can show a SmartScreen warning for a while: reputation builds with downloads (an EV certificate gets it at once, at a higher price).
[SignPath Foundation](https://signpath.org/) offers free signing to open source projects; it works by submitting the finished files to their service, which needs a different workflow from this one.

## Trying it without publishing

Build the packages locally to check that packing works (this does not install anything):

```powershell
dotnet tool install -g vpk --version 1.2.161
dotnet publish Sonora/Sonora.csproj -c Release -r win-x64 --self-contained false -p:Version=0.0.1 -o publish
vpk pack --packId SonoraApp --packTitle Sonora --packVersion 0.0.1 --packDir publish --mainExe Sonora.exe `
  --framework net10.0-x64-desktop,webview2 --runtime win-x64 --shortcuts StartMenuRoot
```

The first real release is also the first end-to-end test of the updater: tag `v1.0.0`, install it, then tag `v1.0.1` and check that the installed app offers the update.
