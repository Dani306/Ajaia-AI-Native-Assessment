# Architecture

## Overview

```
Browser: Angular + TipTap
      │  same address: /api/*, session cookie
ASP.NET Core: serves the Angular files + REST API
      │  EF Core
PostgreSQL
```

The API serves the built frontend, so there is one container, one URL and no cross-origin setup. The cost is that the two can't be released separately, which doesn't matter at this size.

## What was prioritized

Losing someone's writing, or showing it to the wrong person, are the two failures a document editor can't have. Autosave and permissions therefore came first. Real-time editing, comments, version history and `.docx` import were cut to do those two properly.

## Responsibilities

| Part | Does |
|---|---|
| `frontend/src/app/core` | API calls, session, route guard, error messages |
| `frontend/src/app/dashboard`, `shell` | Lists, search, import, navigation |
| `frontend/src/app/editor` | TipTap wrapper, toolbar, `Autosave`, share dialog |
| `backend/…/Controllers` | HTTP only: read the request, call a service |
| `backend/…/Services` | All rules: access, versions, sharing, import, content validation |
| `backend/…/Data` | Entities, migrations, demo accounts |

There is one API project with folders rather than several "clean architecture" projects, and no repository layer, because EF Core already is one.

## Data model

- **Users** — unique email, hashed password
- **Documents** — owner, title, `ContentJson` (`jsonb`), `Version`, timestamps
- **DocumentShares** — document + user (primary key), `Viewer` or `Editor`

The combined key makes duplicate shares impossible. Ownership lives only on the document, so it can't contradict a share. Deleting a document deletes its shares; a user who owns documents can't be deleted.

## Sign-in and permissions

Login checks the password hash (ASP.NET Core Identity's hasher) and returns a 12-hour JWT in an `HttpOnly`, `Secure`, `SameSite=Lax` cookie. Page scripts can't read it, and other sites can't send it with a write request. Each request also checks that the account still exists. After ten wrong passwords for one email, sign-in for it pauses for up to a minute.

Every endpoint needs a session unless it opts out. All document access rules live in `DocumentService`. For saves and renames the rule is part of the SQL statement that writes, so nothing is stored once access has been removed:

| | Read | Edit, rename | Delete, share |
|---|---|---|---|
| Owner | ✓ | ✓ | ✓ |
| Editor | ✓ | ✓ | 403 |
| Viewer | ✓ | 403 | 403 |
| Anyone else | 404 | 404 | 404 |

Strangers get 404 rather than 403, so guessing IDs doesn't reveal which documents exist. The frontend hides what you can't do, but only for convenience.

## Content

TipTap's JSON is stored as it is, so what you reopen is exactly what you saved. Before storing it, the API checks that it contains only what the editor can produce: known nodes, in allowed places, with known properties. No HTML is stored or rendered.

Markdown files are parsed on the server and converted straight to that JSON.

## Autosave

1. An edit starts a one-second timer; more typing restarts it.
2. Only one save runs at a time. Edits made meanwhile go into the next one, so a slow response can't overwrite newer text.
3. Each save sends the version it started from. The API updates the row only if that is still the current version, in a single SQL statement. Otherwise it returns 409.
4. On 409 the user chooses: keep their text as a copy, or load the latest version. Nothing is overwritten or discarded silently.
5. If the connection fails, the text stays in the editor and is retried every five seconds.
6. Leaving the page saves first, and warns if that fails.

If a save succeeds but its reply is lost, the retry would look like a conflict with yourself. The editor compares the stored content with what it sent and carries on if they match.

## Tradeoffs

| Decision | Gives up |
|---|---|
| Whole-document saves with a version check | Merging simultaneous edits |
| JWT in a cookie | Revoking one session before it expires |
| Migrations at startup | Safe rollout across several servers |
| Plain cookies and demo users | Real account management |

## Next steps

1. Live co-editing with Yjs, which TipTap supports; it would replace the version check.
2. Version history, starting from a snapshot table.
3. Real accounts: sign-up, password reset, and sessions that can be ended from the server.
