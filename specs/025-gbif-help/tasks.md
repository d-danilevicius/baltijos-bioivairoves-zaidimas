# Tasks: GBIF help (two-stage hint)

**Specification:** `specs/025-gbif-help/spec.md`
**Plan:** `specs/025-gbif-help/plan.md`
**Depends on features:** 003-access-control, 010-gbif-task-generation, 012-student-task-list, 013-observation-card, 014-task-completion, 016-points-and-unlocking
**Tags:** `[US1]` = User Story 1 (two-stage help card); `[US2]` = User Story 2 (help for the four task types); `[US3]` = User Story 3 (Lithuanian names and the rebus); `[US4]` = User Story 4 (photos and the source block); no tag = setup or verification task.

Do the tasks in order. Each phase depends on the previous one. Tests are written before the implementation.

## Data

- [x] T001 Add the optional fields `SpeciesKey`, `LithuanianName`, `PhotoUrl`, `PhotoLicense`, `PhotoSourceUrl` to `Observation` and their maximum lengths to `ApplicationDbContext` – `backend/src/Project.Api/Entities/Observation.cs`, `backend/src/Project.Api/Data/ApplicationDbContext.cs`
- [x] T002 Create the migration `AddObservationHelpData` – `backend/src/Project.Api/Migrations/`
- [x] T003 Add `PhotoHosts` to `GbifOptions` and `appsettings.json`; confirm the photo host with a real GBIF record – `backend/src/Project.Api/Integrations/Gbif/GbifOptions.cs`, `backend/src/Project.Api/appsettings.json`

## Tests (written first) (depends on: Data)

- [x] T004 [US3] Unit tests of the hidden letters (VT-033) – `backend/tests/Project.UnitTests/Help/NameMaskTests.cs`
- [x] T005 [US2] Unit tests of the Lithuanian date and the form of “stebėjimas”, and of the season names – `backend/tests/Project.UnitTests/Help/LithuanianTextTests.cs`, `backend/tests/Project.UnitTests/Gbif/SeasonNameTests.cs`
- [x] T006 [US4] Unit tests of the photo policy (VT-032) – `backend/tests/Project.UnitTests/Help/PhotoPolicyTests.cs`
- [x] T007 [US3] [US4] Unit tests of reading `speciesKey`, the photo and the vernacular names, and of the new client method – `backend/tests/Project.UnitTests/Gbif/GbifOccurrenceParserTests.cs`, `GbifVernacularNameParserTests.cs`, `GbifClientTests.cs`
- [x] T008 [US3] [US4] Unit tests of `SuitableOccurrence`, `GbifTaskFactory` (a group without a Lithuanian name is not used), `SeasonalTaskFactory` and `SpeciesGroupName` – `backend/tests/Project.UnitTests/Gbif/`
- [x] T009 [US3] Unit tests of `LithuanianNameService`: names set, no name, failure and time limit do not throw – `backend/tests/Project.UnitTests/Gbif/LithuanianNameServiceTests.cs`
- [x] T010 [US3] [US4] Unit tests of `GbifTaskService`: the tasks are created when the name step fails, one shared time limit, the names and the photo are saved – `backend/tests/Project.UnitTests/Gbif/GbifTaskServiceTests.cs`, `FakeGbifClient.cs`
- [x] T011 [US2] Unit tests of `TaskHintBuilder`: four task types, both stages, text fallback, no answer, no GBIF class, no photo title, old observation – `backend/tests/Project.UnitTests/Help/TaskHintBuilderTests.cs`
- [x] T012 [US1] [US2] Unit tests of `TaskHelpService`: counts, locked group, another class, task without an observation – `backend/tests/Project.UnitTests/Help/TaskHelpServiceTests.cs`
- [x] T013 [US1] [US2] Integration tests of `GET /api/my/tasks/{id}/help`: 200 for each task type, 403 locked, 404 other class and teacher’s task, 403 teacher and administrator, 401 visitor, no answer or GBIF class in the JSON, protected species without coordinates, no GBIF request – `backend/tests/Project.IntegrationTests/Help/HelpEndpointTests.cs`
- [x] T014 [US3] [US4] Integration test: the creation of GBIF tasks stores the names and the photo – `backend/tests/Project.IntegrationTests/Gbif/`
- [x] T015 [US1] Frontend tests of `useHelpTimer` with fake timers – `frontend/src/tests/useHelpTimer.test.ts`
- [x] T016 [US1] [US2] Frontend tests of `HelpSection` and `HintCard`: button, first and second stage, the second stage that stays, close, second press without a new request, remaining time after opening again, entered answer kept, warning always shown, error with retry, no request before the press, photo error – `frontend/src/tests/HelpSection.test.tsx`, `HintCard.test.tsx`
- [x] T017 [US4] Frontend tests of `SourceBlock` and the compact `ObservationCard` – `frontend/src/tests/SourceBlock.test.tsx`, `frontend/src/tests/ObservationCard.test.tsx`
- [x] T018 [US1] Frontend test: no help button in a teacher’s task – `frontend/src/tests/StudentTaskPage.test.tsx`

