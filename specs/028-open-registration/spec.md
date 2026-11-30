# Feature Specification: Open registration setting and confirmed privacy facts

**Feature folder:** `specs/028-open-registration`
**Status:** draft
**Related project requirements:** FR-001, FR-002, FR-003, FR-004; VT-001, VT-002, VT-003, VT-004; NFR-001, NFR-023, NFR-024
**Related features:** 001-registration, 026-production-readiness, 027-deployment (FR-026, FR-027, FR-034)
**Related screens:** Registration form, `/privacy` (`docs/ux.md`)

**Why this feature is needed:** “I want that a person who is invited to test the BETA can register, log in and use all implemented functions of the application on the internet without an invitation code, and I want to close the registration again when I decide so.” (user story 1). The privacy page must state only the facts that the owner confirmed (user story 2).

## User Scenarios and Acceptance Scenarios

### User Story 1 – Open registration by a server setting (Priority: P1)

**User story:** As the owner, I want to open the registration in Production with one server setting, so that an invited tester (for example the instructor) registers by himself and uses the application, and so that I can close the registration again without changing the code.

**Independent verification:** With `Registration:Open` set to `true` the registration in Production works as in the development environment; with the setting not set or `false` it is rejected as before.

**Acceptance scenarios:**

1. **Open registration:** **Given** the Production environment and `Registration:Open` is `true`, **when** a visitor registers with a valid email address, user name, password and role (student or teacher) and without an invitation code and without the adult confirmation, **then** the account is created and the response is the same as in the development environment (201).
2. **Closed by default:** **Given** the Production environment, `Registration:Open` is not set (or is `false`) and there is no invitation code, **when** anybody registers, **then** the registration is rejected with the error `inviteCode: Closed`, as before.
3. **Invitation code kept:** **Given** `Registration:Open` is not `true` and the invitation code is set, **when** a person registers, **then** the rules of feature 027 apply (the correct code and the adult confirmation are needed; a wrong or missing code is rejected).
4. **Open setting wins:** **Given** `Registration:Open` is `true` and the invitation code is also set, **when** a person registers without the code or with a wrong code, **then** the account is created; the code and the adult confirmation are not checked.
5. **Closing again:** **Given** the registration was open, **when** the setting is changed to `false` (or removed) and the API is restarted, **then** a new registration is rejected again, the accounts that were created stay, and their owners can log in.
6. **Other rules unchanged:** **Given** `Registration:Open` is `true`, **when** the email address or the user name is taken, the password is shorter than 8 or longer than 128 characters, or the role is not student or teacher, **then** the registration is rejected with the same errors as before; the request limit, the CSRF check, the log of the registration and the lockout rules are not changed.
7. **Other environments:** **Given** an environment that is not Production and no invitation code is set, **then** the registration is open as before, with or without the setting; **given** a code is set, **then** `Registration:Open` = `true` makes the code unnecessary, as in Production (FR-002).
8. **Registration form:** **Given** the registration form, **when** the registration is open, **then** the form has no invitation code field and no adult confirmation (they stay hidden by `showBetaRegistrationFields`), and the person can register and log in.
9. **Deployment setting:** **Given** `deploy/.env.example` and the Compose file, **then** they have `REGISTRATION_OPEN` (empty or `false` by default), and `docs/deployment.md` and the README explain how to open and close the registration.

### User Story 2 – Privacy page with confirmed facts only (Priority: P1)

**User story:** As a visitor, I want to read on `/privacy` how to ask for my data to be deleted, so that I know my rights, and I do not want unconfirmed legal statements.

**Independent verification:** `/privacy` shows the confirmed facts of this feature and none of the unconfirmed ones.

**Acceptance scenarios:**

1. **Confirmed facts:** **Given** `/privacy`, **then** the page states: a request to delete data is sent to the contact e-mail and is handled within one month; the data deleted from the application can stay in the encrypted backups until these backups are removed. The page does not state the backup terms. The contact e-mail is the one that already exists in the page.
2. **Unconfirmed facts not stated:** **Given** `/privacy`, **then** it does not state the data controller, the legal basis, the retention period, the hosting provider and its country, the recipients and the transfers outside the EEA.
3. **List of open facts:** **Given** `docs/deployment.md`, **then** the list “Before the public launch” keeps these unconfirmed facts as open items, and tells that the registration is open for the BETA testers while they are open.
4. **Page unchanged otherwise:** **Given** `/privacy`, **then** the sections “Asmens duomenys” and “Slapukai” and the rest of their text stay as they are.

## Edge Cases

- The value of `Registration:Open` is not `true` or `false` (a typing error): the server MUST NOT open the registration; it stops at start like other invalid security settings, so the owner sees the error (a closed registration is never opened by a wrong value).
- The setting is read when the API starts: after changing it the `api` container is recreated; the running API does not change by itself.
- The invitation code and `Registration:Open` are both set: the open setting wins (scenario 4); the code is not needed.
- A request that contains an invitation code or `adultConfirmed` while the registration is open is accepted; the values are ignored and not stored.
- The registration is open and many requests come from one address: the existing request limit (026) answers 429.
- The deleted data in the backups: `backup.sh` removes the old files of the kind of the running backup only (a weekly copy stays until the next weekly backup, a pre-migration copy until the next pre-migration backup), so the real terms are longer than the documented 8 and 29 days; the page does not state any term (`docs/deployment.md`, section 8).

