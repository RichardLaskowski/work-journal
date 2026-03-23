# ADR-0005: Separate Task State From Timer And Work-Session State

## Status

Accepted

## Context

The prototype currently uses timer-oriented UI states on task rows. The product requirements distinguish business task state from time-entry lifecycle state.

Those are different concerns:

- a task can be In Progress or Blocked as a business concept
- a timer or work session can be Active, Paused, Logged, or Confirmed as a time-tracking concept

If these are collapsed into one model, task management, migration, and reporting will become inconsistent.

## Decision

The production model will separate:

- task business state
- work-session or timer state
- time-entry lifecycle state

Task state will represent planning and workflow status.
Work-session state will represent active timing behavior.
Time-entry state will represent the lifecycle of a logged work record.

## Consequences

### Positive

- clarifies domain rules and reporting semantics
- avoids conflating timer control with task workflow state
- makes migration rules easier to express and validate

### Negative

- introduces more than one state model to reason about
- requires clearer naming and UI mapping to avoid confusion

## Alternatives Considered

| Option | Pros | Cons |
|---|---|---|
| Separate task and work-session state | Clear domain model and cleaner invariants | Slightly more modeling effort |
| Single combined state enum | Simpler at first glance | Incorrectly merges different business concerns |