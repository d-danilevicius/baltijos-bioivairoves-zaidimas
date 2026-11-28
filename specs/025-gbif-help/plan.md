# Implementation Plan: GBIF help (two-stage hint)

**Feature:** `specs/025-gbif-help/spec.md`
**Branch:** `025-gbif-help`
**Status:** draft
**Depends on features:** 003-access-control, 010-gbif-task-generation, 012-student-task-list, 013-observation-card, 014-task-completion, 016-points-and-unlocking

## Summary

A student presses “Pagalba” in a GBIF task and gets a hint card with a 60-second timer, then fuller GBIF information that stays until the answer is submitted or the task is left. The server builds both stages from the stored observations in one `GET /api/my/tasks/{id}/help` call; the browser runs the timer. When the tasks are created, the server also stores the Lithuanian species names (from GBIF) and an allowed photo in the copy of the observation. The observation card becomes compact and gets a collapsible block “Šaltinis ir licencija”.

## Technical Context

- **Language and version:** C# with .NET 10 (server); TypeScript (frontend).
- **Libraries:** as selected in `docs/architecture.md` (section 1). No new library. The hint is built from several sources, not mapped from one entity, so it is built in code like `ToCard`; AutoMapper is not added for it.
- **Frontend:** React with Vite, React Router and Tailwind CSS; the timer uses `Date.now()` and `setInterval`; the collapsible block uses the HTML element `details`.
- **Storage:** PostgreSQL through Entity Framework Core; the schema change is made by the migration `AddObservationHelpData` (nullable columns only). The help is not stored.
- **External API:** GBIF Occurrence API (`occurrence/search`, now also reading `speciesKey` and `media`) and the GBIF species vernacular names (`species/{speciesKey}/vernacularNames`).
- **Testing:** xUnit (unit and integration, PostgreSQL in Testcontainers, fake GBIF client), Vitest and React Testing Library with fake timers.
- **Target platform:** web application in current Chrome, Firefox, Edge and Safari; screens from 360 px width.
- **Constraints:** HTTPS only; the shared 10 second GBIF limit (NFR-020); no server timer, no new table, no change of 014 and 016 logic; photos only from the configured hosts.

## Structure and Main Components

- Server:
  - `Entities/Observation.cs` – new optional fields: `SpeciesKey`, `LithuanianName`, `PhotoUrl`, `PhotoLicense`, `PhotoSourceUrl`.
  - `Data/ApplicationDbContext.cs` – maximum lengths of the new fields.
  - `Integrations/Gbif/GbifPhoto.cs` – record `Url`, `License`, `SourceUrl`.
  - `Integrations/Gbif/GbifOccurrence.cs`, `GbifOccurrenceParser.cs` – read `speciesKey` and all still images of `media`; `PhotoPolicy.ApproveFirst` stores the first photo that satisfies all rules.
  - `Integrations/Gbif/GbifVernacularNameParser.cs` – takes the first Lithuanian (`lit`) name from the vernacular names response.
  - `Integrations/Gbif/IGbifClient.cs`, `GbifClient.cs` – new method `GetLithuanianNameAsync(speciesKey, cancellationToken)`; a failure is a `GbifUnavailableException` as in `SearchAsync`.
  - `Integrations/Gbif/GbifOptions.cs` – `PhotoHosts` (allowed https hosts); `appsettings.json` gets the host of the GBIF photos.
  - `Services/PhotoPolicy.cs` – approves a photo (https, host in `PhotoHosts`, licence CC0, CC BY or CC BY-NC) and gives the short licence text, e.g. “CC BY-NC 4.0” (VT-032).
  - `Services/SuitableOccurrence.cs`, `GbifObservationSelector.cs` – carry `SpeciesKey` and the photo; `ToObservation` stores them.
  - `Services/ILithuanianNameService.cs`, `LithuanianNameService.cs` – asks GBIF one species after another for the species named in the created tasks and sets `LithuanianName` on the observations of that species; a failure or the end of the time limit leaves the names empty and is logged.
  - `Services/GbifTaskService.cs` – one time limit for the searches and the name requests; the name step cannot fail the creation.
  - `Services/SpeciesGroupName.cs`, `GbifTaskFactory.cs` – an observation whose GBIF class has no Lithuanian group name is not used for a species group task (the name is never shown in English or Latin).
  - `Services/SeasonName.cs` – Lithuanian season names (basic and genitive form), used by `SeasonalTaskFactory` (the private dictionary there is removed) and by the hints.
  - `Services/NameMask.cs` – the hidden letters of VT-033.
  - `Services/LithuanianText.cs` – the date in Lithuanian words and the form of the word “stebėjimas” for a number.
  - `Services/TaskHintBuilder.cs` – builds both stages for the four task types (a `switch` on `ClassTask.Type`); never uses `CorrectAnswer`, `GbifClass` or a photo title.
  - `Services/ITaskHelpService.cs`, `TaskHelpService.cs`, `TaskHelpResult.cs` – finds the task with `FindTaskForStudentAsync`, loads the observation and the observation counts, calls the builder; outcomes `Found`, `Locked`, `NotFound` (the existing `StudentTaskDetailsOutcome`).
  - `DTOs/Responses/HelpResponse.cs`, `HelpPhotoResponse.cs`, `HelpLineResponse.cs` – the response.
  - `Controllers/StudentTaskController.cs` – `GET {id}/help`, translates the result to 200, 403 and 404.
  - `Services/ServiceCollectionExtensions.cs` – registers the new services.