## Requirements

### Functional Requirements

- **FR-001:** The server MUST have the setting `Registration:Open` (environment variable `Registration__Open`, Compose variable `REGISTRATION_OPEN`); the default value is `false`.
- **FR-002:** When `Registration:Open` is `true`, the registration MUST NOT need the invitation code or the adult confirmation, in any environment; the other checks of the registration do not change.
- **FR-003:** When `Registration:Open` is not `true`, the registration MUST behave as in feature 027 (closed in Production without a code; the code and the adult confirmation when the code is set; open in the other environments).
- **FR-004:** A value of `Registration:Open` that is not a valid boolean MUST NOT open the registration and MUST stop the start of the API with a clear error.
- **FR-005:** The invitation code logic of feature 027 MUST stay in the code and keep working; it is not removed.
- **FR-006:** The frontend MUST NOT change the registration form (the hidden fields stay hidden); no new field is added.
- **FR-007:** `/privacy` MUST state only the confirmed facts of user story 2 and MUST NOT state the unconfirmed ones.
- **FR-008:** `deploy/.env.example`, the Compose file, `docs/deployment.md` and the README MUST describe `REGISTRATION_OPEN`, how to open and close the registration, and that the open registration needs the privacy facts of the list “Before the public launch” to be known to the owner.

### Key Entities

- **Registration setting:** `Registration:Open` (boolean, server configuration). No entity and no migration.

### Validation Rules

- **VT-001–VT-004:** unchanged (unique email, unique user name, password 8–128 characters, only the student or teacher role at registration).

## Success Criteria

- **SC-001:** Scenarios 1–7 of user story 1 are verified by backend unit tests of the registration gate and by integration tests of the registration endpoint in Production.
- **SC-002:** Scenario 8 is verified by the existing frontend registration tests (the form without the hidden fields) and by an end-to-end check on the deployed site: the instructor registers, logs in, and uses the implemented functions.
- **SC-003:** Scenarios 1–4 of user story 2 are verified by the frontend test of `/privacy` and by a review of `docs/deployment.md`.

## Clarifications

- Q: Why a setting and not a code change? → A: The owner decided: Production registration must work as in the local environment, and it must be possible to close it again by the configuration only; the default stays closed.
- Q: Are the invitation code and the adult confirmation removed? → A: No. The existing invitation function stays for the future; the fields stay hidden; automatic sending of codes is not implemented.
- Q: Who is the data controller? → A: The project author, unless the rules of the college say otherwise. This is not confirmed yet, so `/privacy` does not state it.
- Q: What is the legal basis? → A: Not decided; it will be agreed according to the real data processing. Not stated.
- Q: What is the retention period? → A: “Until the account is deleted or the BETA ends” is only a proposal. Not stated.
- Q: How are deletion requests handled? → A: By e-mail, within one month, taking the backups into account. The text of the page is made from this answer.
- Q: Where are the hosting and the backups? → A: The VPS provider is Hostinger (the country is to be checked); the backups are in Backblaze B2, US East. Not stated on the page until the owner confirms them.
- Q: Is the BETA for adults stated on `/privacy`? → A: No. The owner decided that nothing about adults is added by this feature; the existing adult confirmation of feature 027 stays in the code and is only skipped while the registration is open.
- Q: Which backup terms are stated? → A: None. The AI review of the Pull Request showed that `backup.sh` prunes only the running kind, so the documented 8 and 29 days are not guaranteed for the weekly and pre-migration copies; the page says only that the data can stay in the encrypted backups until they are removed.

No unresolved clarification markers remain, except the unconfirmed privacy facts above that are listed in `docs/deployment.md` and are not published.

## Assumptions

- The assumptions and constraints of `docs/requirements.md` (section 11) apply.
- The testers (including the instructor) do not enter real personal data of pupils (the BETA notice, 027).
- Production runs behind the Caddy proxy with HTTPS, the request limits and the lockout of feature 026.

## Dependencies

- Features: 001-registration (registration request and service), 026-production-readiness (limits, lockout, validation of settings), 027-deployment (registration gate, deployment files, privacy page).

## Scope Boundaries

**In scope:**
- The setting `Registration:Open` and its use in the registration gate, tests, deployment files and documentation.
- The confirmed facts on `/privacy` and the update of the list “Before the public launch”.

**Out of scope:**
- Removing the invitation code, sending invitations or codes, showing the hidden form fields, any new field of the registration form.
- The data controller, the legal basis, the retention period, the hosting provider, the recipients and the transfers outside the EEA on `/privacy` (not confirmed).
- Account blocking and deletion and the administrator screen (021, 022; postponed).
- Migrations (none).
