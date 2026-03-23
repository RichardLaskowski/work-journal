# ADR-0004: Current-State Entities Plus Immutable Migration Snapshots

## Status

Accepted

## Context

The product requires two things that pull in different directions:

- fast mutation of the current day and active work state
- trustworthy historical records for previous days and migration review

The product does not require full event sourcing in v1, but it does require stronger history guarantees than simple in-place mutation of all records.

## Decision

The application will model active work using current-state entities and preserve historical integrity with immutable migration snapshots.

This means:

- current tasks, work sessions, time entries, and day workspaces are mutable through application operations
- when a day is migrated, a snapshot record is created before carry-forward changes are applied
- reporting is derived from persisted task and time-entry data plus snapshot history where relevant

Event sourcing is explicitly deferred.

## Consequences

### Positive

- protects the product's history requirements without event-sourcing complexity
- makes migration semantics explicit and testable
- keeps current-day interactions simple and fast

### Negative

- requires deliberate snapshot schema design
- does not capture every intermediate state transition forever

## Alternatives Considered

| Option | Pros | Cons |
|---|---|---|
| Current-state plus snapshots | Best balance of usability and historical integrity | Some added schema complexity |
| Current-state only | Simplest implementation | Too weak for migration auditability |
| Event sourcing | Maximum auditability and replay | Too much complexity for v1 |