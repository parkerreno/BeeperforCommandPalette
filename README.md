# Beeper for Command Palette

A [Windows PowerToys Command Palette](https://learn.microsoft.com/windows/powertoys/command-palette/overview)
extension that brings [Beeper Desktop](https://www.beeper.com) into Command Palette —
browse chats, read and search messages, manage contacts, and send/reply/edit messages
without leaving your keyboard.

It is a C# port of the official
[Raycast Beeper extension](https://github.com/raycast/extensions/tree/main/extensions/beeper),
built on the local [Beeper Desktop API](https://developers.beeper.com/desktop-api/).

## Features

| Command | Description |
|---------|-------------|
| **Recent Chats** | Browse recent chats; open in Beeper, view messages, reply, set reminders, archive, mark read/unread. |
| **Unread Chats** | Focus on chats with unread messages. |
| **Contacts** | Search contacts across connected accounts and start a chat. |
| **Search Recent Messages** | Search messages across chats, filtered by sender (all / me / others). |
| **Connected Accounts** | View every connected messaging service. |
| **Open Beeper** | Bring Beeper Desktop to the foreground. |

Per-item actions include: open in Beeper, view a chat's messages, send / reply / edit
(via Adaptive Card forms), react (👍 ❤️ 😂), set / remove reminders, archive / unarchive,
mark read / unread, download attachments, and delete your own messages.

## Setup

### 1. Enable the Beeper Desktop API

1. Open **Beeper Desktop**.
2. Go to **Settings → Developers**.
3. Enable the **Beeper Desktop API** ("Start on launch"). It runs on `http://localhost:23373`.

### 2. Deploy the extension

Use **any one** of these:

**A. Visual Studio (recommended for ongoing development)**
1. Open the solution, select **Debug** / **x64** (or **ARM64**).
2. **Build → Deploy** (registers the MSIX — a plain Build is not enough).

**B. Command line, developer mode (fastest; no admin)**
With Windows **Developer Mode** on, register the loose build output directly:
```powershell
dotnet build .\src\BeeperForCommandPalette.csproj -c Debug -p:Platform=x64
Add-AppxPackage -Register ".\src\bin\x64\Debug\net10.0-windows10.0.26100.0\win-x64\AppxManifest.xml"
```

**C. Signed MSIX package (sideload)**
The project signs with a local self-signed test certificate
(`BeeperForCommandPalette_TemporaryKey.pfx`, git-ignored) **when that file is present**.
On a fresh clone or CI runner without it, the package simply builds unsigned (CI is
expected to sign separately, e.g. with Azure Code Signing).
Build the package and run its installer (elevates to trust the certificate):
```powershell
dotnet build .\src\BeeperForCommandPalette.csproj -c Debug -p:Platform=x64 `
  -p:GenerateAppxPackageOnBuild=true -p:UapAppxPackageBuildMode=SideloadOnly -p:AppxBundle=Never
.\src\AppPackages\BeeperForCommandPalette_0.0.1.0_x64_Debug_Test\Install.ps1
```

Then, in Command Palette, run **Reload** → "Reload Command Palette extensions".

> To enable local signing on a new machine, regenerate the certificate:
> ```powershell
> $subject = "CN=ParkerReno.net, O=ParkerReno.net, L=Woodinville, S=Washington, C=US, PostalCode=98077"
> $c = New-SelfSignedCertificate -Type CodeSigningCert -Subject $subject -CertStoreLocation Cert:\CurrentUser\My
> [IO.File]::WriteAllBytes("src\BeeperForCommandPalette_TemporaryKey.pfx", $c.Export("Pfx",""))
> ```
> and update `<PackageCertificateThumbprint>` in the `.csproj` to `$c.Thumbprint`.

### 3. Sign in

Run any **Beeper:** command and choose **Sign In** (or use the top-level *Beeper: Sign In*).
Your browser opens the Beeper Desktop authorization page; approve it and return to
Command Palette. Authentication uses OAuth 2.0 with PKCE; tokens are encrypted at rest
with DPAPI and refreshed automatically.

## Settings

Open the extension's settings (gear icon, or the in-app settings page) to change the
**Beeper Desktop API base URL** (default `http://localhost:23373`).

## Architecture

```
src/
├─ Api/        REST client (BeeperClient), DTOs, source-generated JSON context
├─ Auth/       OAuth 2.0 PKCE flow, loopback redirect capture, encrypted token store
├─ Pages/      List pages (recent/unread chats, contacts, search, accounts, chat view)
├─ Commands/   Invokable commands and Adaptive Card forms (compose, reminder)
└─ Settings/   Persisted settings (base URL)
```

Notes for contributors:

- The project is **AOT-compatible and trimmed in Release**, so all JSON
  (de)serialization goes through the `System.Text.Json` source generators
  (`BeeperJsonContext`, `AuthJsonContext`) — never reflection-based serialization.
- Adaptive Card JSON is built from escaped string templates (no `JsonNode`) to stay
  trim/AOT-safe.
- OAuth uses PKCE with Dynamic Client Registration (RFC 7591), falling back to a fixed
  public client id, and an ephemeral loopback `TcpListener` redirect (no URL-ACL
  reservation required).

## Building from the command line

```powershell
# Restore + build (Debug, x64)
dotnet build .\src\BeeperForCommandPalette.csproj -c Debug -p:Platform=x64

# Generate an MSIX package
dotnet build .\src\BeeperForCommandPalette.csproj -c Debug -p:Platform=x64 `
  -p:GenerateAppxPackageOnBuild=true -p:UapAppxPackageBuildMode=SideloadOnly -p:AppxBundle=Never
```

Building requires the Windows SDK (10.0.26100) and the .NET 10 SDK.

## Continuous delivery

`.github/workflows/ci.yml` runs on GitHub Actions (`windows-latest`, which ships the
.NET 10 SDK and Windows SDK 10.0.26100):

- **On every push or PR to `main`** — builds and packages the extension as an MSIX for
  both **x64** and **ARM64** (Release, trimmed). This is the CI gate.
- **On every push to `main`** — publishes an automatic GitHub **pre-release** tagged
  `v0.0.1-pre.<run-number>`, attaching both MSIX packages. The package version is stamped
  to `0.0.1.<run-number>` at build time (the committed manifest stays `0.0.1.0`).

### Code signing in CI

CI builds are **unsigned** by default (the local `.pfx` is never committed). The workflow
includes a ready-to-enable [Azure Trusted Signing](https://learn.microsoft.com/azure/trusted-signing/)
step that activates automatically once these repository **secrets** and **variables** are set:

| Kind | Name | Description |
|------|------|-------------|
| Secret | `AZURE_TENANT_ID` | Entra tenant ID |
| Secret | `AZURE_CLIENT_ID` | App registration client ID (presence of this enables signing) |
| Secret | `AZURE_CLIENT_SECRET` | App registration client secret |
| Variable | `TRUSTED_SIGNING_ENDPOINT` | e.g. `https://eus.codesigning.azure.net/` |
| Variable | `TRUSTED_SIGNING_ACCOUNT` | Trusted Signing account name |
| Variable | `TRUSTED_SIGNING_PROFILE` | Certificate profile name |

Until then, prereleases are unsigned dev artifacts — install via the developer-mode
register flow above, or sign locally with the test certificate.
