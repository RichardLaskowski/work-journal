# ADR-0001: Local-First Blazor WebAssembly Deployment Model

## Status

Accepted

## Context

The Work Log application is a keyboard-first personal workflow tool with strong emphasis on instant interaction, low visual noise, and uninterrupted daily capture. The first release does not require collaboration, shared access, or organization-level reporting.

The most important forces are:

- very fast path to a usable first release
- offline-friendly behavior
- low operational complexity
- clean evolution path if sync is introduced later

## Decision

The first production release will be built as a Blazor WebAssembly application with a local-first persistence model and no backend service in v1.

The architecture will still preserve explicit abstractions for persistence and synchronization so that a hosted backend can be added later without rewriting the feature model.

## Consequences

### Positive

- keeps the first release focused on product workflow instead of infrastructure
- supports instant interaction and offline-friendly usage
- reduces operational cost and deployment overhead
- matches the product's current single-user scope

### Negative

- no cross-device synchronization in v1
- backup and export must be designed deliberately rather than assumed
- future multi-device support will require a synchronization design and migration path

### Follow-Up

- keep repositories and application services free of browser-only assumptions where practical
- add export or backup strategy before treating the product as durable beyond one device

## Alternatives Considered

| Option | Pros | Cons |
|---|---|---|
| Blazor WASM local-first | Fast, cheap, offline-friendly, product-focused | No sync or centralized durability in v1 |
| Hosted Blazor WASM plus API | Strong sync and durability story | Higher complexity, slower first release |
| Server-first architecture | Centralized data model | Poor fit for the current product stage and UX goals |