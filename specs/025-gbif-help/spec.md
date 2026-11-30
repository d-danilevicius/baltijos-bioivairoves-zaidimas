# Feature Specification: GBIF help (two-stage hint)

**Feature folder:** `specs/025-gbif-help`
**Status:** draft
**Related project requirements:** FR-043, FR-045, FR-046, FR-047; NFR-020, NFR-021, NFR-028; VT-011, VT-013, VT-020; new FR-060–FR-064, VT-031–VT-033 (added to `docs/requirements.md` by this feature)
**Related screens:** E06 Task (`docs/ux.md`); E07 is not changed

**Why this feature is needed:** “I want a hint in a GBIF task so that I can find the answer myself, without browsing an external site.” (user story 1). The observation card shows only the source data and a link to GBIF; the student cannot solve a task without leaving the game. This feature adds a help card with two stages, Lithuanian species names with hidden letters (a rebus), photos and a collapsible source block. It does not change the points (016) or the submission (014).

## User Scenarios and Acceptance Scenarios

### User Story 1 – Two-stage help card (Priority: P1)

**User story:** As a student, I want to press “Pagalba” and get a hint, then a fuller piece of GBIF information, so that I can find the answer myself.

**Independent verification:** In a GBIF task the button “Pagalba” shows a hint with a 60-second timer, then the fuller information; the fuller information stays available until the answer is submitted or the task is left, and the task stays open.

**Acceptance scenarios:**

1. **Button:** **Given** a student and an unlocked GBIF task of the student’s class, **when** the task screen (E06) opens, **then** it shows the button “Pagalba” with a light bulb icon; no help card is shown, no timer runs and no help data are requested.
2. **First stage:** **Given** the task screen, **when** the student presses “Pagalba”, **then** the client requests the help once, and a soft yellow card (not a modal window) is shown with the light bulb, the heading “Užuomina”, the first-stage content, the remaining time and a decreasing progress bar of 60 seconds, and a close button; the timer is started only by the first press; the student can read it and fill in the answer at the same time.
3. **Second stage:** **Given** the first stage, **when** 60 seconds pass, **then** the card (if it is open) shows the second stage (fuller GBIF information) with the label “Paskutinė užuomina”; there is no second timer and no progress bar in the second stage.
4. **Second stage stays:** **Given** the second stage, **then** the card does not disappear by itself and stays available until the answer is submitted or the task is left; the task stays active, nothing is submitted, no points are given and the correct answer is not shown; the student can still submit the answer and the evidence by the rules of features 014 and 016. The help does not limit the time of the task and does not change the points.
5. **Closing:** **Given** the help card, **when** the student presses the close button, **then** the card disappears and the timer keeps counting.
6. **Repeated help:** **Given** a closed help card, **when** the student presses “Pagalba” again, **then** the card is shown again without a new request, without a new GBIF search and without restarting the timer: it shows the remaining time of the first stage or, if 60 seconds have passed, the second stage. The student can close and open the card any number of times.
7. **Entered data:** **Given** a typed answer, a chosen option or typed evidence, **when** the help changes the stage, is closed or opened again, **then** the entered data are not cleared.
8. **Points:** **Given** a student who used the help, **when** the student submits a correct answer, **then** the points are the same as without help (016).
9. **Warning:** **Given** any state of the help (not started, first stage, second stage, hidden, failed), **then** the warning „Stebėkite gamtą iš atstumo, nerinkite ir netrikdykite organizmų, nefotografuokite žmonių.“ is shown with its yellow vertical line, outside the help card, with unchanged text (FR-045).
10. **Leaving the task:** **Given** a running help, **when** the student opens another task or leaves the screen, **then** the card and the timer are removed; **when** the page is reloaded, **then** the card is closed.
11. **Teacher’s task:** **Given** a teacher’s task (no observation), **when** the student opens it, **then** the button “Pagalba” is not shown.
12. **Failure:** **Given** the help request fails, **when** the student presses “Pagalba”, **then** „Nepavyko gauti užuominos. Bandykite dar kartą.“ with the button “Bandyti dar kartą” is shown, no timer starts and the answer form works as before (NFR-028).
13. **Access:** **Given** the help endpoint, **when** it is called for a task of a locked group, **then** the server returns 403; **for** a task that does not exist, belongs to another class or has no observation, **then** 404; **by** a teacher or an administrator, **then** 403; **by** a visitor, **then** 401.

### User Story 2 – Help for the four GBIF task types (Priority: P1)

**User story:** As a student, I want a hint that fits my question so that it helps and does not simply give the answer.

**Independent verification:** For each of the four task types the first stage and the second stage show the content of the table below.

