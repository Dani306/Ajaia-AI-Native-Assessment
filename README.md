# Ajaia Docs

A lightweight collaborative document editor: write rich-text documents, import `.txt` and `.md` files, and share them with other people as viewers or editors.

- **Live app:** https://ajaia-docs-pgf3.onrender.com
- **API:** https://ajaia-docs-pgf3.onrender.com/api (needs a signed-in session) · **Status:** https://ajaia-docs-pgf3.onrender.com/health

## Demo accounts

All three use the password `Demo@123`. The sign-in page lists them; choose one to fill in the form.

| Name | Email |
|---|---|
| Alex Morgan | alex@ajaia.demo |
| Sarah Chen | sarah@ajaia.demo |
| James Wilson | james@ajaia.demo |

These are public demo accounts. Don't store anything private in them.

**Try sharing in two minutes:** sign in as Alex, create a document, choose **Share**, give Sarah "Can edit" and James "Can view". Then use **Log out or switch account** to open it as each of them. Tabs in one browser share a session, so signing in as someone else switches every tab. To see two people side by side, open the second one in a private window.

## Features

- Create, rename, edit and delete documents
- Bold, italic, underline, strikethrough, headings 1–3, bulleted and numbered lists, quotes, alignment, undo and redo, with the usual keyboard shortcuts
- Autosave one second after typing stops, with visible status, automatic retry and conflict protection
- Import `.txt` and `.md` files of up to 1 MB as new documents, from a button or by dropping the file on the document list
- Share as **Viewer** or **Editor**, change access, revoke it, or copy a link that only works for people with access
- Separate lists for your documents and documents shared with you, plus search

### Supported files

Only `.txt` and `.md`, up to 1 MB. `.docx` is not supported. Markdown the editor has no equivalent for (tables, images, links, raw HTML) is kept as readable text instead of being dropped.

## Tech stack

Angular 21, TypeScript, Tailwind CSS 4, TipTap 3 · ASP.NET Core on .NET 10, EF Core · PostgreSQL 17 · xUnit and Vitest

## Run it locally

### Option 1: Docker only

```
docker compose up --build
```

Open http://localhost:8080. The database, tables and demo accounts are created automatically.

### Option 2: for development

Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download), Node 20.19+ (or 22.12+), and PostgreSQL 17. Docker can provide the database.

1. Start the database on port 5433:
   ```
   docker compose up -d db
   ```
2. Start the API on http://localhost:5080:
   ```
   dotnet run --project backend/Ajaia.Docs.Api
   ```
3. In a second terminal, start the frontend on http://localhost:4200:
   ```
   cd frontend
   npm install
   npm start
   ```

To use your own PostgreSQL server, set `ConnectionStrings__Default` before step 2. In development, interactive API documentation is at http://localhost:5080/swagger; it is turned off in production.

## Configuration

Set through environment variables. Locally, every value has a working default.

| Variable | Needed in production | Purpose |
|---|---|---|
| `ConnectionStrings__Default` | Yes | PostgreSQL connection string (`Host=…;Database=…;Username=…;Password=…`) or address (`postgresql://…`) |
| `Jwt__Key` | Yes | Random text of at least 32 characters that signs sessions. The app won't start without it. In development a temporary key is generated, so restarting the API signs everyone out. |
| `SeedDemoData` | For the demo | `true` creates the demo accounts in an empty database |
| `PORT` | Set by the host | Port to listen on |

There is no CORS setting: the frontend and API share one address, so requests from other sites are not allowed.

## Database migrations

Migrations run when the API starts. To add one after changing the entities:

```
cd backend
dotnet tool restore
dotnet ef migrations add <Name> --project Ajaia.Docs.Api --output-dir Data/Migrations
```

## Tests

The API tests start the real application against a temporary PostgreSQL database, so the database from step 1 must be running. Set `TEST_DATABASE` to use another server.

```
dotnet test backend
```

```
cd frontend
npm test -- --watch=false
```

## Deployment

One Docker image serves both the frontend and the API. [`render.yaml`](render.yaml) describes everything Render needs: a free web service and a free PostgreSQL database.

1. In Render, choose **New → Blueprint** and select this repository.
2. Check that both plans say **Free**, then apply.

Render creates the database, connects the app to it, and generates `Jwt__Key`. There are no secrets to copy. Pushing to `main` deploys again; documents are kept, because they live in the database rather than in the container.

## Known limitations

- No live co-editing. If two people edit at once, the second save is stopped and that person can keep their text as a copy or load the latest version.
- Accounts are the three demo users: no sign-up or password reset. Signing out clears the browser's session, but a copied session would stay valid for up to 12 hours.
- The document list shows the 200 most recently changed documents.
- On the free tier the server sleeps when idle, so the first visit can take about a minute.
- Render's free database expires 30 days after it is created, and has no backups. Any other PostgreSQL server works by changing `ConnectionStrings__Default`.

See [ARCHITECTURE.md](ARCHITECTURE.md) for how it works and why.
