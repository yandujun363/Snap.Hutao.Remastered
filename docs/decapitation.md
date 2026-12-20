# Decapitated fork: what changed and how to configure it

This branch (`refactor/pure-launcher`) turns the remastered Snap Hutao build into a local launcher:
it keeps the miHoYo/HoYoLAB API features that launch the game, sign in, read the daily note and show
in-game announcements, and removes every project-operated service, the game-process injection
channels, telemetry and registry writes.

**This is a personal, AI-generated modification and it is not supported in any way.** Every change on
this branch was produced by an AI coding agent (DeepSeek Harness / `deepseek-flash`); it was statically
checked, and after the fact built and smoke tested by hand on Windows, but it has **not** been reviewed
end to end by a human. There is **no warranty of usability, correctness, safety or data integrity**.
Do not use it as a release build and do not redistribute its binaries as an official artifact. The
upstream MIT license and the DGP Studio headers on every file are kept unchanged.

The branch was developed on Linux/WSL, which has no .NET 11 Windows workload, so the first real compile
happened on Windows afterwards; the verification that was and was not performed is listed at the end.

## 0. Second trimming pass (2026-12-20)

After merging upstream `main` into `refactor/pure-launcher`, every feature that is not a miHoYo/HoYoLAB
API interaction or gacha analysis was removed again:

| Area | Removed in this pass |
|---|---|
| Feature pages | Achievement, AvatarProperty (character panel), Cultivation, Backpack, Wiki, Feedback, Hutao Passport, Plugin host, Test page |
| Services/UI | AI assistant (`Service/AI`, `ViewModel/AI`, agent chat controls, account insights window/AI charts), cultivation/backpack/inventory/achievement services, plugin runtime, update service and update windows/dialogs, travelers diary and material calendar cards, BetterGenshinImpact / Starward integration, icon prefetch service and its guide/settings steps, static-resource download UI |
| Build/projects | Plugin SDK, `Snap.Hutao.Database.Model` and `Snap.Hutao.Database.Schema` build projects, plugin XAML metadata provider, plugin/update/Sentry/Yae/FileUnlocker package references |
| Restored upstream leftovers | metadata proto bundle provider (it required the removed project endpoint; only the launcher-configured git metadata source remains), AccountInsights agent JSON contexts, registration of removed DI services |

The guide is reduced to language → document → environment → data folder → common settings → control
material → completed. Database entities and migrations are kept unchanged so existing `Userdata.db`
files keep opening; only the UI/services that managed them were removed.

## 1. Features removed

| Area | Removed |
|---|---|
| Telemetry | `Sentry.Extensions.Logging`, the hard-coded DSN, `SentrySdk` call sites, breadcrumb factories, HTTP tracing handler, EF command interceptor, exception processor, IP enricher, exception attachments, the device fingerprint (`MD5(username + MachineGuid)`) and the exception-window feedback form |
| Injection | Island (`GameIslandInterop`, `DllInjectionUtilities`, environment/state), Yae (`YaeService`, protobuf store/avatar models, named-pipe server), `LaunchExecutionYaeNamedPipeHandler`, `YaeLaunchExecutionInvoker`, the FullTrust elevated helper and its pipe protocol, plugin `inject/` payloads, and the "launch with Yae/Island" commands and launch-page/overlay UI |
| Project server | `Web/Hutao/`, `Web/Endpoint/Hutao/`, `Service/Hutao/`, `HutaoInfrastructureClient`, `IServerDomainService`/`ServerDomainService`, `ServerDomainRedirectHandler`, `HutaoEndpointsFactory`, the project static-resource host and icon URLs, `Snap.ContentDelivery` |
| Project features | Hutao Passport (account, login/register/redeem dialogs and page), Hutao statistics for Spiral Abyss and Role Combat, wiki/strategy pages, global gacha statistics and prediction, Homa gacha cloud sync, server-pushed Hutao announcements, feedback page, plugin system and plugin SDK, in-app scripting window, update service, update-log window, download-source dialog, the guide's project-CDN resource-archive download (replaced by a local icon prefetch, see §8) |
| Registry writes | Game SDK credential import/switch (`RegistryInterop`, `GameInRegistryAccountService`), Windows HDR option, unpackaged `hutao://` protocol registration, MSIX notify-icon rewriting, and the Inno Setup `TrustedPeople` certificate install, HKLM trust marker and `[Registry]` protocol/AUMID entries |

The plugin SDK project, the plugin API contract, the scripting engine and several tests tied to the
removed code were deleted with their build references.

