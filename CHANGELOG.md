# Changelog

All notable changes to this plugin are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the plugin follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - Unreleased

### Added

- First release: the SolusVM 2 virtual server plugin for Hostpanel, built on `Hostpanel.Sdk` 3.19.0. It creates, starts,
  stops, restarts, suspends, unsuspends and deletes servers, rebuilds them from an OS image version and answers the new
  root password, resets the root password, moves a server to another plan, reads usage, lists plans, OS image versions,
  locations and servers, and tests the connection.
- A hard power off (`IVirtualServerPowerOffPlugin`, capability `virtualServerPowerOff`): `POST /servers/{id}/stop` with
  `force: true`, idempotent like stop, which stays the clean shutdown (`force: false`). Plans keep their id as `Name` and
  carry the panel's plan name as `DisplayName`. Both need the next `Hostpanel.Sdk` release (the `Unreleased` section of
  the SDK); the package reference is not changed yet.
- A create is keyed on the host name and a service marker written into the description in the same request, so a retry
  after a lost answer never creates a second server.
- The console is not offered: the panel's `vnc_up` call answers a proxy host and port, not an address a client could
  open safely.