- Frontend:
  - `types/help.ts`, `api/studentTaskApi.ts` – types and the call `getTaskHelp`.
  - `hooks/useHelpTimer.ts` – whether the card is open, the stage (first, second) and the remaining seconds of the first stage from the start time; `show` (starts the time once, then only opens the card), `close` (the time keeps counting); clears the interval on unmount. `HelpSection` is created with `key={task.id}`, so the state is not carried to another task.
  - `components/helpSection.tsx` – the button, the loading and error state, the card and the source block; keeps the loaded help while the page is open.
  - `components/hintCard.tsx` – the yellow card: the stage, the content, the remaining time, the progress bar and the close button; the photo falls back to the text when it cannot be loaded.
  - `components/sourceBlock.tsx` – the collapsed block “Šaltinis ir licencija”.
  - `components/observationCard.tsx` – compact: label, place, coordinates; dataset, licence and the GBIF link move to the source block.
  - `helpers/helpMessage.ts` – the Lithuanian texts of the help (buttons, headings, messages, alternative text of the photo).
  - `pages/StudentTaskPage.tsx` – shows `HelpSection` for a task with an observation.

## Server Request Changes

- `GET /api/my/tasks/{id}/help` – student only; 200 with both stages, 401, 403 (locked group, teacher, administrator), 404 (no such task, task of another class, task without an observation). No CSRF token is needed (GET).
- `POST /api/classes/{id}/gbif-tasks` – the response does not change; it also stores the names and photos.

## Data Model Changes

- `Observations`: new nullable columns `SpeciesKey`, `LithuanianName`, `PhotoUrl`, `PhotoLicense`, `PhotoSourceUrl`.
- New migration `AddObservationHelpData` in the same branch.

## Testing Plan

