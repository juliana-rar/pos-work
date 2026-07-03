# pos-work — ultimatum POS

A restaurant point-of-sale and management web app ("ultimatum") built with **.NET 9 Blazor**
(interactive server rendering) and **SQL Server**, fully containerized with **Podman**.

The UI is written in Catalan; all code, comments and documentation are in English.

> `pos-work` is a self-contained copy of the ultimatum app with its own Git repository
> and its own Podman stack (compose project name: `pos-work`). It shares no runtime state
> with the sibling `sushibuffet` copy, but note that the local `dotnet run` profile uses the
> same ports (7167 / 5109) as `sushibuffet`, so don't run both outside containers at once.

---

## Tech stack

| Layer        | Technology                                             |
|--------------|--------------------------------------------------------|
| Frontend     | Blazor Web App (.NET 9), interactive **server** render |
| UI components| Syncfusion.Blazor (Grid, Navigations, Themes) 28.2.11  |
| Auth         | ASP.NET Core Identity (cookie auth, `Admin` role)      |
| Data access  | EF Core 9 (`ApplicationDbContext`) + raw stored procs  |
| Database     | SQL Server 2022 (`posdb`)                              |
| Containers   | Podman / `podman compose`                              |

---

## Architecture at a glance

- **Rendering.** `Components/App.razor` sets the render mode to `InteractiveServer` only for
  interactive routing requests; static requests render server-side without a circuit.
- **`<base href="/home">`.** The app base is `/home`, so relative links (e.g. `href="tpv"`)
  resolve to `/tpv`, `/comandesadmin`, `/web`, etc.
- **Data layer.** `Data/ServeiDades.cs` is a scoped service that calls the database almost
  entirely through **stored procedures** (`FromSqlRaw` / `ExecuteSqlRaw`). Result sets are
  mapped back to EF entities by column name, so procedure output columns must match the
  entity properties exactly.
- **Startup seeding.** On boot the app runs `EnsureCreated()` (schema), then
  `DatabaseSeed.EnsureAsync()` (stored procedures + demo data), then `IdentitySeed` (admin
  role + user). All three are idempotent.

---

## Project layout

```
pos-work/
├── podman/
│   ├── podman-compose.yml     # db + web services (project name: pos-work)
│   ├── Containerfile          # multi-stage .NET 9 build → aspnet runtime
│   └── .env                   # SA_PASSWORD, ADMIN_PASSWORD (not for committing real secrets)
├── ultimatum/
│   ├── ultimatum.csproj       # embeds Data/seed_tpv.sql as a resource
│   ├── Program.cs             # startup + seeding wiring
│   ├── Components/
│   │   ├── App.razor          # host document, render mode, <base href="/home">
│   │   ├── Routes.razor       # router + AuthorizeRouteView
│   │   ├── Layout/NavMenu.razor
│   │   ├── Account/           # Identity UI (login, register, manage…)
│   │   └── Pages/             # application pages (see Routes below)
│   └── Data/
│       ├── ApplicationDbContext.cs
│       ├── ServeiDades.cs     # main data service (stored-procedure calls)
│       ├── DatabaseSeed.cs    # runs the embedded SQL seed at startup
│       ├── IdentitySeed.cs    # seeds the Admin role + initial admin user
│       ├── seed_tpv.sql       # embedded SQL: stored procedures + demo data
│       └── *.cs               # entities: Reserva, Carta, Taula, Comanda, …
└── ultimatum.sln
```

---

## Routes

| Route            | Page                    | Access        | Purpose                                   |
|------------------|-------------------------|---------------|-------------------------------------------|
| `/home`          | `Home.razor`            | Public        | Admin dashboard — cards to the main areas |
| `/comandesadmin` | `Comandesadmin.razor`   | **Admin only**| Manage / supervise all orders             |
| `/comandes`      | `Comandes.razor`        | Authenticated | Orders view                               |
| `/tpv`           | `Tpv.razor`             | Authenticated | Point-of-sale terminal                    |
| `/tpvcalculadora`| `Tpvcalculadora.razor`  | Authenticated | Payment / change calculator               |
| `/web`           | `Web.razor`             | Public        | Public restaurant landing page (JING DUCK)|
| `/reserves`      | `Reserves.razor`        | Authenticated | Reservations list                         |
| `/`              | `Index.razor`           | Public        | Resolves the authenticated user id        |

The top navigation bar (`NavMenu.razor`) is intentionally hidden on the full-screen app
pages (`/home`, `/web`, `/tpv`, `/comandesadmin`, `/comandes`).

---

## Database & seeding

The database is **not** managed by EF migrations. Instead:

1. `EnsureCreated()` builds the tables from the EF model on first run.
2. `DatabaseSeed.EnsureAsync()` reads the **embedded** `Data/seed_tpv.sql`, splits it on the
   `GO` batch separators (a client directive, not T-SQL), and executes each batch. The script
   creates the stored procedures the app needs and inserts demo data. It is idempotent
   (`CREATE OR ALTER` for procedures, `IF NOT EXISTS` for demo data), so it runs safely on
   every boot.
