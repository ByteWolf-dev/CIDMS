# Document Management System (DMS)

A small document management system for learning and demonstration. Users upload PDF files, add new versions, send them for review and approve or reject them. Every step is recorded in an activity history.

This is a prototype. It is not hardened for production, does not scan files for malware and makes no compliance claims.

## Technology

| Area | Version |
|---|---|
| .NET SDK / ASP.NET Core | 10.0 |
| Entity Framework Core (SQL Server), Identity | 10.0.16 |
| FluentValidation / Mapster / Swashbuckle (Swagger UI) | 12.2.0 / 10.0.15 / 10.3.1 |
| xUnit | 2.9.3 |
| Angular / Angular Material | 21.2 |
| Node.js | 20.19, 22.12 or 24 and newer |
| SQL Server | 2022 (Developer, Express or container) |

## Setup

1. Start SQL Server. With Docker, choose your own password:

   ```bash
   docker run -d --name dms-sql -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD='<sa-password>' \
     -p 127.0.0.1:14333:1433 mcr.microsoft.com/mssql/server:2022-latest
   ```

2. Store the connection string and the password for the demo accounts outside the repository:

   ```bash
   dotnet user-secrets --project src/Web set "ConnectionStrings:Dms" \
     "Server=127.0.0.1,14333;Database=Dms;User Id=sa;Password=<sa-password>;TrustServerCertificate=True"
   dotnet user-secrets --project src/Web set "DemoUsers:Password" "<demo-password>"
   ```

   The demo password needs at least 6 characters with upper case, lower case, a digit and a symbol.

3. Build the frontend and start the application:

   ```bash
   dotnet dev-certs https --trust
   cd src/Frontend && npm ci && npm run build && cd ../..
   dotnet run --project src/Web
   ```

- Application: <https://localhost:7274>
- Swagger UI: <https://localhost:7274/swagger>

In development, the application applies migrations and creates demo data at startup. Restarting does not create duplicates.

For frontend work, keep the backend running and start `npm start` in `src/Frontend`. The site is then at <http://localhost:4200>; a proxy forwards `/api` to the backend.

### Demo accounts

All accounts use the password from `DemoUsers:Password`.

| Email | Name | Role |
|---|---|---|
| `employee@dms.local` | Lena Hofer | Employee |
| `reviewer@dms.local` | Markus Steiner | Reviewer |
| `admin@dms.local` | Claudia Wagner | Admin |

Seven more accounts own or review documents: the employees `sarah.gruber`, `jonas.leitner`, `nina.fuchs`, `tobias.moser` and `david.pichler` and the reviewers `julia.brandner` and `stefan.wimmer`, all `@dms.local`.

The 27 demo documents belong to the fictional company "Muster GmbH". They are listed in `DemoDocuments.cs`, the PDF files are in `src/Core/Data/DemoFiles`. They are only created in an empty database; to get them in an existing one, delete the database and restart.

### Database migrations

```bash
dotnet tool restore
dotnet ef migrations add <Name> -p src/Core -s src/Web -o Migrations
```

## Tests

```bash
dotnet test tests/UnitTests         # no database needed
dotnet test tests/IntegrationTests  # uses the SQL Server from ConnectionStrings:Dms
```

The integration tests start the real application. They create their own database, `DmsTests_<random>`, and delete it at the end; the development database is not touched.

## Project structure

| Folder | Responsibility |
|---|---|
| `src/Domain` | Entities and business rules, such as the allowed status changes. No references to other projects. |
| `src/Core` | Services, EF Core context, configuration, migrations and demo data. |
| `src/Web` | Controllers, request DTOs, validators, mapping, login and error handling. |
| `src/Frontend` | Angular application. |
| `tests` | Unit tests and SQL Server integration tests. |

Good classes to read first: `DocumentVersion` (status rules), `DocumentVersionQueries` (who may see what), `WorkflowService` (review), `CrudController` and `CrudService` (shared CRUD), `ApiExceptionHandler` (errors).

## How it works

### One request, step by step

Example: approving a version.

1. Angular sends `POST /api/versions/{id}/approve` with the session cookie, the antiforgery header and the `rowVersion` it read earlier.
2. ASP.NET Core checks the cookie, the role and the antiforgery token.
3. `VersionsController` validates the input and calls `WorkflowService`.
4. `WorkflowService` loads the version and calls `DocumentVersion.Approve`, which checks the business rules.
5. One `SaveChangesAsync` writes the new status and the audit entry in a single transaction.
6. The controller returns the updated version. If something throws, `ApiExceptionHandler` turns it into a `ProblemDetails` response.

### Database

- A `Category` has many `Documents`. A `Document` has many `DocumentVersions` and `AuditLogs`.
- The PDF bytes are in `DocumentVersions.FileContent`. EF Core maps this column to its own class, `DocumentFile`, so lists and status changes never load the files.
- Unique indexes: category name, (document, version number) and (document, file hash).

Three values are easy to confuse:

| Value | Meaning |
|---|---|
| `VersionNumber` | The number users see: 1, 2, 3 |
| `RowVersion` | Changed by SQL Server on every update of the row; used to detect conflicts |
| `FileHash` | SHA-256 of the file content; used to find duplicates and check integrity |

### Login

1. Angular calls `GET /api/auth/antiforgery` and receives the `XSRF-TOKEN` cookie.
2. `POST /api/auth/login` checks the password with ASP.NET Core Identity and sets an HttpOnly session cookie.
3. The browser sends this cookie with every request. The server reads the user and roles from it.
4. Angular copies the `XSRF-TOKEN` cookie into a header for every write request. Another website cannot do this.
5. The antiforgery token belongs to one user, so Angular fetches a new one after login and logout.
6. Logout deletes the session cookie.

### Who may see and do what

| Role | Sees | Can do |
|---|---|---|
| Everyone signed in | Approved versions and all of their own | Upload, edit and submit own documents |
| Reviewer | Also everything that was submitted for review | Approve or reject uploads of others |
| Admin | Everything | Review uploads of others, manage categories |

Nobody can review their own upload. Hidden records return 404, so their existence is not revealed.

### Concurrency

Two reviewers open the same pending version and both hold the same `rowVersion`. EF Core sends `UPDATE ... WHERE Id = @id AND RowVersion = @token`. The first update matches and SQL Server changes the token. The second matches no row, EF Core throws `DbUpdateConcurrencyException`, and the API returns 409. The user reloads and sees the first decision.

Simultaneous uploads are handled by the unique indexes: the second insert fails and also returns 409.

### SHA-256

The server hashes the uploaded bytes. Identical files cannot become two versions of the same document, even under another name. The integrity check hashes the stored file again and compares the results. A hash is not encryption: someone who can change both the file and the hash in the database would not be detected.

## Choices and limits

- Files are stored in SQL Server, which keeps setup and transactions simple. A large system would use separate file storage.
- Uploads are limited to 10 MiB and held in memory while they are processed.
- The PDF check looks at the extension and the first bytes only.
- Three endpoints were added to the planned API because the user interface needs them: `GET /api/auth/antiforgery`, `GET /api/documents/status-counts` and `GET /api/versions/pending`.
- Category changes are not in the activity history, which belongs to documents.
