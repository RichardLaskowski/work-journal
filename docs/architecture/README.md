# Architecture Overview

This folder contains the architectural baseline for the Work Log application.

## Purpose

These documents turn the existing prototype and functional requirements into explicit architectural decisions for the first Blazor WebAssembly implementation.

## Decision Index

- [ADR-0001](decisions/ADR-0001-local-first-blazor-wasm.md): Local-first Blazor WebAssembly deployment model
- [ADR-0002](decisions/ADR-0002-modular-monolith-feature-boundaries.md): Modular monolith with feature boundaries
- [ADR-0003](decisions/ADR-0003-indexeddb-repository-persistence.md): IndexedDB behind repository abstractions
- [ADR-0004](decisions/ADR-0004-state-and-history-model.md): Current-state entities plus immutable migration snapshots
- [ADR-0005](decisions/ADR-0005-task-state-and-work-session-state.md): Separate task state from timer and work-session state
- [ADR-0006](decisions/ADR-0006-application-services-for-invariants.md): Application services enforce business invariants
- [ADR-0007](decisions/ADR-0007-derived-reporting-and-summary-strategy.md): Derived reporting and summary computation strategy
- [ADR-0008](decisions/ADR-0008-ui-system-depth-and-component-ownership.md): Small shared UI system with feature-owned workflows

## Related Documents

- [Functional requirements](../blazor-functional-requirements.md)
- [Prototype behavior spec](../development-spec.md)
- [Original design notes](../design-spec.md)

## Initial Architecture Summary

The application will start as a local-first Blazor WebAssembly modular monolith with:

- IndexedDB persistence
- repository abstractions
- application services for business mutations
- derived selectors for summaries and reporting
- immutable migration snapshots
- a small shared UI layer plus feature-owned workflow components

This baseline optimizes for fast delivery, offline-friendly behavior, historical integrity, and a clean path to future synchronization if the product evolves beyond a single-user local-first tool.