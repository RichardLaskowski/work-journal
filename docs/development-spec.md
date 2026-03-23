# Work Log Prototype Development Spec

## Purpose

This document turns the HTML prototype into an implementation-ready behavior spec for the first production version.

## Source Of Truth

The daily page is modeled from a single state object with these entities:

- `tasks`
- `blockedItems`
- `completedItems`
- `entries`
- `migration`
- `captureInput`
- `migrationCommand`

### Task

A task contains:

- `id`
- `order`
- `title`
- `note`
- `project`
- `tags[]`
- `billable`
- `state`
- `seconds`
- `startLabel`

### Task States

Allowed task states:

- `draft`
- `active`
- `paused`
- `logged`
- `confirmed`

### Blocked Item

A blocked item is work that remains visible on the daily page but is not directly timer-managed from the blocked row.

Fields:

- `id`
- `title`
- `note`
- `detail`
- `project`
- `tags[]`
- `billable`
- `seconds`

### Time Entry

A time entry is an itemized logged slice of work.

Fields:

- `id`
- `order`
- `title`
- `minutes`
- `project`
- `tags[]`
- `billable`
- `status`
- `includeInTotals`

### Migration State

Fields:

- `choices`
- `confirmed`
- `feedback`
- `lastCarryId`

`choices` is keyed by migration item id with one of:

- `carry`
- `leave`
- `blocked`

## Daily Page Derivation Rules

The UI does not own independent totals. It derives them from state.

### Overview Strip

- `Migration`: count of migration items with choice `carry` or `blocked`
- `Today`: count of open task lines in `active`, `paused`, or `logged` plus all blocked items
- `Billable`: total billable time across tasks, blocked items, and time entries

### Daily Summary

- `Time`: derived billable and non-billable totals
- `Projects`: top projects sorted by accumulated seconds
- `Stand-up`: derived from completion, migration carry-forward, and blockers

### Project Lens

Project totals are derived from:

- all task seconds
- all blocked item seconds
- all time entry minutes

For each project show:

- total time today
- number of contributing entries
- top task titles
- top tags

## Timer Rules

Only one task timer can be active at a time.

### Allowed Transitions

- `draft -> active` via `Start`
- `active -> paused` via `Pause`
- `paused -> active` via `Resume`
- `active -> logged` via `Stop`
- `logged -> confirmed` via `Confirm`
- `logged -> active` via `Start`

### Timer Semantics

- Starting or resuming a task pauses any currently active task
- Confirmed tasks do not expose timer controls
- Active timer readout is derived from the currently active task only
- Blocked items are visible but not directly timed from the blocked section row

## Quick Capture Command Grammar

Supported commands:

- `task: <title> [@project] [#tag...] [non-billable|nb]`
- `start: <title> [@project] [#tag...]`
- `time: <duration> <title> [@project] [#tag...] [non-billable|nb]`
- `done: <title>`
- `depends: <title> -> <dependency>`
- `carry: <migration item title>`
- `leave: <migration item title>`
- `block: <migration item title>`
- `restore: <migration item title>`

### Duration Grammar

Accepted duration forms:

- `25m`
- `1h`
- `1h 20m`

## Quick Capture Behavior

- `Enter` commits the command
- `Shift + Enter` inserts a newline
- `Escape` blurs the input and returns focus to the section
- A successful command clears the input and updates the daily model
- Failed commands preserve the input and return an inline message

## Migration Review Rules

### Item Choice Buttons

Each migration item has an explicit choice:

- carry forward
- leave behind
- keep blocked

### Helper Buttons

Some migration buttons are defined as helper actions, not direct data mutations.

- `Edit`: prefill the migration command editor with a task command
- `Open deps`: prefill a dependency command
- `Add task`: prefill `task:`
- `Start timer`: prefill or directly start based on location
- `Log time`: prefill `time:`

### Real Mutation Buttons

These mutate state immediately:

- item choice buttons
- `Confirm review`
- `Undo last action`
- `Regenerate stand-up`
- item-level `Start timer`
- item-level `Jump to line`
- `Undo carry-forward`
- `Restore left behind`

### Migration Command Editor Shortcuts

When the migration section is focused:

- `A` seeds `task:`
- `S` seeds `start:`
- `L` seeds `time: 15m`
- `O` restores the next left-behind item
- `U` undoes the last daily action

## Reporting Derivation Rules

Reporting uses range and project filters plus an optional billable-only toggle.

### Day View

- shows itemized entries as a flat list for the selected day

### Week View

- roll-up area shows daily totals
- itemized section groups entries by day of week
- empty weekday groups are hidden after filtering
- weekday group counts are recalculated after filtering

### Month View

- roll-up area shows monthly allocation summaries
- itemized section groups entries by day of month
- empty date groups are hidden after filtering
- date group counts are recalculated after filtering

## Keyboard Navigation

### Daily Page

- `J` / `K`: move between sections
- `C`: focus quick capture
- `M`: focus migration review
- `T`: focus the active task row
- `R`: open reporting page

### Reporting Page

- `J` / `K`: move between sections
- `1` / `2` / `3`: switch day, week, month
- `P`: cycle project filter
- `B`: toggle billable-only
- `D`: return to daily page

## Persistence

Persist locally:

- daily state
- reporting filter state

The production implementation should replace local storage with a real persistence layer, but preserve the same source-of-truth structure.

## Productionization Notes

For the real app, implementation should separate:

- domain state and commands
- derived selectors
- UI render layer
- persistence adapter

The prototype now contains the intended behavior model, but the production app should move that logic into application services and selectors rather than DOM-driven state updates.