| Task type | First stage (60 s) | Second stage (60 s) |
|---|---|---|
| Species group | Photo of the observation and/or the Lithuanian species name with hidden letters; if neither exists – a text hint | Full Lithuanian name (if known), family, place |
| Observation question (month) | „Stebėjimas atliktas vasarą.“ (only the season); the photo and/or the Lithuanian species name with hidden letters, if they exist | The observation date, e.g. „2026 m. liepos 24 d.“ |
| Common species | „Suskaičiuok, kiek kartų pasikartoja kiekviena rūšis.“ (no photo and no name, because the observation of this task is of the correct species) | For each answer option: the number of stored observations of the class and season |
| Seasonal comparison | „Palygink, kiek kartų ši rūšis pastebėta kiekvieną sezoną.“; the photo and/or the Lithuanian species name with hidden letters, if they exist | For both seasons: the number of stored observations, as plain text, e.g. „Vasara: 7 stebėjimai.“ |

**Acceptance scenarios:**

1. **Species group with data:** **Given** a species group task whose observation has a photo and a Lithuanian name, **when** the first stage is shown, **then** the photo and the name with hidden letters are shown; **when** only one of them exists, **then** only that one; **when** neither exists, **then** the text „Pagalvok, ar ši rūšis skraido, auga, šliaužia ar plaukioja, ir kokiai grupei tokie organizmai priklauso.“; the second stage shows the full Lithuanian name (if any), „Šeima“ and „Vieta“.
2. **Month:** **Given** an observation question, **when** the first stage is shown, **then** the text names only the season, e.g. „Stebėjimas atliktas vasarą.“, and does not show the month or its position in the season; the second stage shows the date of the observation in Lithuanian words. **Given** the observation has a photo or a Lithuanian name, **then** the first stage also shows them as in the species group task (the species is named in the question, so they are not the answer).
3. **Common species:** **Given** a common species task, **then** the first stage has only the text hint (the photo and the name would be the answer); **when** the second stage is shown, **then** each answer option is listed with its number of observations in the stored copy of the class (the season of the class).
4. **Seasonal comparison:** **Given** a seasonal comparison task, **when** the first stage is shown, **then** the photo and the name with hidden letters are shown if they exist; **when** the second stage is shown, **then** the numbers of the observations of the species in the chosen and in the opposite season are shown as plain text.
5. **Data source:** **Given** any help, **then** it is made from the stored observations (NFR-021); the server makes no GBIF search when the help is requested.
6. **Protected species:** **Given** an observation of a protected species (VT-020), **then** the help never contains its coordinates (FR-046).
7. **No answer leak:** **Given** any help response, **then** it does not contain the correct answer of the task as text (the second stage gives the data from which the student finds it: the date, the numbers of observations), the GBIF class of the observation (it is the answer of a species group task), nor the title or description of a photo.
8. **Earlier tasks:** **Given** a task created before this feature (no photo and no Lithuanian name stored), **when** the student presses “Pagalba”, **then** the text hint of its type is shown and nothing fails.

### User Story 3 – Lithuanian names and the rebus (Priority: P1)

**User story:** As a student, I want the help in Lithuanian, with the Lithuanian name of the species as a puzzle, so that I understand it and enjoy it.

**Independent verification:** After creating tasks from GBIF the used species have Lithuanian names where GBIF has them; the hint shows them with hidden letters, e.g. „D_dž_oj_ b_jor_“.

**Acceptance scenarios:**

1. **Name request:** **Given** a teacher creates the GBIF tasks (feature 010), **when** the tasks are made, **then** the server asks GBIF once for each different species that is named in a task question, takes the Lithuanian vernacular name (language code „lit“) and stores it in the copy of the observations of that species.
2. **No invented names:** **Given** GBIF has no Lithuanian name for a species, **then** none is stored and none is invented; the text hint is used.
3. **Failure does not stop the tasks:** **Given** a name request fails or the time limit ends, **then** the tasks are still created without the names; GBIF failures of the observation search keep the behaviour of NFR-020.
4. **Shared time limit:** **Given** all GBIF requests of one task creation, **then** they share the one limit of 10 seconds (NFR-020); the name requests use only the time that is left.
5. **Hidden letters:** **Given** a Lithuanian name, **then** the first letter of every word stays, the spaces and other characters stay, and the letters at positions 2, 5, 8… of each word (the letters with index 1, 4, 7…) are replaced by „_“; the same name always gives the same result (VT-033).
6. **Lithuanian content:** **Given** a student screen of a GBIF task, **then** the question, the answer options, the hints, the buttons, the messages, the seasons, the months and the labels of the GBIF fields are in Lithuanian; the scientific names and the source data (dataset name, licence) stay in their original form where it is needed for accuracy and traceability.
7. **Species groups:** **Given** the groups offered as answer options of a species group task, **then** each has a Lithuanian name; a GBIF class that has no Lithuanian name in the list is not used as an option or an answer.

