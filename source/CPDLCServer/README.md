# CPDLC Server

![Server Diagram](docs/diagram.png)

The server connects to one or more upstream ACARS networks (for example, [Hoppie's](https://www.hoppie.nl/acars/)).
Each connection simulates a single air traffic service unit (ATSU), such as Brisbane (YBBB) or Melbourne (YMMM).
Pilots connect to a single ATSU, and can then communicate with all the enroute controllers in that ATSU.

## Prerequisites

- A Hoppie's ACARS logon code from [hoppie.nl](https://www.hoppie.nl/acars/system/register.html).
- A master key. Make a key with `openssl rand -base64 32`, and keep a copy in a safe place.
- With `AuthType=VATSIM`, a VATSIM Connect client (see [Authentication](#authentication)).

## Deployment

### DigitalOcean

Deploy your own CPDLC Server to DigitalOcean App Platform:

[![Deploy to DigitalOcean](https://www.deploytodo.com/do-btn-blue.svg)](https://cloud.digitalocean.com/apps/new?repo=https://github.com/YuKitsune/CPDLCPlugin/tree/main)

The template makes a PostgreSQL database for the server data, because App Platform does not have persistent disks.

> [!WARNING]
> You must set the `MasterKey` and `AuthType` environment variables before you deploy. With `AuthType=VATSIM`, you must also set `VatsimConnect__ClientId` and `VatsimConnect__ClientSecret`. If a required variable is not set, the server does not start.

### Docker

Copy `example.env` to `.env`, and set the [environment variables](#configuration). Then start the server:

```bash
docker compose up
```

The server is available at `http://localhost:8080`. The SQLite database is in the `/data` volume.

## Setup

When the server starts for the first time, it is not set up, and an administrator user needs to be configured.

A link to the setup page will be written to the server log. This link can only be used once.

On the setup page, enter:

- The VATSIM CID of the first administrator. With `AuthType=BuiltIn`, also enter the password of the administrator.
- The operator name: the person or organisation that operates the server, for example a VATSIM division or FIR.
- The privacy contact: an email address or a URL. This will be added to the privacy policy.

The administrator user should now be able to log in. Additional administrators can be added in Configuration → Administrators.

Then add your ACARS connection in Configuration → ACARS connections.

## Configuration

Configure the server with these environment variables:

| Variable | Required | Description |
|---|---|---|
| `MasterKey` | Yes | Encrypts the secrets in the database, for example the logon codes of the ACARS connections. If the key changes or is lost, you must enter the secrets again. |
| `AuthType` | Yes | `BuiltIn` or `VATSIM`. See [Authentication](#authentication). |
| `VatsimConnect__ClientId` | With `VATSIM` | The ID of the VATSIM Connect client. |
| `VatsimConnect__ClientSecret` | With `VATSIM` | The secret of the VATSIM Connect client. |
| `VatsimConnect__Authority` | No | The VATSIM Connect server. Default: `https://auth.vatsim.net`. |
| `ServerUrl` | No | The address that users open, for example `https://cpdlc.example.com`. The server uses it for the setup link in the log. Default: the address that the server listens on. |
| `ClientIpHeader` | No | Behind a proxy, the header that contains the IP address of the client. See [Proxies](#proxies). |
| `DatabaseProvider` | No | `Sqlite` or `PostgreSql`. Default: `Sqlite`. |
| `DatabaseConnectionString` | With `PostgreSql` | The PostgreSQL connection string. A URL (`postgresql://user:password@host:port/database`) is also accepted. |
| `DataPath` | No | The directory of the SQLite database. Default: `/data`. |
| `Logging__Level` | No | The minimum level of the log entries. Default: `Information`. |

### Authentication

Only administrators can open the dashboard.

| | `BuiltIn` | `VATSIM` |
|---|---|---|
| Dashboard | Administrators log in with their CID and a password. | Administrators log in with VATSIM. |
| Plugin | The plugin sends the CID from vatSys. The server does not check it. | The controller logs in with VATSIM. Any VATSIM user can connect the plugin. |

> [!WARNING]
> With `BuiltIn`, the server does not check the CID of the plugin. A controller can use any CID. Use `BuiltIn` only for private servers and for development.

To use `VATSIM`, make an OAuth client at [auth.vatsim.net](https://auth.vatsim.net) (or [auth-dev.vatsim.net](https://auth-dev.vatsim.net) for development), with the redirect URL `https://<server>/signin-vatsim`. Then set `VatsimConnect__ClientId` and `VatsimConnect__ClientSecret`.

### Proxies

Behind a proxy, all requests come from the address of the proxy. The login lockout and the rate limit then apply to all users together. Set `ClientIpHeader` to the header that contains the address of the client:

- DigitalOcean App Platform: `do-connecting-ip` (the template sets it)
- Cloudflare: `cf-connecting-ip`
- Other proxies: usually `x-forwarded-for`

A client can send this header too, so set `ClientIpHeader` only when all requests come through the proxy.

### Database

The server uses SQLite by default. The database is the file `cpdlc.db` in `DataPath`. Use PostgreSQL when the platform has no persistent disk.

The server applies the database migrations when it starts.

### Settings

Administrators change the other settings on the dashboard, in the Configuration area:

- **Settings**: the branding, the operator details, the connection, dialogue, ADS-C and handoff settings, the ADS-C from VATSIM status data, and the plugin downloads.
- **vatSys plugin**: the plugin versions that controllers can download. See [Plugin downloads](#plugin-downloads).
- **ACARS connections**: the connections to the ACARS networks, the default ADS-C reporting interval, and the message of the day for the aircraft. `Hoppie` is currently the only supported network type.
- **Administrators**: the administrators of the server.
- **Plugin tokens**: the plugin tokens of each CID. Delete a token to disconnect the plugin that uses it.
- **Logs**: the live log of the server.

> [!WARNING]
> The privacy policy (`/privacy`) describes the software. The operator is responsible for the data on their server. Read the policy, and make sure that it agrees with the laws that apply to you and with the VATSIM policies, before you open the server to users.

## Plugin downloads

Controllers can download the vatSys plugin from the home page of the server (`/`). The home page also shows the release notes of the plugin version.

The server reads the list of releases from [GitHub](https://github.com/YuKitsune/CPDLCPlugin/releases) and keeps it in the database. It downloads a plugin zip from GitHub only when:

- No plugin version is active. The server then downloads the newest stable release in the version range.
- An administrator selects a version in Configuration → vatSys plugin.

The server keeps the active plugin version in the database, and sends it to the controllers. It counts the downloads of each version.

Set these values in Configuration → Settings:

| Setting | Description |
|---|---|
| Plugin downloads | Turns the plugin downloads on or off. When they are off, the server does not read the releases from GitHub, and the home page does not show a download. |
| Release check interval | The time between two reads of the release list. Default: 6 hours. |
| Version range | The plugin versions that administrators can select, as a [NuGet version range](https://learn.microsoft.com/en-us/nuget/concepts/package-versioning#version-ranges), for example `[1.2.0, 2.0.0)`. Default: the versions with the same major version as the server. For a 0.x server, the minor version must also be the same. |
