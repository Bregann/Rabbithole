# Rabbithole

A self-hosted music player for the household. Everyone signs in with their own **Navidrome** account and plays their own
library and playlists, on the web at `rabbithole.bregan.me`, on Android, and in a desktop app.

The product plan is in [`docs/BRIEF.md`](docs/BRIEF.md); project structure and coding conventions are in [`CLAUDE.md`](CLAUDE.md).

## Running it

Rabbithole ships as **one Docker image** (API + web app) and needs a Postgres database. It's created and migrated on first start.

- **Unraid:** use `unraid/rabbithole.xml`.
- **Docker Compose:** see `docker-compose.example.yml`.

Only the bootstrap values are environment variables:

| Variable | What it's for |
|---|---|
| `RabbitholeConnString` | Postgres connection string |
| `JwtKey` | Random string, 32+ characters. Changing it signs everyone out |
| `JwtValidIssuer` | e.g. `https://rabbithole.bregan.me` |
| `JwtValidAudience` | e.g. `rabbithole` |

Everything else is a row in the `EnvironmentalSettings` table (`Key`, `Value`). Add these before the first start:

| Key | What it's for |
|---|---|
| `NavidromeUrl` | Navidrome server everyone signs in with and streams from |
| `HangfireUsername`, `HangfirePassword` | Job dashboard at `/hangfire` |
| `ProjectMonitorApiKey` | Optional: heartbeat to Project Monitor |

Put Nginx Proxy Manager in front with `proxy_buffering off;` so seeking works.

## Developing

Requires the .NET 11 SDK, Node 26 and Docker.

```bash
dotnet run --project Rabbithole.Core    # API on :5070 with a throwaway Postgres container, seeded
```

```bash
cd rabbithole.app && npx expo start     # web and Android
```

```bash
dotnet test                             # integration tests against a throwaway Postgres container
```

In development the settings table is seeded on every start. Set `NAVIDROME_URL` in your shell before starting the API to use a real
Navidrome.

EF Core migrations are created with:

```bash
dotnet ef migrations add <Name> --project Rabbithole.Domain --startup-project Rabbithole.Core --output-dir Database/Migrations
```
