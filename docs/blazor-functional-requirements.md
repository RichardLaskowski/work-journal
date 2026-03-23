# Work Log Application Functional Requirements

## 1. Purpose

This document defines the production functional requirements for the Work Log application based on two inputs:

- the current single-column HTML prototype in `index.html`, `reporting.html`, `variants.css`, and `script.js`
- the detailed product requirements provided for the keyboard-first work log workflow

The intent is to provide an implementation-ready baseline for a Blazor WebAssembly application.

This is not a visual design brief. It is the product and behavior contract that the first Blazor implementation should satisfy.

## 2. Product Vision

The application is a personal work log for power users who want to manage work in one calm, narrow, keyboard-first interface. It combines:

- daily planning
- task tracking
- inline time capture
- daily migration in the BuJo sense
- project-oriented reporting
- stand-up generation from actual work state

The product must preserve the visual and interaction qualities already established by the prototype:

- single-column layout
- paper-like visual rhythm with low noise
- prose-forward entries instead of dashboard-heavy chrome
- no modal-first workflow
- immediate keyboard control for primary actions

## 3. Scope

The first production release must include:

- daily pages
- task management
- time tracking with one active timer at a time
- Quick Capture command input with live preview
- migration review and snapshot creation
- reporting for day, week, month, and project contexts
- stand-up generation after migration
- local-first persistence with historical integrity

The first production release does not need to include:

- multi-user collaboration
- external calendar integrations
- invoicing or accounting export
- cross-device sync beyond the chosen persistence approach
- mobile-native packaging

## 4. Primary User

The primary user is an individual contributor or lead who tracks focused work daily, logs time, carries unfinished work forward, and uses the log to produce stand-up updates.

User traits:

- prefers keyboard-driven workflows
- wants minimal visual clutter
- needs deterministic historical records
- needs time reporting by project, task, and tag
- works across billable and non-billable activities

## 5. Design Principles That Affect Functionality

These are functional constraints, not just styling preferences.

1. Single-column first
All primary workflows must fit comfortably into a narrow reading column without relying on sidebars for critical actions.

2. Inline over modal
Editing, status changes, and timer control must happen inline whenever possible.

3. Keyboard-first
Every primary action must have a keyboard path that is no worse than the pointer path.

4. Derived summaries
Daily summaries, project lens totals, and report totals must be computed from source data rather than stored separately.

5. Historical integrity
Migration must preserve a faithful snapshot of the previous day before any carry-forward changes are applied.

## 6. Core Domain Model

### 6.1 Day

A day is the primary workspace and historical container.

A day must contain:

- date identifier
- tasks visible on that day
- time entries logged on that day
- notes captured on that day
- migration review state for that day
- summary data derived from the underlying records
- links to adjacent days

### 6.2 Task

A task is a unit of work that may span multiple days.

A task must support:

- unique identifier
- title
- optional note body
- state
- project assignment
- zero or more tags
- zero or more dependencies
- billable default
- created date
- updated date
- accumulated tracked duration across all entries
- visibility on one or more daily pages through migration or direct creation

### 6.3 Time Entry

A time entry is a dated record of work duration.

A time entry must support:

- unique identifier
- day identifier
- optional task identifier
- title for ad-hoc entries
- start timestamp when timer-based
- end timestamp when timer-based
- stored duration in seconds
- billable flag
- project assignment
- zero or more tags
- note
- lifecycle state
- source type: timer, quick capture, manual edit, migration-time adjustment

### 6.4 Project

A project groups related tasks and time entries across days.

A project must support:

- unique identifier or stable slug
- display name
- active or archived state
- aggregated totals derived from tasks and entries

### 6.5 Migration Snapshot

A migration snapshot is the immutable record created when a day is reviewed and rolled forward.

A snapshot must capture:

- all tasks visible on the previous day
- each task's state at snapshot time
- task notes
- dependencies
- all time entries for that day
- notes for that day
- which tasks migrated
- which tasks stayed behind
- which tasks were completed
- stand-up draft inputs derived at migration time

## 7. State Definitions

### 7.1 Task States

A task must always be in exactly one of these states:

