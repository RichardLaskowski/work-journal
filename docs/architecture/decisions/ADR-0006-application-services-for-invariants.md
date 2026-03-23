# ADR-0006: Enforce Business Invariants In Application Services

## Status

Accepted

## Context

The application has several non-negotiable invariants:

- only one timer may be active at a time
- time entries never migrate
- migration snapshot must be created before carry-forward changes
- completed tasks do not migrate by default
- derived summaries and reports must reflect source data rather than hand-maintained totals

These rules can be triggered from multiple UI paths, including buttons, keyboard shortcuts, Quick Capture commands, and future background behaviors.

## Decision

Business invariants will be enforced in application services and domain operations, not in Razor components.

UI components may trigger operations and display results, but they may not become the source of truth for business rule enforcement.

Initial services should include:

- day workspace service
- command parser and command execution service
- timer coordinator service
- migration service
- reporting selector service
- stand-up generation service

## Consequences

### Positive

- consistent behavior across keyboard and pointer entry paths
- stronger testability of timer and migration rules
- lower risk of duplicated or divergent business logic in the UI layer

### Negative

- requires explicit service contracts and orchestration instead of ad hoc page logic

## Alternatives Considered

| Option | Pros | Cons |
|---|---|---|
| Application-service enforcement | Correct place for invariants, reusable across workflows | More structure up front |
| UI-component enforcement | Fast to prototype | High risk of inconsistent behavior and duplicated logic |
| Full Flux or CQRS framework | Explicit flow and traceability | More ceremony than needed for v1 |