### User Story 4 – Photos and the source block (Priority: P1)

**User story:** As a student, I want to see the photo of the observation when it exists, and to find the source and the licence in one place.

**Independent verification:** A photo from an allowed source and licence is shown with its caption; the block „Šaltinis ir licencija“ is collapsed and holds the GBIF link.

**Acceptance scenarios:**

1. **Photo storage:** **Given** the GBIF response of an observation has a still image, **when** the tasks are created, **then** the first image whose licence is allowed (VT-032) and whose address is https from an allowed host and whose source page link is https (and, for CC BY and CC BY-NC, that has a creator) is stored in the copy of the observation (the address, the licence, the link to the source page, the creator and the rights holder); otherwise no photo is stored. *Changed in feature 027 (FR-028).*
2. **Photo display:** **Given** a stored photo, **when** the help card is open (in the first and in the second stage), **then** the picture has a neutral description (without the species name) and a caption with the dataset name, the creator, the rights holder (when it exists, with its own label), the licence as a link to its text and the link to the source page. *Changed in feature 027 (FR-028).*
3. **Photo error:** **Given** the photo cannot be loaded, **then** it is replaced by the text hint of the task and the student sees no broken picture.
4. **Source block:** **Given** the task screen, **then** the block „Šaltinis ir licencija“ is collapsed by default and, when opened, shows the dataset name, the licence and the link to the GBIF record (FR-043) and the link to the source page of the photo; the observation card above is compact and shows the label „Patvirtintas GBIF stebėjimas“, the place and (when not hidden) the coordinates.
5. **Photo metadata:** **Given** a photo, **then** the student is not shown the time, the camera data or the title of the image. The creator and the rights holder are shown because the licence needs them. *Changed in feature 027 (FR-028).*

## Edge Cases

- A hint is requested twice: the answer is the same both times (the data are stored and do not change).
- The first or the second stage has no content for a task (e.g. no stored observations of the opposite season): the text hint of the task type is shown; the stage is never empty.
- The browser tab is in the background: the remaining time is calculated from the time when the help started, not from the number of timer ticks.
- A species name has several Lithuanian names in GBIF: the first one of the preferred source is used; all letters (also Lithuanian ones) are counted as one letter each.
- A Lithuanian name has one word of one or two letters: the first letter stays; the rule of VT-033 is applied to the rest.
- The student is at the second stage and presses the close button: the card disappears, the timer is not stopped; „Pagalba“ shows the card again in the second stage.
- Tasks created before this feature keep their answer options (they are not changed); only new tasks use the Lithuanian group names.
- When the session has expired, the help request returns 401 and the screen opens the login page (NFR-004).
- The photo host, the licence or the source page link (not https or missing) of an observation is not allowed: the observation is still used for tasks and has no photo.

## Requirements

### Functional Requirements

- **FR-060:** The system MUST show the button “Pagalba” in every GBIF task; pressing it MUST show a help card with a first stage with a timer of 60 seconds and then the second stage, which stays available until the answer is submitted or the task is left (VT-031).
- **FR-061:** The help MUST be made from the stored observations of the class, MUST NOT start a new GBIF search, MUST NOT change the points (VT-016) and MUST NOT contain the correct answer as text (the second stage gives the data from which the student finds it).
- **FR-062:** All student-facing content of a GBIF task (questions, answer options, species names where they are known, hints, seasons, months, buttons, messages, field labels) MUST be in Lithuanian; a Lithuanian species name MUST come from GBIF and MUST NOT be invented.
- **FR-063:** The system MUST show a photo of an observation only if its licence and address are allowed (VT-032) and MUST show the licence (with a link to its text), the creator and the source of the photo. *Changed in feature 027.*
- **FR-064:** The system MUST show the dataset name, the licence and the link to the GBIF record in a collapsible block „Šaltinis ir licencija“ of the observation card (changes the wording of FR-043).
- **FR-001:** The server MUST provide `GET /api/my/tasks/{id}/help` for a student; the response contains the content of both stages.
- **FR-002:** Only a student can call the endpoint, with the same access check as opening the task: a task of a locked group returns 403, a task of another class, a non-existent task and a task without an observation return 404; a teacher and an administrator get 403, a visitor 401.
- **FR-003:** The server MUST take the content of the help only from the stored observations and tasks and MUST NOT contain the correct answer as text, the GBIF class, the coordinates of a protected species and the title or description of a photo.
- **FR-004:** When GBIF tasks are created, the server MUST request the Lithuanian name of each different species named in a task question and the photo data from the already received observations; a failure of these extra data MUST NOT stop the creation of the tasks (NFR-020).
- **FR-005:** The server MUST store the Lithuanian name and the photo data (the address, the licence, the source link) in the copy of the observation (NFR-021).

