# Running the TMS full-stack app

## Prerequisites / artifacts

No env files or generated secrets are needed beyond what's committed:

- PostgreSQL must be up on `localhost` with the `TmsDatabase` connection string
  from `TmsApi.Api/appsettings.Development.json`
  (`Host=localhost;Database=TmsDb;Username=postgres;Password=postgrespass`).
  The API runs `context.Database.Migrate()` + idempotent demo seeding on startup,
  so the schema and demo courses (CS-101, CS-201, DB-401 full, WEB-201 empty)
  are created automatically.
- `tms-client/node_modules` — install with `npm install` in `tms-client` if missing.
- NuGet packages restore on first `dotnet run`/build.

## Running the servers

1. **API — port 5294** (ASP.NET Core 10):

   ```
   dotnet run --project TmsApi.Api --launch-profile http
   ```

   Detached (PowerShell):

   ```
   powershell -NoProfile -ExecutionPolicy Bypass -File .freebuff/start-api.ps1
   ```

   Logs: `.freebuff/api.log` (+ `.freebuff/api.log.err`). Health check:
   `curl http://localhost:5294/health`.

2. **Angular dev server — port 4200**:

   ```
   cd tms-client && npm start
   ```

   It proxies `/api` and `/hubs` to `http://localhost:5294` via
   `tms-client/proxy.conf.json` (relative `environment.apiUrl`/`hubUrl` in
   `src/environments/`), so the browser only ever talks to `localhost:4200`.

3. Open http://localhost:4200 — demo login: `admin` / `Password123!`
   (sets the HttpOnly `tms_auth` cookie and the `XSRF-TOKEN` cookie).

## Notes

- After server-side changes, restart the API (`dotnet run` recompiles).
- The Angular dev server reads `proxy.conf.json` only at startup; restart it
  after changing the proxy target.