## 2. Remaining features

- Launch the game through `ShellExecute` with `login_auth_ticket` obtained from the stored HoYoLAB
  token (`HoyoPlayPassportClient.CreateAuthTicketAsync`). No injection and no registry write.
- User management (miHoYo account, SToken/cookie refresh), daily note, in-game announcements and
  events, sign-in, gacha log import/refresh/export and gacha analysis (UIGF), spiral-abyss /
  role-combat / hard-challenge records from the official game-record API.
- Metadata from the launcher-configured git repository, local icon cache, game installation
  detection and launch configuration.
- Basic settings: appearance, Geetest verification, data folder/backup, hotkeys, WebView and game
  options; local file log under `{data}/logs`.

Functional losses that follow from the removals: Hutao account login, project statistics, wiki
pages, plugin marketplace, in-app scripts, remote update checks, AI/account insights, achievements,
character panel, cultivation calculation, backpack/inventory, travelers diary and material calendar,
BetterGI/Starward integration, game-account detection from the registry (HoYoLAB account selection
remains), and `hutao://` deep links from external apps. Local toast notifications still work.

## 3. Configuration: `launcher.json`

On first read the app creates `launcher.json` in the data directory (next to `Userdata.db`; for the
unpackaged build that is `%LOCALAPPDATA%\SnapHutaoRemastered`). An existing file is never
overwritten.

```json
{
  "metadataRepositoryUrl": "https://github.com/SnapHutaoRemasteringProject/Snap.Metadata.git",
  "metadataRepositoryBranch": "main",
  "staticResourceRoot": "https://enka.network",
  "staticResourceLayout": "Flat"
}
```

| Key | Meaning |
|---|---|
| `metadataRepositoryUrl` | Git URL cloned into `{data}/Repository/Snap.Metadata`. Any https/http/file URL works; `GitRepositoryService` still supports the local-path override setting and credentials from the git config. |
| `metadataRepositoryBranch` | Branch or tag reset to after fetch (default `main`). |
| `staticResourceRoot` | Root for game icons and placeholders. Empty disables remote images (bundled images or placeholders remain). |
| `staticResourceLayout` | `Flat` resolves `{root}/ui/{file}` (Enka mirror layout, default). `Category` keeps the historical `{root}/static/raw/{category}/{file}` layout for a self-hosted mirror. |

### Icons and placeholders

Item/avatar/weapon/relic icons are fetched from `staticResourceRoot` and cached by URL hash; the
optional `BundledImages` payload is still honored (flat URLs fall back to a unique file-name match
in the bundle). The XAML resource dictionary no longer points at the project CDN: the few hardcoded
placeholder/mark/emotion images now point at local `Resource/` assets, so the UI renders without any
project host. Icons not present in the configured mirror fall back to an empty image; bundle the
image snapshot or point `staticResourceRoot` at a mirror if that matters.

### Metadata fallback

`MetadataServiceContextExtension.GetAvatar/GetWeapon/GetMaterial/GetBeyondItem` no longer throw
`KeyNotFoundException` when the metadata set lags behind the game. A missing key returns a
placeholder: a copy of an existing entry with the requested id and `？？？` as the name (an
uninitialized object when the whole set is empty), `Material.Default`, or a synthetic `BeyondItem`.
The process no longer dies on a thin metadata file.

## 4. Remaining external endpoints

| Target | Purpose |
|---|---|
| `passport-api.mihoyo.com`, `sg-public-api.hoyoverse.com`, `api-takumi.*.mihoyo.com`… | Official login, game record, daily note, announcements, sign-in (the core of this fork) |
| `enka.network` | Avatar showcase data and the default static-icon mirror |
| User-configured URLs | AI endpoints, daily-note webhook, Geetest composite solver URL — all user supplied |

No `snaphutaorp.org` / `hutaorp.org` host remains in source. If you configure a mirror, it is your
choice.

## 5. Registry

There are no `Registry.SetValue`/`CreateSubKey` calls left in app code and the installer no longer
writes protocol/AUMID/trust entries. The only remaining registry interaction is read-only: the
native `HutaoNativeRegistryNotification` watches the Windows system-proxy key so a proxy change is
applied without a restart. Game installation detection reads the launcher configuration files, and
the MSIX manifest keeps its declared file associations (managed by Windows at install time).

## 6. Building and verifying on Windows

```powershell
dotnet restore src/Snap.Hutao.Remastered/Snap.Hutao.Remastered.slnx
dotnet build  src/Snap.Hutao.Remastered/Snap.Hutao.Remastered.slnx -c Debug
dotnet test   src/Snap.Hutao.Remastered/Snap.Hutao.Remastered.slnx
```