3. `IdentitySeed.EnsureAdminAsync()` ensures the `Admin` role and an initial admin user exist.
   The admin email defaults to `AdminUser:Email`; the password comes from `AdminUser:Password`
   or the `ADMIN_PASSWORD` env var (a strong temporary one is generated and logged if neither
   is set).

### Stored procedures

The app calls the database through stored procedures. Because EF's `EnsureCreated` only
creates tables, these procedures must be provided separately — that is what `seed_tpv.sql`
(auto-run at startup) is for.

Every stored procedure `ServeiDades` calls is **seeded automatically** by `seed_tpv.sql`:

| Procedure            | Used by                             | Notes                                      |
|----------------------|-------------------------------------|--------------------------------------------|
| `ObtenirComanda`     | `ObtenirComandaAsync`               | Reads orders for the TPV (`JoinComanda`)   |
| `AfegirComanda`      | `AfegirComandaAsync`                | Appends a dish to a table's active order   |
| `BorrarComanda`      | `BorrarComandaAsync`                | Deletes an order and its lines             |
| `ObtenirReserva`     | `ObtenirReservaAsync`               | Reads reservations (`Reserva`)             |
| `CrearReserva`       | `CrearReservaAsync`                 | Inserts a reservation                      |
| `ObtenirCarta`       | (menu read; used via a raw query)   | Reads the menu (`Carta`)                   |
| `AdminCrearPlat`     | `AdminCrearPlatAsync`               | Inserts a dish (`@idusuari` audit-only)    |
| `AdminEsborrarPlat`  | `AdminEsborrarPlatAsync`            | Deletes a dish (blocked by FK if ordered)  |
| `AdminEditarPreuPlat`| `AdminEditarPreuPlatAsync`          | Updates a dish's price                     |
| `ActualitzarPlat`    | `ActualitzarPlatAsync`              | Updates all fields of a dish               |
| `ObtenirTaula`       | `ObtenirTaulaAsync`                 | Reads a table by `idtaulanumero` (`Taula`) |
| `InsertarTaula`      | `InsertarTaulaAsync`                | Creates a table with a given number        |

Result-set procedures (`ObtenirComanda`, `ObtenirReserva`, `ObtenirCarta`, `ObtenirTaula`)
select columns that match their target entity exactly, since EF maps `FromSqlRaw` results by
column name. `InsertarTaula` uses `IDENTITY_INSERT` so the created row's `idtaulanumero` equals
the table number the app filters and displays on.

### Applying the seed by hand

The seed runs at startup, but you can also apply it manually against a running container:

```bash
podman cp pos-work/ultimatum/Data/seed_tpv.sql pos-work-db:/tmp/seed_tpv.sql
podman exec pos-work-db /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P "$SA_PASSWORD" -C -d posdb -i /tmp/seed_tpv.sql
```

---

## Running the stack

All commands assume the `podman/` directory (where `podman-compose.yml` and `.env` live).
On this machine `podman compose` delegates to the Docker Compose provider; `podman-compose`
would work too if installed.

```bash
# from pos-work/podman
podman compose -f podman-compose.yml build web      # build the app image
podman compose -f podman-compose.yml up -d           # start db + web
podman compose -f podman-compose.yml logs -f web     # tail the app logs
podman compose -f podman-compose.yml down            # stop the stack
```

| Service       | Container      | Host port | Container port |
|---------------|----------------|-----------|----------------|
| Web (Blazor)  | `pos-work-web` | **8085**  | 8080           |
| SQL Server    | `pos-work-db`  | 1433      | 1433           |

Open the app at **http://localhost:8085/home**.

The database lives in a **named volume** (`pos-work_dbdata`), so `down` / recreate keeps the
data. The name is fixed so renaming the project folder does not orphan the volume.

### Configuration

Set in `podman/.env` (used by `podman-compose.yml`):

- `SA_PASSWORD` — SQL Server `sa` password (must satisfy SQL Server complexity rules).
- `ADMIN_PASSWORD` — initial admin user password read by `IdentitySeed` at startup.

The web container overrides the connection string to point at the `db` service and runs with
`ASPNETCORE_ENVIRONMENT=Production`.

> Do not commit real secrets. `.env` is for local development only.

---

## Local development (without containers)

You can run the app directly with the .NET SDK, but it still needs a reachable SQL Server and
a `DefaultConnection` connection string (via user secrets, `appsettings.Development.json`, or
env var). Remember the `dotnet run` ports (7167 / 5109) collide with `sushibuffet`.

```bash
cd ultimatum
dotnet run
```

---

## Known issues & notes

- **No EF migrations.** Schema comes from `EnsureCreated()`; changing an entity on an existing
  database will not alter its table. Introduce EF migrations if the schema needs to evolve.
- Seeding errors are logged but **non-fatal** — the app will still start if a seed batch fails,
  so check the startup logs after schema/procedure changes.
