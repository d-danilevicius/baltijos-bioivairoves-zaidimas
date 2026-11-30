# Implementation Plan: Open registration setting and confirmed privacy facts

**Feature:** `specs/028-open-registration/spec.md`
**Branch:** `028-open-registration`
**Status:** draft
**Depends on features:** 001-registration, 026-production-readiness, 027-deployment

## Summary

One new server setting `Registration:Open` (default `false`) lets the owner open the registration in Production without the invitation code and the adult confirmation, and close it again by changing the setting and recreating the `api` container. The invitation code logic stays. A wrong value of the setting stops the start of the API and never opens the registration. The page `/privacy` gets only the facts that the owner confirmed (deletion requests, backup terms, adults only, no real pupil data). The deployment files and the documentation describe the setting. No migration and no change of the registration form.

## Technical Context

- **Language and version:** C# with .NET 10 (server); TypeScript (frontend).
- **Libraries:** none added.
- **Frontend:** React with Vite; only the text of `/privacy` changes.
- **Storage:** none; no migration.
- **Testing:** xUnit (unit and integration, PostgreSQL in Testcontainers), Vitest and React Testing Library.
- **Target platform:** the existing Docker Compose deployment (feature 027).
- **Constraints:** the default stays closed in Production; the setting is a server configuration value, not a secret and not part of the frontend build; existing security, validation and audit mechanisms are not changed.

## Structure and Main Components

- Server:
  - `Services/RegistrationOptions.cs` – new property `Open` (`bool`, default `false`), with the comment that it opens the registration without the code and the adult confirmation.
  - `Services/RegistrationGate.cs` – reads `Open` in the constructor; `Check` returns `null` at the beginning when it is `true`; the rest of the method is not changed (the invitation code, the adult confirmation and the closed Production rule stay).
  - `Services/ServiceCollectionExtensions.cs` – the registration options are bound with `AddOptions<RegistrationOptions>().Bind(...).ValidateOnStart()` instead of `Configure`, so a value that is not a boolean stops the start of the API (the same pattern as the security settings of feature 026).
  - `appsettings.json` – `"Open": false` in the section `Registration`.
- Deployment:
  - `deploy/docker-compose.yml` – `Registration__Open: ${REGISTRATION_OPEN:-false}` for the `api` service.
  - `deploy/.env.example` – `REGISTRATION_OPEN=false` with a comment (what it does, `true` opens the registration, close it again after the test).
- Frontend:
  - `helpers/privacyMessage.ts` – three paragraphs added to the section “Asmens duomenys”: the deletion requests by e-mail within one month; the backup terms (8 and 29 days); the BETA is for adults and real personal data of pupils must not be used. The texts that already exist stay.
  - The registration form, `betaRegistration.ts` and `RegisterPage.tsx` are not changed.
- Documentation:
  - `docs/deployment.md` – section 13: the subsection “Open registration for the BETA testers” (how to open and close, the check, the list of the open privacy facts stays in “Before the public launch”); section 4 (settings): `REGISTRATION_OPEN`.
  - `README.md` – the registration settings paragraph.
  - `specs/027-deployment/spec.md` is not edited; this feature extends FR-026 and says so in its own spec.

## Server Request Changes

- None. `POST /api/auth/register` has the same request and answers. With `Registration:Open` = `true` the answer for a valid request is 201 without the code; otherwise the answers of feature 027 (`400` `inviteCode: Closed` or `Invalid`, `adultConfirmed: Required`).

## Data Model Changes

- None. No migration.

## Testing Plan

- Unit tests (`RegistrationGate`): in Production with `Open` = `true` and no code the registration is allowed; with `Open` = `true` and a code set, a request without or with a wrong code and without the adult confirmation is allowed; in Production with `Open` = `false` and no code the registration is closed (existing test); with `Open` = `false` and the code set the code and the adult confirmation are still needed (existing tests); outside Production without a code the registration is open with and without `Open`, and with a code set `Open` = `true` makes the code unnecessary.
- Integration tests (`Registration/RegistrationOpenTests.cs`, Production host): `Open` = `true` and no code gives 201 and the user exists; `Open` = `true` and a wrong code gives 201; with `Open` = `true` a taken email, a short password and the role `Administrator` are rejected as before (409 or 400 with the field errors); `Open` not set gives `400` `Closed`; after the host is restarted with `Open` = `false` the existing user logs in and a new registration is rejected; the value `ture` makes the host fail to start. The helper that builds the Production client is moved from `RegistrationInviteTests.cs` to a shared helper file so both test classes use it (DRY); the invitation tests do not change.
- Frontend tests (`PrivacyPage.test.tsx`): the page states the deletion requests within one month, the backup terms “8 dienas” and “29 dienas”, the adults-only sentence and the no-real-pupil-data sentence; the page does not contain the words of the unconfirmed facts (“valdytoj”, “teisinis pagrindas”, “saugojimo laikotarpis”, “Hostinger”, “Backblaze”); the existing tests stay.
- Manual check on the deployed site (SC-002): the instructor registers a teacher and a student, logs in, creates a class, creates GBIF tasks, joins as a student, completes a task and sees the points.

## Technical Notes

- The setting is read when the API starts; changing `REGISTRATION_OPEN` needs `docker compose up -d --force-recreate api` (the `update.sh` already recreates `api`).
- `Open` wins over the invitation code, so the owner does not need to clear `REGISTRATION_INVITE_CODE` to open the registration; the code stays in the server configuration for later.
- Because the adult confirmation is not asked while the registration is open, the page `/privacy` and the BETA notice carry the statement that the BETA is for adults and that real personal data of pupils must not be used.
- The open registration is protected by the existing request limit, the CSRF check, the lockout and the log of feature 026; nothing of them is changed.
- The facts that are not confirmed (the controller, the legal basis, the retention period, the hosting provider and its country, the recipients and the transfers outside the EEA) are not put on the page; they stay in the list “Before the public launch” of `docs/deployment.md`.

## Constitution Check

- **1. Code quality:** complies. One property, one early return and one binding change; no class is near 200 lines; names describe the responsibility.
- **2. Architecture:** complies. The rule is in `RegistrationGate` (the service layer); the controller does not change; no Repository; no DTO or migration change.
- **3. Testing:** complies. The unit tests cover the gate, the integration tests cover the endpoint in Production including the failed and closed cases, the frontend test covers the page text; no protected operation is added.
- **4. Security:** complies. The default is closed; a wrong value never opens the registration; the validation, the limits, the CSRF check and the audit are not changed; no secret is added to Git.
- **5. Version control:** complies. The work is done in branch `028-open-registration`, created from an updated `main`, and enters through a Pull Request.
- **6. Documentation:** complies. The specification is written before the code; README, `docs/deployment.md` and `.env.example` are updated in the same branch.
- **7. AI assistance:** complies. The code is reviewed and tested by the student; the Pull Request gets a separate AI review.
- **8. Simplicity:** complies. One setting and one condition; no new library, table or screen.

**No exceptions. The plan complies with the constitution.**
