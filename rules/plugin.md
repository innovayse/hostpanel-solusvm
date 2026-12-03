# The plugin

> **Required:** every member documented, every block braced, every change tested.
> [documentation.md](documentation.md) · [code-style.md](code-style.md) · [testing.md](testing.md)

This repository holds one Hostpanel provisioning plugin for virtual servers on an operator's own SolusVM 2 panel,
published by Innovayse. The plugin contract is the `Hostpanel.Sdk` NuGet package, pinned to one released version in
`Directory.Packages.props`. Move the pin deliberately, with a `CHANGELOG.md` entry.

## Layout

```
src/Innovayse.Hostpanel.Plugins.SolusVm/
  plugin.json                  the manifest the host reads
  assets/icon.png              the vendor's square app icon, unaltered (the manifest names it); it ships in the package
  Domain/                      pure rules and value types: ids, names, status words, the service marker, user data, error classification, results
    Enums/                     the enums, with explicit values
    Exceptions/                the one exception for an answer that leaves the outcome unknown
  Application/                 the entry point (SolusProvisioningProvider) and the behaviour it orchestrates
    Interfaces/                ports: the calls the plugin makes to the panel (ISolusApi) and the marks (ISolusMarks)
  Infrastructure/              everything that touches the outside world
    Configuration/             the endpoint and token, paths, query names, operation labels, polling and read limits
    Dtos/                      the panel's JSON shapes (the Wire records), mapped to Domain types before they leave
    Storage/                   the marks of a server (suspended, reinstalling) in the host's plugin store
tests/Innovayse.Hostpanel.Plugins.SolusVm.Tests/   mirrors src/, plus Architecture/ and Support/
```

Dependencies point inward only: Infrastructure may use Application and Domain, Application may use Domain, Domain uses
nothing of ours. The entry point is the one Application class allowed to build the Infrastructure client, because the host
creates the plugin and the plugin has to compose itself. `Architecture/LayerDependencyTests` enforces this.

## The manifest (`plugin.json`)

- `id` is `solusvm`: lower case, digits and single hyphens, never changed after release.
- `author` is `Innovayse`. `type` is `Provisioning`. `capabilities` lists `virtualServer`, `virtualServerList`,
  `virtualServerLocations` and `virtualServerPowerOff`, the interfaces the provider implements; console, snapshots, backups and firewall are not
  (a regression test says so). `minHostVersion` is 0.12.0, the first host that knows the location catalogue contract.
- `entryPoint` is the full name of the provider class and must be updated if the class moves.
- `version` equals `<Version>` in the project file and the release tag, without the `v`.

## What a plugin may and may not do

- **Never carry the host's assemblies.** The SDK is referenced with `ExcludeAssets="runtime"`.
- **Reach the panel only through `IPanelTransport`.** The plugin never creates its own `HttpClient` and never turns off
  certificate validation; a panel with a certificate the host does not trust is unreachable, by design.
- **The token goes only to the saved panel, over HTTPS.** A record saved without SSL, or whose host is not a plain DNS
  name or IP address, gets no endpoint. A redirect, and an answer that finally came from another address, are thrown.
  `links.next` of a listing is never followed; only its presence is read, and the plugin asks for the next page number.
- **A transport fault is wrapped, never passed on.** Every unknown outcome is a `SolusApiException` with a kind, without
  an inner exception, and Application catches that type only.
- **A refusal is decided from the HTTP status and from whether the body is a JSON object**, never from its text, which
  is not even read. Only 401, 403, 404 and 422 are outcomes; everything else is thrown so the host retries.
- **Never log or report the token or a root password.** Records that hold one are `SecretMember` records.
- **Every operation is idempotent**, as the SDK contract states. A create is keyed on the host name and the
  `hostpanel-service-<id>` marker the create writes into the description in the same request.
- **A reinstall is never sent twice.** The reinstalling mark is set before it and cleared only after the password reset
  that follows it.
- **No external product names other than the vendor's, no internal system names and no real server data** in code,
  comments, fixtures or documentation.

## Package contents and brand assets

The package holds exactly the plugin assembly, `plugin.json`, `CHANGELOG.md`, `assets/icon.png` and the `screenshots/*.webp`
images (rendered from `design/*.svg`). CI and `release.yml` count the staged files and fail on any other. The logo is the
vendor's own, unaltered; `BrandAssetsTests` pins it (see the README, Brand assets).

## Signing and release

An uploaded package carries a detached Ed25519 signature, `plugin.sig`, at its root, made by the release workflow in the
protected `release` environment. The private key never enters this repository.

1. Bump `<Version>` in the project file, `version` in `plugin.json`, and add a `CHANGELOG.md` section headed `## [X.Y.Z]`
   with at least 10 characters of notes.
2. Merge to `main`; `ci.yml` must be green.
3. Push the tag `vX.Y.Z`. `release.yml` verifies the versions, builds and tests, then stops at the `release` environment,
   signs the package and uploads it to the plugin marketplace.
