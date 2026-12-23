# Checklist

Each item is ticked only after it has been run and tested.

## Must have
- [x] Project setup, database schema and migration, demo users
- [x] Login, logout, current user
- [x] Create, list, open, rename and delete documents
- [x] Permissions enforced by the API
- [x] Sharing: grant, change and revoke access
- [x] Import `.txt` and `.md`
- [x] Automated tests for the backend (70, of which 61 use real PostgreSQL) and the frontend (14)
- [x] Login page, sidebar and dashboard
- [x] Rich-text editor and toolbar
- [x] Autosave with version check, retry and conflict handling
- [x] Share dialog
- [x] API serving the frontend as one app, in production mode
- [x] Docker image built and started against an empty database
- [x] README, ARCHITECTURE, AI_WORKFLOW, SUBMISSION
- [x] Live deployment tested as all three users
- [x] Backend and security audit: direct API attacks, fixes and regression tests
- [x] Full Alex and Sarah workflow on the live site: create, refresh, import, share as viewer, then as editor
- [x] Release check: production builds, missing settings, empty database, restart, no cross-site access
- [x] Walkthrough video recorded

## Should have
- [x] Viewer and Editor roles
- [x] Search, responsive layout, Swagger (development only)

## Nice to have
- [x] Text alignment
- [x] Usability pass: header and warnings always visible, name-first new documents, drag-and-drop import, clearer sharing, toolbar that wraps on phones

## Cut
Real-time editing, comments, version history, `.docx` import, export