- Not Started
- In Progress
- Blocked
- Completed
- Migrated
- Archived

Production note:
The current prototype uses internal UI states such as `draft`, `active`, `paused`, `logged`, and `confirmed`. In the Blazor application those internal timer-oriented states should be modeled separately from the business task state. Task state and timer state must not be conflated.

### 7.2 Time Entry States

A time entry must always be in exactly one of these states:

- Draft
- Active
- Paused
- Logged
- Confirmed
- Migrated
- Archived

## 8. Functional Requirements

## 8.1 Daily Workspace

### FR-101 Daily page routing

The system must support a dedicated daily page for any date.

Acceptance criteria:

- the user can open today directly
- the user can navigate to previous and next days
- opening a missing day initializes the day through the migration rules

### FR-102 Daily page layout

Each daily page must render these sections in a single-column flow:

- day header with date and adjacent-day navigation
- overview strip with derived summary facts
- Quick Capture input
- live preview / inline feedback region
- active timer ribbon
- migration review section when required
- task groups in this order: In Progress, Not Started, Blocked, Completed
- ad-hoc or logged work entries section
- project lens section
- daily summary section

### FR-103 Daily summaries

The daily page must display derived summaries for:

- total billable time
- total non-billable time
- top active projects
- stand-up preview content
- count of active or open lines
- count of tasks under migration review

These values must be derived from task and time-entry data rather than entered manually.

## 8.2 Quick Capture

### FR-201 Primary interaction surface

Quick Capture must be the primary command surface for the application.

The user must be able to use Quick Capture to:

- create tasks
- start timers
- stop timers
- log durations
- mark tasks done
- block tasks
- assign projects
- assign tags
- create dependencies
- carry tasks forward
- leave tasks behind
- restore left-behind tasks
- edit existing task or time-entry properties where the grammar supports it

### FR-202 Command grammar

The application must support structured natural-prose commands. The initial production grammar must include:

- `task: <title> #tags @project`
- `start: <task>`
- `time: <task> <duration> billable|non-billable`
- `block: <task>`
- `done: <task>`
- `depends: <task> -> <task>`
- `project: <task> @project`
- `tags: <task> #tag1 #tag2`
- `stop`
- `edit: <task> <duration>`
- `carry: <task>`
- `leave: <task>`
- `restore: <task>`

The parser must tolerate reasonable whitespace variation.

### FR-203 Live preview

Before a command is committed, the application must show a live preview that communicates:

- the intended action
- the target task or entry
- parsed project and tag assignments
- parsed duration where relevant
- whether the action will be billable or non-billable
- validation errors if the input is incomplete or invalid

### FR-204 Commit behavior

Quick Capture commit behavior must satisfy these rules:

- `Enter` commits a valid single-line command
- `Shift+Enter` inserts a newline when multiline notes are supported
- invalid commands do not mutate data
- invalid commands remain in the input with inline feedback
- successful commands clear or reset the input according to product rules

## 8.3 Task Management

### FR-301 Task creation

Tasks may be created from Quick Capture or from inline add-task actions in migration review.

### FR-302 Inline editing

Tasks must be editable inline without modal dialogs.

Editable fields must include:

- title
- notes
- project
- tags
- billable default
- state
- dependencies

### FR-303 Task grouping

Tasks on the daily page must be grouped by state.

The user must be able to scan and manage these groups quickly in a narrow column.

### FR-304 Dependencies

Tasks may depend on one or more other tasks.

Rules:

- dependencies must be visible inline on the task or in its detail region
- blocked tasks must identify the blocking dependency or reason
- a task with unresolved dependencies cannot be started unless the user explicitly overrides this behavior if such override is later introduced

### FR-305 Completion

When a task is completed:

- it moves to the Completed group for that day
- it remains in historical views for that day
- it does not migrate forward by default

### FR-306 Archival

Tasks may be archived from active views while remaining available for historical reporting.

## 8.4 Time Tracking

### FR-401 One active timer rule

Only one timer may be active across the application at a time.

Starting a new timer must automatically pause the currently active timer.

### FR-402 Timer controls

The user must be able to start, pause, resume, stop, and confirm time inline from task rows and through Quick Capture where applicable.

