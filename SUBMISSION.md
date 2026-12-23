# Submission

## Links

| | |
|---|---|
| Live app | https://ajaia-docs-pgf3.onrender.com |
| API | https://ajaia-docs-pgf3.onrender.com/api (needs a signed-in session) |
| API status | https://ajaia-docs-pgf3.onrender.com/health |
| Source repository | https://github.com/Dani306/Ajaia-AI-Native-Assessment |
| Walkthrough video | https://drive.google.com/file/d/1C-AUmZoYY_v4d6EnF3hP6iZtqwXMThx7/view |

The free server sleeps when idle, so the first load can take about a minute. The free database expires 30 days after deployment.

## Demo accounts

Password for all three: `Demo@123`

| Person | Email |
|---|---|
| Alex Morgan | alex@ajaia.demo |
| Sarah Chen | sarah@ajaia.demo |
| James Wilson | james@ajaia.demo |

**To review sharing:** sign in as Alex, create a document, and share it with Sarah as "Can edit" and James as "Can view". Log out and open it as each of them. Tabs in one browser share a session, so signing in as someone else switches every tab. To see two people side by side, open the second one in a private window.

## What is included

| File or folder | Contents |
|---|---|
| `frontend/` | Angular app |
| `backend/` | ASP.NET Core API and its tests |
| `README.md` | Setup, configuration, tests, deployment |
| `ARCHITECTURE.md` | Design, priorities and tradeoffs |
| `AI_WORKFLOW.md` | How AI was used and checked |
| `CHECKLIST.md` | What was built and what was cut |
| `Dockerfile`, `docker-compose.yml`, `render.yaml` | Local and hosted deployment |
| `WALKTHROUGH_URL.txt` | Video link |

## Working end to end

- Sign in, sign out and switch accounts
- Create, rename, edit, delete and search documents
- Rich text: bold, italic, underline, strikethrough, three heading levels, lists, quotes, alignment, undo and redo
- Autosave with retry and conflict protection
- `.txt` and `.md` import, up to 1 MB
- Sharing as viewer or editor, enforced by the API

## Not included

- Live co-editing, comments, version history
- `.docx` import and document export
- Sign-up and password reset

## With another 2–4 hours

1. Version history with restore, built on the version number each save already has
2. Presence: show who else has the document open, to avoid conflicts before they happen
3. `.docx` import and Markdown export
