# Hostpanel SolusVM 2 plugin

[Hostpanel](https://github.com/innovayse/hostpanel) |
[Documentation](https://hostpanel.innovayse.com/docs/)

A virtual server plugin for [Hostpanel](https://github.com/innovayse/hostpanel) that runs servers on an operator's own
SolusVM 2 panel. It is owned and published by Innovayse. It is an external plugin: a separate .NET class library that
references only the published `Hostpanel.Sdk` package and implements `IVirtualServerPlugin`, `IVirtualServerListPlugin`,
`IVirtualServerLocationPlugin` and `IVirtualServerPowerOffPlugin`. It is not added to the host.

- Plugin id: `solusvm`, type `Provisioning`, capabilities `virtualServer`, `virtualServerList`,
  `virtualServerLocations` and `virtualServerPowerOff`, server module `solusvm`, minimum host version 0.12.0, manifest version 2.
- SDK: `Hostpanel.Sdk` **3.19.0** from nuget.org, pinned in `Directory.Packages.props`.
- Target: `net8.0`.
- Vendor API: SolusVM 2 REST API `/api/v1/`, as published in the official OpenAPI document
  (https://installer.dev.solusvm.com/admin-docs.json, linked from https://docs.solusvm.com/). SolusVM 1 is not supported:
  it has a different, unrelated API.
- **Tested against a real panel: no.** The tests run against a fake written from the vendor's OpenAPI document. See
  "Assumptions to verify against a real panel".
- License: proprietary, all rights reserved by Innovayse (see `LICENSE`).

## What it does

One plugin instance serves every panel. The host sends the server record with each call and the plugin keeps no state
except the marks below. The provisioning reference of a virtual server is its SolusVM server id. A plan is a SolusVM plan
id as text, an image is a SolusVM **OS image version** id as text, a location is a SolusVM location id as text.

| Host operation | SolusVM 2 call | Notes |
|---|---|---|
| Create | `GET /servers?filter[search]=`, `GET /plans`, `GET /os_images`, `POST /servers` | Keyed on the host name and the description `hostpanel-service-<service id>`, written in the create itself. A server with the exact name and that marker is the earlier attempt (`AlreadyApplied`); one with the name and no marker makes the name `NameInvalid`. The plan and image are checked against the catalogue first (`PackageUnknown`, `ImageUnknown`). The body is `name`, `description`, `password`, `plan`, `location`, `os` and, with an SSH key, cloud-init `user_data`. The panel sets the requested password, so none is generated. The answer is not waited for: the reference and any address already assigned are answered at once. |
| Start | `POST /servers/{id}/start` | Read first; a started server is `AlreadyApplied`. Waits up to 90 s for `started`; otherwise `Pending`. |
| Stop | `POST /servers/{id}/stop` with `force: false` | Clean shutdown. Waits up to 90 s for `stopped`; otherwise `Pending`. |
| Restart | `POST /servers/{id}/restart` with `force: false` | Not waited for. A stopped server is refused (`Other`). |
| Power off | `POST /servers/{id}/stop` with `force: true` | Hard power off (`IVirtualServerPowerOffPlugin`), also used by suspend. Same read first, wait and idempotence as stop: a stopped server is `AlreadyApplied`. The `force` member is documented in the OpenAPI `ComputeResourceVmActionRequest` ("The 'true' value triggers the force action."). Needs an SDK release that has `IVirtualServerPowerOffPlugin`. |
| Suspend, unsuspend | plugin store, forced stop | The panel's own `suspend` call saves the memory state of a running server (a pause), which is not an administrative lock, so it is not used. Suspend sets the mark, then powers off. Start, restart, rebuild, plan change and password reset are refused with `AccessDenied` while the mark is set. Unsuspend clears the mark and does not start the server. |
| Terminate | `GET /servers/{id}`, `DELETE /servers/{id}` | Really deletes and waits up to 90 s until the panel answers 404. Only a 404 whose body is a JSON object counts as gone (`AlreadyApplied`); a proxy's 404 page is thrown. A server still processing a task is `Pending` and no second delete is sent. |
| Rebuild | `POST /servers/{id}/reinstall` with `os` (and `user_data`), then `POST /servers/{id}/reset_password` | The reinstall takes no password, so the plugin resets the password after it and answers the generated one. A reinstalling mark keeps a retry from erasing the disk twice: the retry only waits for the server to settle and resets the password. A reinstall that has not ended after 180 s is thrown. |
| Reset root password | `POST /servers/{id}/reset_password` with `send_password_to_current_user: false` | The panel generates the password and answers it (`data.password`); the password the host asked for cannot be set through the API. |
| Change plan | `POST /servers/{id}/resize` with `plan_id` and `preserve_disk: true` | Waits up to 90 s for the panel to show the plan; otherwise `Pending`. |
| Console | none | `NotSupported`; the capability is not declared. `POST /servers/{id}/vnc_up` answers a proxy `host` and `port`, not an address with its own time limited credential that a client could open. |
| Usage | `GET /servers/{id}` | Power state, `usage.cpu` (when 0 to 100), memory and disk of the server, `usage.disk.actual_size`, and `usage.network.incoming + outgoing` as traffic. No memory in use and no traffic quota. |
| Plans, images, locations | `GET /plans`, `GET /os_images`, `GET /locations` | Every page is read (`page`, until `links.next` is empty). Hidden (`is_visible: false`) entries are left out. A plan is named by its id (`Name`; the panel does not keep plan names unique) and shown by the panel's plan name (`DisplayName`), an image is one entry per OS image version named "image version", a location carries its `available_plans`. |
| List servers | `GET /servers?page=` | The cursor is the page number. |
| Test connection | `GET /servers?page=1` | Never throws. No version and no count are answered: the API has no version call and documents `meta.total` as a number of pages. |

All calls go through the host's `IPanelTransport`; the plugin never creates its own `HttpClient`.

### Fail closed

A refusal is decided from the HTTP status and from whether the body is a JSON object, never from the text, which is not
read. Only 401 and 403 (`AccessDenied`), 404 (`NotFound` or, for a terminate, already gone) and 422 (`Other`) with a JSON
object body are outcomes. Everything else (429, 5xx, 400, any other status, a redirect, a body that is not a JSON object,
an answer larger than 8 MiB or slower than 30 seconds, a panel that cannot be reached) is thrown as a `SolusApiException`
with a kind, so the host retries and a service whose create never reached the panel stays pending.

## Credentials

The host server record supplies the **host name** of the operator's SolusVM 2 panel, the **port** (empty for 443), SSL
**on** (a record without SSL is never called) and the **API token**, created in the panel under Settings, API Tokens,
for an administrator. The token is a Secret field of the server record, stored encrypted by the host, sent only as
`Authorization: Bearer`, never logged and never put in an address or an error. The panel's TLS certificate must be one
the host trusts; the plugin never disables certificate validation (the vendor's own curl examples use `-k`; do not copy
that into production).

## Settings

| Key | Meaning |
|---|---|
| `location` | The id of the SolusVM location new servers are created in when the product chooses none. A positive number. Required. A location the host chose replaces it for that create. |

## Behaviour to know

- **Quota and capacity.** The API documents `422 Validation error` for a create and no error body, so a limit, a full
  compute resource and any other invalid request cannot be told apart without reading the message, which the plugin
  never does. A 422 is answered `Refused` with `Other`, never `LimitReached`; nothing is created. A 400 is thrown.
- **Two first creates at the same moment** can both find no server and create two, because the panel does not refuse a
  repeated name. Later retries find the server that carries the marker of the service.
- **Root password on rebuild.** The reinstall call has no password member. The plugin resets the password after the
  reinstall and answers the generated one; the password the host asked for is not applied.
- **Password mail.** The reset sends `send_password_to_current_user: false`. Whether the panel still mails the new
  password to the server owner is panel behaviour the plugin cannot change.
- **SSH keys** go in as cloud-init user data for root, because `ssh_keys` takes ids of keys stored in the panel.
- **Marks live in the plugin store**: `server:<id>:suspended` and `server:<id>:reinstalling`. A terminate clears them.

## Not implemented

- Console: see the table.
- Snapshots, backups and firewall: the API has calls for snapshots and backups, but they are not in the scope of the
  issue and are not declared.

## Assumptions to verify against a real panel

- `POST /servers` with `plan`, `location`, `os` creates a server under the token's user and answers 201 with the server
  in `data`; `os` is an **OS image version** id. The OpenAPI text calls it "the ID of an OS image", but a plan lists
  `available_os_image_versions` and an image lists its `versions`, so the version id is assumed. Check it first.
- The `description` member is stored and returned unchanged, and `filter[search]` finds a server by its name.
- `status` moves through `processing` to `started` or `stopped`, and `is_processing` is true while a task runs.
- `DELETE /servers/{id}` removes the server so that `GET /servers/{id}` answers 404 with a JSON body.
- Error answers (401, 403, 404, 422) carry a JSON object body. The OpenAPI document shows no error body.
- `usage.cpu` is a percentage, and `usage.network` counts the current traffic period.
- `reset_password` sets the new password at once and answers it in `data.password`.
- `resize` with `preserve_disk: true` keeps the disk and the panel shows the new `plan.id` when done.

## Development

```bash
dotnet build -p:NuGetAudit=false
dotnet test --no-build
```

Read `rules/` before changing anything. Releases are described in `rules/plugin.md`.

## Marketplace listing

The cover and three screenshots are in `screenshots/` (1600 by 1000, WebP) and ship in the package; their editable SVG
sources are in `design/`. They are mockups of this plugin's own Hostpanel screens: the settings, the plugin's features
and the server list. Only generic example data is shown.

## Brand assets

The SolusVM name and logo belong to their owner and are used here only to identify the service this plugin connects to;
they are not licensed under this repository's license. The logo and the square app icon are the files the vendor serves
from its own website https://www.solus.io/ (https://solusvm.com/ redirects there), taken unaltered:

- https://www.solus.io/wp-content/uploads/2026/11/Solus.svg (the site header logo, shown unaltered in the pictures)
- https://www.solus.io/wp-content/uploads/2026/11/android-chrome-512x512-1-300x300.png (the site's square app icon, kept
  unaltered as `src/Innovayse.Hostpanel.Plugins.SolusVm/assets/icon.png`)

The design sources in `design/` use the logo's path data and colors character for character inside a nested `<svg>` that
only sets position and size, and the cover and the screenshots are rendered from them at 1600 by 1000. `BrandAssetsTests`
pins the path data, the colors and the icon bytes.
