# Baltijos biologinės įvairovės iššūkių žaidimas

Educational field game for schools, nature centres and regional parks. A teacher chooses a location in Lithuania and a season. The application retrieves biodiversity observations near that place from the [GBIF Occurrence API](https://techdocs.gbif.org/en/openapi/v1/occurrence) and creates tasks from them: recognise a species group, find features of a common local species, compare seasonal observations, or answer a question from an observation card. Students submit evidence, earn points and unlock harder tasks. Confirmed external observations are always shown separately from student-submitted data, and the system does not encourage collecting or disturbing protected species.

**Status:** repository base. Features are specified and implemented one by one in `specs/`.

## Documentation

- [Requirements](docs/requirements.md) – scope, functional and non-functional requirements, business rules
- [User experience, flows and wireframes](docs/ux.md)
- [Architecture and feature list](docs/architecture.md)
- [Deployment](docs/deployment.md) – server, Docker Compose, update, rollback, backups and checks
- `specs/NNN-name/` – specification, plan and tasks of each feature
- [AGENTS.md](AGENTS.md) and [constitution](.specify/memory/constitution.md) – rules for AI-assisted development

## Technology

.NET 10 and ASP.NET Core Web API, Entity Framework Core with PostgreSQL 17, React with TypeScript, Vite and Tailwind CSS, xUnit, Vitest and React Testing Library. See [docs/architecture.md](docs/architecture.md) for the reasons.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) 22 or newer
- [Docker](https://www.docker.com/) (local PostgreSQL)
- `dotnet-ef` tool: `dotnet tool install --global dotnet-ef`

## Local setup

1. Clone the repository.
2. Copy `.env.example` to `.env` and set `POSTGRES_PASSWORD`.
3. Start the database: `docker compose up -d`
4. Give the API its connection string (replace the password with the one from `.env`):

   ```
   dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=project;Username=project;Password=<password>" --project backend/src/Project.Api
   ```

## Database and migrations

Schema changes are EF Core migrations stored in `backend/src/Project.Api/Migrations`.

- Create a migration: `dotnet ef migrations add <DescriptiveName> --project backend/src/Project.Api`
- Apply migrations: `dotnet ef database update --project backend/src/Project.Api`

The first migration CreateIdentityTables exists (ASP.NET Core Identity tables and the seeded roles Student, Teacher, Administrator) and is applied with `dotnet ef database update --project backend/src/Project.Api`.
The migration CreateClassesTable adds the table Classes (name, unique 6-character code, owner, creation time).
The migration CreateClassMembershipsTable adds the table ClassMemberships (student, class, start time, end time; a student has one active membership).
The migration CreateObservationsAndTasksTables adds the tables Observations (copies of GBIF observations) and ClassTasks, and the location and season of a class.
The migration AddTeacherTaskFields adds the columns Title and Source to ClassTasks (existing tasks get the source Gbif).
The migration CreateSubmissionsTable adds the table Submissions (answer, evidence, submission time; one submission per student and task; the student's data stay when a task is deleted).
The migration AddSubmissionPoints adds the column Points to Submissions (default 0; the points are set by the server when the answer is saved).
The migration AddObservationHelpData adds the optional columns SpeciesKey, LithuanianName, PhotoUrl, PhotoLicense and PhotoSourceUrl to Observations (used by the GBIF help).

## Run

Backend (listens on http://localhost:5080):

```
dotnet run --project backend/src/Project.Api
```

Check: http://localhost:5080/api/health returns `{"status":"ok"}`.

On Windows both parts can be started with a double click on `start-dev.bat` in the repository root (the database must already be running).

Frontend (http://localhost:5173, requests to `/api` are proxied to the backend):

```
cd frontend
npm install
npm run dev
```

The registration page is at http://localhost:5173/register and the endpoint is POST /api/auth/register.

The login page is at http://localhost:5173/login and the endpoint is POST /api/auth/login.
After login the user is taken to the profile page http://localhost:5173/profile, where "Atsijungti" calls POST /api/auth/logout.
Session uses cookie authentication (HttpOnly, Secure, SameSite=Lax). A session ends after 15 minutes of inactivity and at the latest 2 hours after the login; the inactivity time is not exact (a gap of less than 10 minutes always keeps the session, a gap of more than 15 minutes always ends it, in between it depends on the last renewal of the cookie). A logout updates the security stamp of the user, so other copies of the cookie stop working at the next check (at most 5 minutes later).
CSRF: POST requests that change data need the X-CSRF-TOKEN header; the token is returned by GET /api/auth/csrf (fetch it after login).

Access control: GET /api/auth/me returns the current user { id, userName, email, role } when the session is valid and 401 otherwise; the frontend uses it to restore the session after a page refresh.
Role policies Student, Teacher and Administrator exist on the server; a user with the wrong role gets 403 with the error code "AccessDenied" (shown in the UI as "Prieiga uždrausta").
Frontend: protected routes (ProtectedRoute) redirect to /login when there is no session; unknown addresses show the "Puslapis nerastas" page; wrong role shows "Prieiga uždrausta".
No new migration and no new configuration in this feature.

Apply the new migration with: dotnet ef database update --project backend/src/Project.Api

Classes (teacher only): GET /api/classes lists the classes of the logged-in teacher, POST /api/classes creates a class (body `{ "name": "7a" }`, name 1–50 characters; the server generates the 6-character code), GET /api/classes/{id} returns one class and DELETE /api/classes/{id} deletes it.
A student gets 403, a teacher who is not the owner gets 403, an unknown class gets 404 and a visitor gets 401. POST and DELETE need the X-CSRF-TOKEN header.
Frontend: the teacher's starting screen is the class list http://localhost:5173/classes; a new class is created at /classes/new and the class information with the code is at /classes/{id}. The student's starting screen is the task list http://localhost:5173/tasks.
Joining a class (student only): POST /api/classes/join with the body `{ "code": "ab12cd", "confirmChange": false }`. The server removes spaces and converts letters to uppercase; the code must be 6 letters or digits. The answers: 200 (joined, or `alreadyMember` is true when the student is already in this class), 400 (empty or wrong code, or the class is not found; the error is for the field `code`), 409 (the student belongs to another class; the body has `currentClassName` and `newClassName`, and the request is sent again with `confirmChange` true to change the class), 401 for a visitor and 403 for a teacher or an administrator. POST needs the X-CSRF-TOKEN header.
Frontend: a student joins a class at http://localhost:5173/join (menu link “Prisijungti prie klasės”); after joining, the task list opens with the message.

GBIF tasks: a teacher opens a class, chooses “Užduotys” and “Sukurti iš GBIF”, selects a location on the map (Leaflet, OpenStreetMap tiles) or enters coordinates, and chooses a season. Observations are taken from GBIF within 10 km of the location (Lithuania only); only the first 300 GBIF records of the season are read. Endpoints: `POST /api/classes/{id}/gbif-tasks`, `GET /api/classes/{id}/tasks`.

Teacher tasks: on the class tasks screen the teacher chooses “Sukurti savo užduotį” and enters a title (up to 100 characters), a question (up to 500), a correct answer (up to 100), a difficulty group (1–3) and ticks the confirmation that the task does not require collecting, touching or disturbing organisms. The task is shown with the label “Mokytojo užduotis”. The teacher can delete only own tasks (confirmation first); GBIF tasks cannot be deleted. Endpoints (teacher of the class only): `POST /api/classes/{id}/tasks` with the body `{ "title", "question", "correctAnswer", "difficultyGroup", "noOrganismDisturbanceConfirmed" }` (201, 400 with the errors per field, 401, 403, 404) and `DELETE /api/classes/{id}/tasks/{taskId}` (204, 401, 403, 404, 409 for a GBIF task). POST and DELETE need the X-CSRF-TOKEN header. Frontend: `/classes/{id}/tasks/new`.

Student task list (student only): `GET /api/my/tasks` returns the tasks of the student's current class grouped by difficulty group (1–3). Each task has an id, a type, a label (“GBIF” or “Mokytojo užduotis”), a status (`NotDone`, `Done` or `Locked`) and `points` (the points of a done task, null until it is done); each group has `points` (earned) and `maxPoints` (number of tasks now × 10, 20 or 30 points by the group). The response has no question, answer or title. Group 1 is always unlocked; a later group is unlocked when the student has earned at least 60 % of `maxPoints` of the previous group (whole numbers) or when the previous group has no tasks. The unlocking is calculated each time from the current tasks and submissions, so a task added by the teacher can lock a group again, and the points of a deleted task no longer count. `continueTaskId` is the first task that is not done in an unlocked group (null when all are done). A student without a class gets `hasClass` false. The answers: 200, 401 for a visitor and 403 for a teacher or an administrator. Frontend: `/tasks` (menu link “Užduotys”).

Task screen (student only): `GET /api/my/tasks/{id}` returns one task of the student's current class: the identifier, the type, the difficulty group, the label, the title (a teacher task only), the question, the answer options and, for a GBIF task, the observation card (label “Patvirtintas GBIF stebėjimas”, dataset name, licence, link to the GBIF record, place name and coordinates). If GBIF gives the species an IUCN category VU, EN or CR (a protected species), the card has only the place name and `coordinatesHidden` is true; the coordinates are not sent. The response never has the species name or the observation date, and it has the correct answer only inside the student's own `submission`, after the student has submitted the task. The answers: 200, 401 for a visitor, 403 for a teacher, an administrator or a task of a locked group, and 404 when the task does not exist or belongs to another class. Frontend: `/tasks/{id}` (the button “Tęsti” of the task list opens it); the screen shows the warning, the question, the options and the card. The response also has `submission` (null until the student submits the task; then it has the saved `points` and the `correctAnswer`).

GBIF help (student only): `GET /api/my/tasks/{id}/help` returns the two stages of the help of a GBIF task: `firstStage` (`text`, `maskedName`, `photo`) and `secondStage` (lines of `label` and `value`). The content is made from the stored observations; the endpoint does not call GBIF and never returns the correct answer as text, the GBIF class or the coordinates; the second stage gives the data from which the student finds the answer (the date, the numbers of observations). A task of a locked group returns 403, a task of another class, a missing task and a teacher task return 404, a teacher or an administrator gets 403 and a visitor 401. The 60-second timer of the first stage runs in the browser; the second stage stays until the answer is submitted or the task is left. The Lithuanian species names (GBIF vernacular names) and the photo data are requested once when the GBIF tasks are created and stored in the copy of the observation; a photo is used only if its host is in `Gbif:PhotoHosts`, its address is https and its licence is CC0, CC BY or CC BY-NC; for CC BY and CC BY-NC the creator is also required (the creator and the rights holder are stored and shown separately).

Task completion (student only): `POST /api/my/tasks/{taskId}/submissions` with the body `{ "answer", "evidence" }` (answer 1–100 characters, evidence 1–500; spaces at the beginning and the end are removed). A task with answer options accepts only one of them; a task without options (a teacher task, or a question whose answer is a month number) accepts the typed answer. A student submits a task only once and the answer cannot be changed. The server compares the answer with the correct answer of the task, ignoring letter case and spaces at the beginning and the end; a correct answer gives the points of the group (10, 20 or 30), an incorrect one 0 points. The points are saved together with the answer. The response is 201 with `{ id, taskId, answer, evidence, label, submittedAtUtc, points, correctAnswer, unlockedGroup }`; `unlockedGroup` is the number of the group that this submission unlocked (null when none); the label is “Mokinio pateikti duomenys”, so the student's data are always shown separately from the confirmed GBIF observation. The other answers: 400 (the errors are for the fields `answer` and `evidence`: `Required`, `TooLong` or `Invalid`), 401 for a visitor, 403 for a teacher, an administrator or a task of a locked group, 404 when the task does not exist or belongs to another class, and 409 when the task is already submitted. The request needs the X-CSRF-TOKEN header. Frontend: the screen `/tasks/{id}` shows the answer form (options or a text field, the evidence field with a counter, the note that the answer cannot be changed); after submitting, it shows the submitted data under “Mokinio pateikti duomenys”, and the task list shows the status “Padaryta”. If the form has entered data, leaving the screen asks for confirmation. After submitting (and when a submitted task is opened again), the screen shows „Gavote N taškų.“, the correct answer, the submitted data, „Atrakinta N sudėtingumo grupė.“ when a group was unlocked, and the buttons “Kita užduotis” (the same task as “Tęsti”) and “Į užduočių sąrašą”. The task list shows „N tšk.“ next to done tasks and „30 iš 50“ for each group.

## API documentation

The backend generates the OpenAPI document from the code (controllers and `ProducesResponseType` attributes).
It is available only in the Development environment and is not served in Production.

With the backend running (http://localhost:5080, from `launchSettings.json`):

- OpenAPI document: http://localhost:5080/openapi/v1.json
- Interactive page (Scalar): http://localhost:5080/scalar

Every new endpoint must declare its status codes and DTO types with `ProducesResponseType` so that the documentation stays correct.

## Tests

```
dotnet test backend/Project.slnx
cd frontend && npm test
```

Other checks: `dotnet format backend/Project.slnx --verify-no-changes --exclude backend/src/Project.Api/Migrations`, `npm run lint`, `npm run build`.

## Configuration

| Setting | Where | Purpose |
|---|---|---|
| `ConnectionStrings:Default` | user secrets or environment variable `ConnectionStrings__Default` | PostgreSQL connection |
| `Cors:AllowedOrigins` | `appsettings.json` or `Cors__AllowedOrigins__0` | Allowed browser origins; empty by default (the frontend and the API use one origin: Caddy in production, the Vite proxy in development). Add an origin only for a real need |
| `Gbif:BaseUrl` | `appsettings.json` | GBIF API address (default https://api.gbif.org/v1/) |
| `Gbif:TimeoutSeconds` | `appsettings.json` | GBIF request timeout (default 10); one limit for the searches and the Lithuanian names together |
| `Gbif:PhotoHosts` | `appsettings.json` | Allowed hosts of observation photos (default `inaturalist-open-data.s3.amazonaws.com`) |
| `Registration:InviteCode` | `Registration__InviteCode` (production: `REGISTRATION_INVITE_CODE` in `deploy/.env`) | Invitation code of the BETA registration; never commit it. Empty: the registration is open outside Production and closed in Production |
| `Registration:Open` | `Registration__Open` (production: `REGISTRATION_OPEN` in `deploy/.env`) | `true` opens the registration without the invitation code and the adult confirmation; default `false`. A value that is not a boolean stops the start of the API |
| `Lockout:MaxFailedAttempts`, `Lockout:Minutes` | `appsettings.json` | Wrong passwords before the lock (default 5, range 1–100) and the lock time (default 15 minutes, 1–1440) |
| `RateLimits:LoginPerMinute`, `RateLimits:JoinClassPerMinute`, `RateLimits:RegisterPerMinute` | `appsettings.json` | Requests per minute and client address (defaults 120, 60, 60; each 1–10000); more requests get `429` |
| `Session:AbsoluteHours`, `Session:InactivityMinutes`, `Session:SecurityStampMinutes` | `appsettings.json` | Session limits (defaults 2 hours (1–24), 15 minutes (1–1440, not longer than the absolute time), 5 minutes (1–60, shorter than half of the inactivity time)) |
| `ForwardedHeaders:KnownProxies`, `ForwardedHeaders:KnownNetworks` | `appsettings.json` or `ForwardedHeaders__KnownProxies__0` | Proxies (addresses) and networks (address with a prefix length, for example `172.18.0.0/16`) whose `X-Forwarded-For` and `X-Forwarded-Proto` are trusted; empty lists trust nothing |
| `DataProtection:KeysPath` | environment variable `DataProtection__KeysPath` | Folder of the Data Protection keys; required in Production |
| `AllowedHosts` | `appsettings.json` or `AllowedHosts` | Host names of the application (separated by `;`); in Production it must not be empty or contain `*` |
| `POSTGRES_*` | `.env` | Local database container |
| `API_URL` | environment, optional | Backend address for the frontend dev proxy |

Secrets are never committed. `.env` and `appsettings.Development.json` are ignored by Git.

A wrong value of a security setting stops the start in every environment. The Production environment does not start without a usable key folder (it is created and a test file is written and deleted) or with an unsafe `AllowedHosts`; the messages name the setting, not its value.

### Health checks and response headers

- `GET /api/health` – the application runs (`{"status":"ok"}`).
- `GET /api/health/ready` – the database answers (`200 {"status":"ready"}` or `503 {"status":"unavailable"}`, without details). It is meant for the internal network; the restriction is made by the deployment, not by the application.
- The responses of `/api` have `X-Content-Type-Options: nosniff`, `Referrer-Policy: no-referrer`, `Content-Security-Policy: default-src 'none'; frame-ancestors 'none'` and `X-Frame-Options: DENY`. The headers of the web pages (CSP, HSTS, `Referrer-Policy: strict-origin-when-cross-origin` for the map tiles) are set by the deployment.

## Continuous integration

GitHub Actions run on pull requests to `main`: backend (restore, build, test) and frontend (install, lint, test, production build).

## Credits and licences

The background image of the frontend (`frontend/src/assets/background-muted.jpg`) is a photo from Pexels (Pexels License), changed to muted colours. Map tiles and data: © OpenStreetMap contributors. Observation photos come from GBIF and are shown only with the credit that their licence needs (the creator for CC BY and CC BY-NC, the licence with a link to its text and the link to the source). The licences of the libraries delivered to the browser and of the server libraries are in `frontend/public/THIRD_PARTY_NOTICES.txt` (served at `/THIRD_PARTY_NOTICES.txt` and linked from the page `/about`). The application is a BETA version for invited adult testers; the public page `/about` presents the project and the public page `/privacy` holds the privacy and cookie information. The project has no licence file.

## Deployment

The application runs on one Ubuntu server with Docker Compose: Caddy (HTTPS, the React build, proxy of `/api`), the API, PostgreSQL and a one-off migration step. Only Caddy publishes ports (80 and 443). The files are in `deploy/`; the real settings are in `deploy/.env` on the server (template: `deploy/.env.example`, never commit the real file).

```bash
deploy/update.sh                                   # update of a running application
deploy/backup.sh daily                             # backup (daily, weekly, pre-migration)
deploy/restore.sh <dump-file> <database-name>      # restore into a separate database
deploy/check-deployment.sh https://<domain>        # check after a deployment
```

On the server Docker runs with `sudo` (the `deploy` user is not in the `docker` group), so the commands above are run through the function `sx` (`sudo` with the `rclone` configuration path and the Git setting): `sx deploy/update.sh`, `sx deploy/backup.sh daily`. The function is defined in [docs/deployment.md](docs/deployment.md) (section "Running the scripts (sudo)").

Server preparation, the first deployment, the update, the rollback, the backups, the restore test and the security checks are described in [docs/deployment.md](docs/deployment.md).
