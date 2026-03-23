# ADR-0003: IndexedDB Behind Repository Abstractions

## Status

Accepted

## Context

The first release needs local persistence robust enough for structured records, historical views, daily snapshots, and reporting queries. Browser local storage is too limited and too awkward for the product's data shape.

The persistence layer must support:

- days and day snapshots
- tasks and dependencies
- time entries
- projects, tags, and notes
- filtered reporting queries

## Decision

The application will use IndexedDB as its primary v1 storage engine.

All feature logic will access persistence through repository abstractions rather than calling IndexedDB APIs directly from Razor components or application services.

## Consequences

### Positive

- supports richer browser-local data than local storage
- provides a clean path to evolve persistence without rewriting UI logic
- keeps storage concerns isolated from domain behavior

### Negative

- introduces a small upfront cost for repository and storage adapter design
- query and migration behavior still need careful testing in browser environments

## Alternatives Considered

| Option | Pros | Cons |
|---|---|---|
| IndexedDB with repositories | Best fit for local-first structured persistence | Slightly more implementation work than local storage |
| Browser local storage | Simple API | Poor fit for structured data and reporting needs |
| Remote SQL from day one | Central durability and sync foundation | Higher operational and implementation cost |