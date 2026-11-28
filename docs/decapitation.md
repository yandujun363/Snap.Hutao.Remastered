# Decapitated fork: what changed and how to configure it

This branch (`refactor/pure-launcher`) turns the remastered Snap Hutao build into a local launcher:
it keeps the miHoYo/HoYoLAB API features that launch the game, sign in, read the daily note and show
in-game announcements, and removes every project-operated service, the game-process injection
channels, telemetry and registry writes.

Nothing here was built or smoke-tested in the environment that produced the branch: the checkout runs
on Linux/WSL without the .NET 11 Windows workload or a Windows desktop. The verification that was
possible is listed at the end.

## 1. Features removed

| Area | Removed |
|---|---|
| Telemetry | `Sentry.Extensions.Logging`, the hard-coded DSN, `SentrySdk` call sites, breadcrumb factories, HTTP tracing handler, EF command interceptor, exception processor, IP enricher, exception attachments, the device fingerprint (`MD5(username + MachineGuid)`) and the exception-window feedback form |
| Injection | Island (`GameIslandInterop`, `DllInjectionUtilities`, environment/state), Yae (`YaeService`, protobuf store/avatar models, named-pipe server), `LaunchExecutionYaeNamedPipeHandler`, `YaeLaunchExecutionInvoker`, the FullTrust elevated helper and its pipe protocol, plugin `inject/` payloads, and the "launch with Yae/Island" commands and launch-page/overlay UI |
| Project server | `Web/Hutao/`, `Web/Endpoint/Hutao/`, `Service/Hutao/`, `HutaoInfrastructureClient`, `IServerDomainService`/`ServerDomainService`, `ServerDomainRedirectHandler`, `HutaoEndpointsFactory`, the project static-resource host and icon URLs, `Snap.ContentDelivery` |
| Project features | Hutao Passport (account, login/register/redeem dialogs and page), Hutao statistics for Spiral Abyss and Role Combat, wiki/strategy pages, global gacha statistics and prediction, Homa gacha cloud sync, server-pushed Hutao announcements, feedback page, plugin system and plugin SDK, in-app scripting window, update service, update-log window, download-source dialog, guide image-resource download steps |
| Registry writes | Game SDK credential import/switch (`RegistryInterop`, `GameInRegistryAccountService`), Windows HDR option, unpackaged `hutao://` protocol registration, MSIX notify-icon rewriting, and the Inno Setup `TrustedPeople` certificate install, HKLM trust marker and `[Registry]` protocol/AUMID entries |

The plugin SDK project, the plugin API contract, the scripting engine and several tests tied to the
removed code were deleted with their build references.

## 2. Remaining features

- Launch the game through `ShellExecute` with `login_auth_ticket` obtained from the stored HoYoLAB
  token (`HoyoPlayPassportClient.CreateAuthTicketAsync`). No injection and no registry write.
- User management (miHoYo account, SToken/cookie refresh), daily note, in-game announcements and
  events, sign-in, gacha log import/refresh/export, avatar/spiral-abyss/role-combat/hard-challenge
  records from the official game-record API, cultivation calculation, local backpack score configs.
- Local AI assistant settings/services (the user supplies the endpoint and key).
- Metadata from a git repository, game installation detection, package conversion and deployment.

Functional losses that follow from the removals: Hutao account login, project statistics, wiki
pages, plugin marketplace, in-app scripts, remote update checks, achievement import "from game"
(the UIAF file/clipboard import remains), the Backpack page (its only item source was Yae; the
backpack score-config service remains for AvatarProperty/Cultivation), game-account detection from
the registry (HoYoLAB account selection remains), and `hutao://` deep links from external apps.
Local toast notifications still work.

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

- `git grep` for every removed namespace, type and URL: no remaining reference to `Web.Hutao`,
  `Service.Hutao`, `Service.Plugin`, `API/`, `Service.Yae`, `Service.Game.Island`, `Service.Update`,
  `Service.StaticResource`, `Service.FileUnlocker`, `ViewModel.Complex`, `Core.Scripting`,
  `Sentry`, `IServerDomainService`, `HutaoInfrastructureClient` or project domains.
- Every `using Snap.Hutao.Remastered.*` namespace resolves to a namespace declared in the tree; every
  XAML `xmlns:…="using:Snap.Hutao.Remastered.…"` does too.
- All 128 XAML files parse as well-formed XML; every changed C# file passed a brace/paren balance
  check; removed test source links were pruned and `Snap.Hutao.Remastered.Test.csproj` has no
  dangling `<Compile Include>`.
- **Not verified:** `dotnet build`, `dotnet test`, startup and any interactive flow. This
  environment has no .NET 11 SDK/Windows desktop, so a compile pass on Windows is the required next
  step; treat that as the acceptance gate for this branch.