### FR-403 Time entry creation paths

Time entries may be created by:

- starting and stopping a timer on a task
- logging ad-hoc or task-linked time through Quick Capture
- editing an existing entry
- actions taken during migration review

### FR-404 Time entry attributes

Each time entry must support:

- stored duration in seconds
- human-readable display formatting
- billable or non-billable flag
- note
- associated task when applicable
- associated project
- tags
- day identifier

### FR-405 Rounding

The system must support configurable display or billing rounding rules.

The default rounding rule is 1 minute.

The stored source duration must remain the unrounded source-of-truth value unless a future billing policy explicitly requires otherwise.

### FR-406 Ad-hoc work

The daily page must support ad-hoc time entries that are not attached to a task.

## 8.5 Migration Workflow

### FR-501 Migration trigger

Migration must run when:

- the user opens the application on a new day
- the user navigates to a date that has not been initialized

### FR-502 Snapshot first

Before any migration choices are applied, the system must create a snapshot of the previous day.

This is a hard requirement.

### FR-503 Migration rules

Migration must follow these default rules:

- Completed tasks stay on the previous day
- In Progress tasks carry forward as In Progress
- Not Started tasks carry forward as Not Started
- Blocked tasks carry forward as Blocked
- tasks marked Do Not Migrate remain on the previous day
- time entries never migrate

### FR-504 Migration review UI

The migration review must let the user:

- review each unresolved task
- choose carry forward, keep blocked, or leave behind
- add a new task before confirm
- start a timer before confirm
- log time before confirm
- edit a migrated task before confirm
- restore a left-behind task before confirm
- undo the last migration action
- regenerate the stand-up preview
- confirm the review when satisfied

### FR-505 Migration integrity

Migration must never rewrite or erase the previous day's snapshot.

### FR-506 Post-migration state

After migration confirm:

- the new day reflects the reviewed carry-forward set
- the previous day remains historically accurate
- the stand-up draft is available from the reviewed result

## 8.6 Reporting

### FR-601 Reporting route

The application must provide a dedicated reporting page separate from the daily page.

### FR-602 Reporting filters

The reporting page must support these first-release filters:

- range: day, week, month
- project: all projects or one project
- billable only toggle

### FR-603 Daily report

The daily report must show:

- total time
- billable time
- non-billable time
- time by project
- time by task
- itemized entries for the selected day

### FR-604 Weekly report

The weekly report must show:

- aggregated totals for the week
- time by project
- time by tag
- task progress summary
- grouped itemized entries by day of week

The grouped day headers must include at-a-glance aggregate time and item counts for the visible filtered entries.

### FR-605 Monthly report

The monthly report must show:

- aggregated totals for the month
- project allocation
- billable vs non-billable ratio
- grouped itemized entries first by week, then by day

Both week headers and nested day headers must include aggregate time and item counts for the visible filtered entries.

### FR-606 Project report

The application must provide a project-focused report or project page that shows:

- all tasks for the project
- all time entries for the project grouped by day
- total billable time
- total non-billable time
- time by task
- time by tag

## 8.7 Project Lens On The Daily Page

### FR-701 Daily project lens

The daily page must include a compact project lens that summarizes today's work by project.

It must show:

- total time by project
- billable split where applicable
- top contributing tasks or tags
- the most active project for the day

## 8.8 Stand-Up Generation

### FR-801 Trigger

Stand-up generation must occur after migration and must be available for regeneration during migration review.

### FR-802 Content

The stand-up output must include:

- yesterday's completed tasks
- yesterday's in-progress work
- blocked tasks
- time spent with billable and non-billable context
- time by project
- today's plan derived from migrated tasks plus newly added tasks

### FR-803 Format

Stand-up output must be generated as natural prose, suitable for copy-paste into a status update.

## 8.9 Keyboard Interaction

### FR-901 Keyboard completeness

The application must be fully operable via keyboard.

### FR-902 Required shortcuts

At minimum, the production keyboard model must support:

- navigation to previous and next day
- section-to-section movement on the daily page
- focus Quick Capture
- focus migration review
- focus the active task
- open reporting
- switch reporting range
- cycle project filter
- toggle billable-only filter
- start timer
- pause timer
- resume timer
- stop timer
- confirm time
- mark task done
- mark task blocked
- add notes
- confirm migration review
- undo last migration action

