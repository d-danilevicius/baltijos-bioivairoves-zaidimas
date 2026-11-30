# Tasks: Open registration setting and confirmed privacy facts

**Specification:** `specs/028-open-registration/spec.md`
**Plan:** `specs/028-open-registration/plan.md`
**Depends on features:** 001-registration, 026-production-readiness, 027-deployment
**Tags:** `[US1]` – user story 1 (open registration by a server setting); `[US2]` – user story 2 (privacy page with confirmed facts only); no tag – setup or verification task. Paths: `Api/` = `backend/src/Project.Api/`, `Unit/` = `backend/tests/Project.UnitTests/`, `Integ/` = `backend/tests/Project.IntegrationTests/`, `FE/` = `frontend/src/`.

Do the tasks in order. Each phase depends on the previous one. Tests are written before the implementation.

## Data

- [ ] T001 Confirm that no migration and no entity change is needed – `Api/Migrations/ApplicationDbContextModelSnapshot.cs` stays unchanged

## Tests (written first)

- [ ] T002 [US1] Add the unit tests of `RegistrationGate` for `Open` (Production with `Open` and no code, `Open` with a code set and a missing or wrong code and no adult confirmation, `Open` = `false` keeps the closed and code rules, `Open` has no effect outside Production) – `Unit/Registration/RegistrationGateTests.cs`
- [ ] T003 [US1] Move the Production client helper of the invitation tests to a shared helper file and use it from `RegistrationInviteTests` – `Integ/Registration/ProductionRegistrationClient.cs`, `Integ/Registration/RegistrationInviteTests.cs`
- [ ] T004 [US1] Add the integration tests in Production: `Open` and no code gives 201 and the user exists; `Open` and a wrong code gives 201; a taken email, a short password and the role `Administrator` are still rejected; `Open` not set gives `400` `Closed`; after the restart with `Open` = `false` the existing user logs in and a new registration is rejected; the value `ture` fails the start of the host – `Integ/Registration/RegistrationOpenTests.cs`
- [ ] T005 [US2] Add the frontend tests of `/privacy`: the deletion requests within one month, the backup terms (8 and 29 days), the adults-only and no-real-pupil-data sentences, and the absence of the unconfirmed facts (controller, legal basis, retention period, Hostinger, Backblaze) – `FE/tests/PrivacyPage.test.tsx`

## Implementation (depends on: Tests)

- [ ] T006 [US1] Add the property `Open` to `RegistrationOptions` and the early return in `RegistrationGate.Check` – `Api/Services/RegistrationOptions.cs`, `Api/Services/RegistrationGate.cs`
- [ ] T007 [US1] Bind the registration options with `AddOptions().Bind().ValidateOnStart()` and add `"Open": false` – `Api/Services/ServiceCollectionExtensions.cs`, `Api/appsettings.json`
- [ ] T008 [US1] Add `Registration__Open: ${REGISTRATION_OPEN:-false}` to the `api` service and `REGISTRATION_OPEN=false` with a comment to the example file – `deploy/docker-compose.yml`, `deploy/.env.example`
- [ ] T009 [US2] Add the three confirmed paragraphs to the section “Asmens duomenys” – `FE/helpers/privacyMessage.ts`
- [ ] T010 [US1] Describe `REGISTRATION_OPEN` in `docs/deployment.md` (section 4 settings; section 13 subsection “Open registration for the BETA testers”: how to open, how to close, the check; the open privacy facts stay in “Before the public launch”) and in the README – `docs/deployment.md`, `README.md`

## Verification (depends on: Implementation)

- [ ] T011 Run `dotnet build backend/Project.slnx`, `dotnet test backend/Project.slnx`, `npm run lint`, `npm run format:check`, `npm test` and `npm run build`
- [ ] T012 Check `docker compose config` with `REGISTRATION_OPEN` not set (`false`) and set to `true`
- [ ] T013 Review `git diff` and open the Pull Request with the separate AI review evidence; the setting stays `false` until the owner opens the registration on the server