## Implementation (depends on: Tests)

- [x] T019 [US3] [US4] Add `GbifPhoto`, read `speciesKey` and the photo in the parser, add `GbifVernacularNameParser` and the method `GetLithuanianNameAsync` – `backend/src/Project.Api/Integrations/Gbif/`
- [x] T020 [US4] Add `PhotoPolicy` – `backend/src/Project.Api/Services/PhotoPolicy.cs`
- [x] T021 [US3] [US4] Carry `SpeciesKey` and the photo through `SuitableOccurrence` and `GbifObservationSelector` and store them in `ToObservation` – `backend/src/Project.Api/Services/`
- [x] T022 [US3] Add `SeasonName` and use it in `SeasonalTaskFactory`; use only groups with a Lithuanian name in `GbifTaskFactory` – `backend/src/Project.Api/Services/`
- [x] T023 [US3] Add `NameMask`, `ILithuanianNameService` and `LithuanianNameService` – `backend/src/Project.Api/Services/`
- [x] T024 [US3] Use one time limit for the searches and the names in `GbifTaskService` and call the name service – `backend/src/Project.Api/Services/GbifTaskService.cs`
- [x] T025 [US2] Add `LithuanianText` and `TaskHintBuilder` – `backend/src/Project.Api/Services/`
- [x] T026 [US1] [US2] Add the response DTOs, `TaskHelpResult`, `ITaskHelpService`, `TaskHelpService`, the endpoint `GET {id}/help` and register the services – `backend/src/Project.Api/DTOs/Responses/`, `Services/`, `Controllers/StudentTaskController.cs`
- [x] T027 [US1] Add the types, the API call and the texts of the help – `frontend/src/types/help.ts`, `frontend/src/api/studentTaskApi.ts`, `frontend/src/helpers/helpMessage.ts`
- [x] T028 [US1] Create the hook `useHelpTimer` – `frontend/src/hooks/useHelpTimer.ts`
- [x] T029 [US1] [US2] [US4] Create `HelpSection`, `HintCard` and `SourceBlock` – `frontend/src/components/`
- [x] T030 [US4] Make `ObservationCard` compact and show `HelpSection` in `StudentTaskPage` – `frontend/src/components/observationCard.tsx`, `frontend/src/pages/StudentTaskPage.tsx`

## Verification (depends on: Implementation)

- [x] T031 Run `dotnet build backend/Project.slnx`, `dotnet test backend/Project.slnx`, `dotnet format` check, `npm run lint`, `npm run format:check` (only on the changed files), `npm test` and `npm run build`
- [x] T032 Update `docs/requirements.md` (FR-060–FR-064, VT-031–VT-033, the wording of FR-043, NFR-021), `docs/ux.md` (E06), `docs/architecture.md` (the feature, the endpoint, the entity), README (the endpoint, the migration, `Gbif:PhotoHosts`) and check the OpenAPI document
- [ ] T033 Open E06 in the browser for the four task types (the first and the second stage, the end of the help, closing, the second press, the entered answer kept, the photo and the text hint, the source block) and take the screenshots
- [ ] T034 Review `git diff` and open the Pull Request with screenshots and the separate AI review evidence