The current prototype shortcuts should be treated as the baseline interaction contract unless user research later changes them.

## 8.10 Persistence And History

### FR-1001 Immediate persistence

User actions that mutate task, timer, migration, or time-entry state must persist immediately or at a durability point that does not risk data loss during ordinary navigation or refresh.

### FR-1002 Historical traceability

The user must be able to trust that historical days and migration snapshots represent what actually happened on those dates.

### FR-1003 Derived reporting

Reporting totals must be derived from persisted entries and task state, not maintained as manually editable summary records.

## 9. Non-Functional Requirements

### NFR-1 Performance

- daily pages must feel instant for normal personal-log volumes
- day-to-day navigation must be seamless
- timer updates must not degrade typing or scrolling performance

### NFR-2 Reliability

- migration must not lose or duplicate tasks
- time entries must not be dropped during timer transitions
- only one timer may be active after any state change or reload

### NFR-3 Usability

- the interface must remain visually quiet and prose-forward
- the application must stay usable at narrow widths
- primary workflows must not depend on modal dialog stacks

### NFR-4 Accessibility

- all controls must have semantic markup and accessible names
- keyboard focus order must be logical within the single-column flow
- active states, blocked states, and validation states must be perceivable without relying on color alone
- live feedback from Quick Capture and timer changes must be announced appropriately

## 10. Implementation Translation For Blazor WebAssembly

This section is intentionally practical. It is here so development can start.

### 10.1 Recommended first-release routes

- `/day/{date}` for the daily page
- `/reports` for reporting
- `/projects/{projectSlug}` for project detail or project reporting
- `/settings` for keyboard, rounding, and persistence preferences if included in the first release

### 10.2 Recommended feature modules

The first Blazor implementation should separate these feature areas:

- Daily Workspace
- Quick Capture
- Task Management
- Time Tracking
- Migration Review
- Reporting
- Projects
- Stand-Up Generation
- Persistence

### 10.3 Recommended component boundaries

Shared UI primitives should be kept distinct from feature-specific workflows.

Examples of likely shared components:

- paper page shell
- section heading
- command input
- inline status chip
- timer badge
- summary strip
- filter pill group
- grouped report list

Examples of feature-owned components:

- migration review queue
- task row with inline timer actions
- stand-up preview block
- report range panel
- project lens summary

### 10.4 Application services needed early

The Blazor application should establish these service boundaries early:

- day workspace service
- command parser service
- timer coordinator service
- migration service
- reporting selector service
- stand-up generation service
- persistence repository

### 10.5 State separation

The production application should separate:

- domain entities
- command handling
- derived selectors
- persistence DTOs
- UI view models

This is especially important because the prototype currently mixes UI state and business state in one JavaScript file.

## 11. Release Sequencing

### Phase 1

- daily page shell
- task groups
- Quick Capture parser for task, start, time, done, block
- single active timer
- local persistence

### Phase 2

- migration snapshot and review flow
- stand-up generation
- dependency handling
- inline editing completeness

### Phase 3

- full reporting page
- project detail reporting
- configurable rounding and settings
- archival and richer history tooling

## 12. Open Decisions

These items should be resolved before or during early implementation:

1. Whether business task state and timer state are modeled as separate enums or a task plus current-work-session model.
2. Whether project identifiers are free text, controlled vocabulary, or dedicated entities from day one.
3. Whether notes are separate records or fields on task and day entities.
4. Whether persistence in the first Blazor release is browser-local only, offline-first, or backed by an API.
5. Whether reporting is computed entirely client-side or through pre-aggregated server queries in a future hosted model.

## 13. Definition Of Ready For Blazor Build Start

Development can begin when the team accepts these as settled for the first release:

- route structure
- domain entities and identifiers
- task state model vs timer state model
- Quick Capture grammar v1
- migration snapshot rules
- reporting grouping rules
- persistence strategy for v1

At that point, the current prototype can be treated as the visual and behavioral reference, while this document becomes the implementation baseline.