Then start the unpackaged exe from `bin/x64/Debug/net11.0-windows10.0.26100.0/win-x64/`, or run the
same binary next to `Resource/` and `Assets/` (the `CopyContentForUnpackaged` target does this).

Expected first-run checks:

1. `launcher.json` appears next to `Userdata.db`; the metadata repository is cloned to
   `{data}/Repository/Snap.Metadata`.
2. The launch page lists schemes from the game configuration file; picking a HoYoLAB user starts
   the game with `login_auth_ticket` (no registry value is written).
3. Announcements, daily note, sign-in and game-record pages load; the removed pages are absent from
   the navigation view.
4. Renaming the metadata repository directory and opening a page shows placeholders instead of
   terminating the process.

## 7. Verification performed for this branch

> All code on this branch is AI-generated and only partially verified; treat the list below as the
> boundary of what was actually checked, not as a quality claim.

- `git grep` for every removed namespace, type and URL: no remaining reference to `Web.Hutao`,
  `Service.Hutao`, `Service.Plugin`, `API/`, `Service.Yae`, `Service.Game.Island`, `Service.Update`,
  `Service.StaticResource`, `Service.FileUnlocker`, `ViewModel.Complex`, `Core.Scripting`,
  `Sentry`, `IServerDomainService`, `HutaoInfrastructureClient` or project domains.
- Every `using Snap.Hutao.Remastered.*` namespace resolves to a namespace declared in the tree; every
  XAML `xmlns:…="using:Snap.Hutao.Remastered.…"` does too. `Service.StaticResource` now hosts the
  local icon prefetch instead of the removed project-CDN archive downloader.
- All 128 XAML files parse as well-formed XML; every changed C# file passed a brace/paren balance
  check; removed test source links were pruned and `Snap.Hutao.Remastered.Test.csproj` has no
  dangling `<Compile Include>`.
- **Not verified:** `dotnet build`, `dotnet test`, startup and any interactive flow. This
  environment has no .NET 11 SDK/Windows desktop, so a compile pass on Windows is the required next
  step; treat that as the acceptance gate for this branch.

## 8. Local diagnostics and icon prefetch

Both features stay entirely on the machine; neither talks to a project service.

**Log files.** `FileLogSink` appends to `{data directory}/logs/SnapHutaoRemastered-yyyyMMdd-NNN.log`
(the data directory defaults to `%LOCALAPPDATA%\SnapHutaoRemastered`). One file is capped at 8 MB and
rotated to the next `NNN` index; files older than seven days are deleted on the next write. The
`Microsoft.Extensions.Logging` pipeline writes `Information` and above into the file, and
`TraceLogListener` forwards every legacy `Trace` call into the same file, so the diagnostics that used
to be reported to Sentry are still available locally. `Debug`/`Trace` level logger output stays on the
debugger only, and the file provider drops `Microsoft.EntityFrameworkCore.Database.Command` and
`System.Net.Http.HttpClient` below `Warning` — a single prefetch otherwise wrote 16k of 18.7k lines.

**Icon prefetch.** `StaticResourceDownloadService` collects every icon URI the metadata describes
(avatar and side icons, weapon and awakened icons, material icons, monster icons, reliquary set
icons, achievement icons) through the same converters the UI uses, so the download honours
`staticResourceRoot`/`staticResourceLayout` in `launcher.json`. Each file goes through `IImageCache`,
which prefers a bundled snapshot and only then downloads. Entry points: the guide's resource step
(download or skip) and the "游戏图标资源" card on the settings page (with progress and cancel). Nothing
is reported anywhere; a failed file is only logged locally.

Public mirrors are incomplete, and the prefetch treats that as normal: a 404/410 is counted as
"unavailable" (`InternalImageCacheException.IsResourceUnavailable`) rather than a failure, and a
category whose requests keep missing is abandoned after 25 consecutive misses. The prefetch also
initializes the metadata repository itself (the clone is a fire-and-forget background startup task, so
the first-run guide can ask for icons before it finished) and reports a dedicated "not ready" state
instead of letting `FromCacheOrFileAsync` throw. Measured against
enka.network: avatar 206/206 and weapon 498/498 present, reliquary 294/305, achievement 13/26, item
1694/2617, and **monster icons 0/390** — the host does not serve them at all, so monster icons stay
placeholders until a mirror that carries them is configured. A finished run logs one summary line
with the elapsed time and the three counts.