- Unit tests (`NameMask`): the first letter of each word and the other characters stay; the letters with index 1, 4, 7… are replaced; the same name gives the same result; Lithuanian letters count as one letter; a short word.
- Unit tests (`LithuanianText`, `SeasonName`): the date in words, the form of “stebėjimas” for 1, 2, 10, 11, 21.
- Unit tests (`PhotoPolicy`): an allowed host and licence is approved; http, another host, a licence with “ND” or “SA” and a missing licence are rejected.
- Unit tests (`GbifOccurrenceParser`, `GbifVernacularNameParser`, `GbifClient`): `speciesKey` and all still images are read; the first allowed photo is chosen when an earlier one is rejected; a record without media is read; the first `lit` name is taken; no Lithuanian name gives null; a server error gives `GbifUnavailableException`.
- Unit tests (`SuitableOccurrence`, `GbifTaskFactory`, `SeasonalTaskFactory`, `SpeciesGroupName`): the new fields are copied; a class without a Lithuanian group name is not used; the seasonal task keeps its options after the season names move.
- Unit tests (`LithuanianNameService`): the names are set on all observations of the species; a species without a name stays empty; a failed request and the end of the time limit do not throw and leave the names empty; at most the species of the created tasks are requested.
- Unit tests (`GbifTaskService`): the tasks are created when the name step fails; the searches and the names share one time limit; the names and the approved photo are saved.
- Unit tests (`TaskHintBuilder`): the four task types, both stages; a text hint when the name and photo are missing; a stage is never empty; the answer, the GBIF class and the photo title are not in the response; an old observation (no name, no photo) gives text hints.
- Unit tests (`TaskHelpService`): the counts for the options of a common species task and for both seasons; a locked group gives `Locked`; another class gives `NotFound`; a task without an observation gives `NotFound`.
- Integration tests: a student gets 200 for each task type; a task of a locked group gives 403; a task of another class and a teacher’s task give 404; a teacher and an administrator get 403; a visitor gets 401; the JSON has no correct answer, no GBIF class and no photo title; a protected species has no coordinates; the help makes no GBIF request; the creation of GBIF tasks stores the names and the photo.
- Frontend tests: `useHelpTimer` (fake timers: first stage, second stage that stays, close while the time keeps counting, open again, removed on unmount); `HelpSection` (the button, the first stage, the second stage, the second stage that stays, closing, the second press without a new request, the remaining time after opening again, the entered answer kept, the warning always shown, the error with “Bandyti dar kartą”, no request before the press); `HintCard` (the photo, the photo error falls back to the text, the masked name); `SourceBlock` (collapsed, opened content, the photo link); `ObservationCard` (compact); `StudentTaskPage` (no button for a teacher’s task).

## Technical Notes

- The time limit is created once in `CreateAsync`, after the class checks, and passed to the searches and to the name step. `LoadObservationsAsync` keeps checking the token of the caller (not the time limit token) to tell a timeout from a cancelled request.
- The name step runs after the tasks are made, so only the species named in the tasks (at most nine) are requested; one request after another (GBIF answered 429 to parallel requests).
- The browser timer is not a security control: the help changes no points, so the response holds both stages. The timer is calculated from the start time, so it stays correct when the tab is in the background.
- The help is independent of `AnswerForm` (no shared state), so the entered data are kept. `StudentTaskPage.retry()` is not used for the help, because it would remove the form.
- A photo comes from a public GBIF record and is loaded by the browser from the configured host. A photo can rarely show a person; there is no technical filter for it (teacher moderation is an extension of the project), the warning of FR-045 stays, and the photo is only shown inside the help card.
- The photo host is set in `Gbif:PhotoHosts`; the value is confirmed with a real GBIF record when the task is implemented. No Content-Security-Policy exists in the repository, so no `img-src` change is needed.
- The question text keeps the scientific name; the Lithuanian name is used only in the hint. The month answer validation is not changed (registered as a possible improvement).
- Documentation: `docs/requirements.md` (FR-060–FR-064, VT-031–VT-033, the wording of FR-043, NFR-021), `docs/ux.md` (E06), `docs/architecture.md` (the feature, the endpoint, the entity) and the README.

## Constitution Check

- **1. Code quality:** complies. Each class has one responsibility and stays below 200 lines (`GbifTaskService` gives the names to a separate service; the hints, the mask and the text forms are separate classes); React file names follow the naming rules.
- **2. Architecture:** complies. `StudentTaskController` only calls `ITaskHelpService`; the rules are in the services; `ApplicationDbContext` is used directly (no Repository); DTOs are used at the API boundary; the schema change has a migration.
- **3. Testing:** complies. FR-001–FR-005, FR-060–FR-064 and VT-031–VT-033 are covered by the tests in the testing plan, including the authorization tests.
- **4. Security:** complies. Role and class are checked on the server; the response has no correct answer; the coordinates of a protected species stay hidden; photos only from allowed hosts and licences; the new GBIF data are validated before they are stored; no secret is stored in Git.
- **5. Version control:** complies. The work is done in branch `025-gbif-help`, created from an updated `main`, and enters through a Pull Request.
- **6. Documentation:** complies. The specification is written before the code; README and `docs/` are updated.
- **7. AI assistance:** complies. The code is reviewed and tested by the student; the Pull Request gets a separate AI review.
- **8. Simplicity:** complies. No new library, table, server timer or background service; one endpoint and a few small classes.

**No exceptions. The plan complies with the constitution.**