### Key Entities

- **Observation (changed):** adds the GBIF species key (optional), the Lithuanian name of the species (optional), the address of the photo (optional), its licence (optional) and the link to its source page (optional).
- **Help (response, not stored):** the first-stage content (text, name with hidden letters, photo) and the second-stage content (lines of label and value).

### Validation Rules

- **VT-031:** The first stage of the help lasts 60 seconds; after it the second stage is shown and stays. The time starts once, when the student presses “Pagalba” for the first time, and keeps counting while the card is closed; the card can be closed and opened any number of times. The state of the help is not carried to another task.
- **VT-032:** A photo is used only if its address is https from an allowed host, its licence is CC0, CC BY or CC BY-NC and it has a link to its source page that starts with https. For CC BY and CC BY-NC the creator is required; the creator and the rights holder are stored and shown as two separate values (up to 200 characters each). *Changed in feature 027.*
- **VT-033:** Hidden letters: the first letter of each word and all other characters stay; the letters with index 1, 4, 7… of a word are replaced by „_“; the result is always the same for the same name.

## Success Criteria

- **SC-001:** Requirements FR-001–FR-005, FR-061–FR-063 and VT-032, VT-033 are verified by backend unit and integration tests (a hint for each of the four task types, hidden letters, no name and no photo, access rules, no answer or coordinates in the response, GBIF time limit with name requests, a name failure does not stop the tasks, earlier tasks).
- **SC-002:** Requirements FR-060, FR-064 and VT-031 are verified by frontend tests with a fake timer (the first stage, the second stage, the second stage that stays, closing while the time keeps counting, opening again with the remaining time, the entered data are kept, the warning is always shown, the timer is removed when leaving, the photo error, the source block).
- **SC-003:** A 6th-grade student can solve a task of each type with the help without opening an external site (checked in the Pull Request screenshots).

## Clarifications

- Q: Where does the timer run? → A: In the browser only. The help is an educational aid, not an examination: it does not change the points, so no server timer, no table and no automatic completion are made; after a reload the card is closed.
- Q: Why can the card be opened again? → A: In the common species and seasonal comparison tasks the data are only in the help; the student must be able to see them again after closing the card.
- Q: Is the second stage given to the client at the start? → A: Yes, the one response holds both stages; the help does not change the points, so showing it earlier through the network has no effect on the result.
- Q: How is the author of a photo named without storing the name? → A: The licence caption and the link to the source page of the photo (CC 4.0 allows attribution by a link). The author name is not stored, so NFR-005 is not affected.
- Q: Why does the question keep the scientific name? → A: The Lithuanian name is the rebus of the hint; it cannot be shown in the question.
- Q: Does the compact card show the season of the class? → A: No; it is not part of this feature.
- Q: What about the month answer validation (it accepts any text)? → A: It is not changed here and is registered separately as a possible improvement.
- Q: Photos of which sources are allowed? → A: Only https addresses of the hosts listed in the configuration (the iNaturalist image host) and the licences of VT-032; it is not a general permission to embed external content.

No unresolved clarification markers remain.

## Assumptions

- The assumptions and constraints of `docs/requirements.md` (section 11) apply.
- Non-commercial use of the CC BY-NC photos is allowed, because the game is educational.
- GBIF gives the Lithuanian name through the species vernacular names (language code „lit“); about four of five checked species had one, so the text hint is common.

## Dependencies

- Features: 010-gbif-task-generation (observations, tasks), 012-student-task-list, 013-observation-card (the card and the access check), 014-task-completion and 016-points-and-unlocking (not changed).

## Scope Boundaries

**In scope:**
- The help button and the two-stage card with a browser timer and a progress bar.
- Help for the four GBIF task types.
- Lithuanian species names with hidden letters, Lithuanian group names, photos, the collapsible source block.
- The endpoint `GET /api/my/tasks/{id}/help`, the changes of the stored observation and one migration.
- Update of `docs/requirements.md`, `docs/ux.md`, `docs/architecture.md` and the README.

**Out of scope:**
- A timer or a state of the help on the server, automatic completion of a task, a background service.
- A separate rebus generator, a special result screen, changes of 014 and 016.
- Validation of the month answer, the season label in the card, repeating a task (017).
- Help for a teacher’s task, photos of students (015), results screens.
- Known gap of feature 016: the seasonal comparison question can name a species that lives in the area all year (e.g. „Columba livia“), so its answer depends on the number of photographed observations, not on biology; the question also names the species only in Latin. Not changed by this feature.
