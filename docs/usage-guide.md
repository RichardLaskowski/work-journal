# Work Log Usage Guide

This guide covers the Work Log features that are implemented in the current Blazor app.

The app is local-first, keyboard-friendly in its layout, and organized around three main surfaces:

- the daily workspace
- the reporting page
- the project drilldown page

## What You Can Do Today

- Open a daily workspace for today or any specific date
- Capture tasks, timer actions, and time entries with Quick Capture
- Review and confirm migration items when a day rolls forward
- Start, pause, resume, stop, complete, or block tasks from the daily page
- Review time by day, week, or month on the reporting page
- Open a project-specific report from the daily page

## Navigation

The app uses three routes:

- `/` opens the current daily workspace
- `/day/{date}` opens a specific day, for example `/day/2026-03-23`
- `/reports` opens reporting
- `/projects/{projectSlug}` opens a filtered project report

The daily page includes links to reporting, and project cards link into project drilldown views.

## Daily Workspace

The daily page is the main working surface.

### 1. Day Header

The top of the page shows the current day and adjacent-day navigation. Use this to move backward or forward through days without changing the route manually.

### 2. Overview Strip

The overview strip summarizes the current day with three derived values:

- migration count
- active line count
- billable time

These values are calculated from the current workspace state.

### 3. Quick Capture

Quick Capture is the fastest way to add or change work.

Use the text area to enter a command, then click Commit.

The preview updates below the input so you can see what the app will interpret before you commit it.

#### Supported command families

The current parser accepts these command families:

- `task:` create a new task
- `start:` start a timer for an existing task
- `done:` mark an existing task complete
- `block:` mark an existing task blocked
- `time:` log a time entry
- `project:` reassign an existing task to a project
- `tags:` replace the tags on an existing task
- `depends:` link one task to another
- `carry:` carry a migration item forward
- `leave:` leave a migration item behind
- `restore:` restore a left-behind item
- `stop` stop the current active timer

#### Command shapes

Most commands are written as a verb prefix followed by a title or a small set of modifiers.

- `task: <title> [@project] [#tag...] [non-billable|nb]`
- `start: <task title>`
- `done: <task title>`
- `block: <task title>`
- `time: <duration> <title> [@project] [#tag...] [non-billable|nb]`
- `project: <task title> @<project>`
- `tags: <task title> #tag1 #tag2`
- `depends: <task title> -> <dependency title>`
- `carry: <migration item title>`
- `leave: <migration item title>`
- `restore: <migration item title>`
- `stop`

The app treats the first matching command family as the command to execute.

#### Duration format

Use one or more duration tokens at the start of a `time:` command:

- `25m`
- `1h`
- `1h 20m`

#### Examples

- `task: Draft weekly update @ops #writing nb`
- `start: Draft weekly update`
- `time: 25m Draft weekly update @ops #writing`
- `done: Draft weekly update`
- `project: Draft weekly update @admin`
- `tags: Draft weekly update #writing #review`
- `depends: Draft weekly update -> Collect metrics`
- `carry: Follow up with design`
- `leave: Old spike`
- `restore: Old spike`
- `stop`

#### Feedback behavior

If a command succeeds, the input clears and the workspace updates. If a command fails, the text remains in place and the app shows feedback inline.

#### Practical rule of thumb

Use the shortest command that describes the change you want:

- use `task:` for new work
- use `start:` when you want to begin timing an existing task
- use `time:` when you want to log a fixed duration without starting a timer
- use `done:`, `block:`, `carry:`, `leave:`, or `restore:` when you are changing task or migration state
- use `project:`, `tags:`, or `depends:` when you need to adjust task metadata

### 4. Active Timer

The active timer band shows the currently running task or an idle state.

Use the task rows below to control time tracking:

- Start begins tracking on a task
- Pause suspends an active task
- Resume continues a paused task
- Stop records the current slice

Only one task timer is active at a time.

### 5. Migration Review

When a day has carried-forward work, the migration section appears.

Use it to:

- carry a task forward
- keep a task blocked
- leave a task behind
- restore a carried item
- confirm the review when you are done
- regenerate the stand-up preview before confirmation if needed

The page shows a stand-up preview so you can review the summary before locking the day.

### 6. Task Lists

Tasks are grouped into four sections:

- In progress
- Not started
- Blocked
- Completed

Each task row exposes the available state actions directly in the row:

- Start
- Pause
- Resume
- Stop
- Done
- Block

Unavailable actions are disabled automatically.

### 7. Logged Work

The logged work section lists recorded time entries for the day, sorted newest first.

Each entry shows:

- duration
- title
- project scope when present
- billable or non-billable status
- tags when present

### 8. Project Lens

The project lens summarizes the current day and week by project.

Each project card shows:

- today’s time
- week-to-date time
- task summary
- tag summary
- billable and non-billable split

Clicking a project opens its dedicated project report.

### 9. Daily Summary

The bottom summary closes the page with:

- billable time
- non-billable time
- project totals
- stand-up preview text

## Reporting

Open `/reports` to review time across day, week, or month views.

### Filters

You can adjust reporting with:

- range buttons for Day, Week, and Month
- a project filter
- a billable-only toggle
- a date picker

### What Each View Shows

- Day view shows itemized entries for a single day and project totals for that day
- Week view rolls daily totals up by day of week and lists the entries inside each day
- Month view rolls up by week and then day, with itemized entries nested beneath each group

Use the Back to daily page link to return to the main workflow.

## Project Drilldown

Open `/projects/{projectSlug}` for a project-specific report.

This view shows:

- total time for the selected range
- billable time
- non-billable time
- tag summary
- grouped entries by bucket and day

Use the range controls and date picker to change the slice of time being reviewed.

## Data Storage

The app stores data locally in the browser using IndexedDB. That means the current workspace is tied to the browser environment on the current machine.

## Notes On Keyboard Hints

The app includes keyboard hints in the interface for daily navigation and reporting rhythm.

At the moment, the reliable interaction path in the implemented UI is the visible controls on the page: links, buttons, text entry, and selectors.

## Practical Workflow

1. Open the daily page.
2. Review the overview strip and any migration items.
3. Use Quick Capture or task row controls to log new work.
4. Check the active timer and logged work list.
5. Open reporting to review day, week, or month totals.
6. Click a project card to inspect one project in detail.

## What Is Not Documented Here

This guide covers the implemented surfaces in the current app build. It does not document future sync, invoicing, or external integrations that are not part of the current implementation.