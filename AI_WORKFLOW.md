# AI workflow

## Tools

**Claude Code** (Claude Opus 5.6, desktop app) for planning, code, tests, browser testing and documentation. No AI is used inside the product itself.

## How the work was split

I set the product scope, chose the stack, and gave Claude a detailed specification. I asked for an architecture review before any code, approved it, and set the working rules: one feature at a time, each one run and tested before the next, and no major design change without my approval. Claude wrote most of the code and ran the checks described below.

I stopped and removed the first version, then chose the stack and approved the design before any new code was written. Once the app worked, I asked for separate usability, security and release reviews, which found several of the problems listed below. I also signed in as each demo user on the live site so that each role could be checked there.

## Where AI saved the most time

- Turning the specification into an architecture with explicit scope cuts
- Writing the API, Angular components and tests across two languages
- Diagnosing build and environment failures from logs
- Repeating full user journeys in a real browser as three different people

## What was changed or rejected

| AI output or suggestion | What happened |
|---|---|
| A first version started in Next.js | Stopped and removed; I chose Angular and .NET instead |
| My specification's separate rename endpoint and share IDs | Simplified after review to one `PATCH`, and a document + user key that rules out duplicates |
| Lucide's Angular icon package | Replaced. It is a single 19 MB file that crashed the production build; importing 26 single icons brought the first download to about 90 kB |
| An indirect dependency with a known high-severity vulnerability | Caught because warnings are treated as errors; pinned to a patched version |
| TipTap's default trailing paragraph | Turned off, because it could change and re-save a document that someone only clicked into |
| "Something went wrong" when a session ended during editing | Found in browser testing; replaced with a message that says what to do |
| First version of the deployment | Testing the live site showed the first sign-in took 15 seconds on the free server. Compiling ahead of time and warming up at startup brought it to 1.9 seconds |
| Editor header that scrolled away with the page | A usability review showed that, far down a long document, the save status and "not saved" warnings were out of sight. Only the document scrolls now |
| Backend that passed all 37 of its tests | A later audit attacked the API directly and still found bugs: lists nested seven levels deep couldn't be saved, and some malformed requests caused server errors. Fixed, with a test for most of them |
| A second tab that kept showing the previous account | Found while testing the release as Alex and Sarah on the live site; open tabs now follow an account switch |

## How it was verified

**Automated:** 70 backend tests, 61 of which run the real application against real PostgreSQL with no mocked permissions. 14 frontend tests cover autosave timing, retries, conflicts, error messages and dropped files.

**Testing the tests:** in a throwaway copy, the viewer rule and the version check were deliberately removed. Of the seven tests run against it, the three that cover those rules failed.

**In the browser**, on the production build:

- Formatting is identical after a refresh
- A viewer gets no editing tools, and a direct API save returns 403
- An editor can edit but not share or delete
- Two conflicting edits: neither is lost
- Server stopped while typing: warning shown, text kept, saved by itself when the server returned
- Leaving right after typing still saves
- Signed out while typing: text kept, and saved after signing back in
- Changing and removing access takes effect; a removed person can no longer open the document
- Markdown import, and rejection of wrong, empty and oversized files
- Search, delete with confirmation, and phone-sized layouts
- Every toolbar button, and every shortcut the toolbar added to its tooltips

**On the live site**, signed in as each demo user: creating, formatting, autosave, import and sharing work; an editor can't share or delete; a viewer can't save, rename or change their own access, even by calling the API directly.

**Security audit:** 163 checks sent straight to the API, without the frontend: forged and expired tokens, guessed document IDs, each role trying what it may not do, access removed during a save, malformed content, and unusual files. The first run found 40 genuine failures, several with the same cause; after the fixes all pass.

## What AI did not decide

Scope, stack, architecture approval, and which accounts and services to use were my decisions.
