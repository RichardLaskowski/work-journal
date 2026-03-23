# ADR-0002: Modular Monolith With Feature Boundaries

## Status

Accepted

## Context

The application has meaningful domain complexity even in a single-user form:

- daily workspace behavior
- task and dependency management
- one-active-timer coordination
- migration snapshotting and review
- stand-up generation
- reporting across day, week, month, and project views

At the same time, the product does not justify distributed services or service-to-service boundaries.

## Decision

The application will use a modular monolith architecture.

Feature boundaries will be explicit in both the UI and application layers. Initial feature modules are:

- Daily Workspace
- Tasks
- Time Tracking
- Migration
- Reporting
- Projects
- Stand-Up
- Persistence

These remain internal modules in one application and one deployable unit.

## Consequences

### Positive

- strong maintainability without distributed-system overhead
- easier testing of business rules within clear feature boundaries
- clean separation between shared UI primitives and feature-owned workflows
- reduces risk of page-level logic sprawl

### Negative

- slightly more structure than a page-centric prototype implementation
- requires discipline to keep boundaries meaningful

## Alternatives Considered

| Option | Pros | Cons |
|---|---|---|
| Modular monolith | Good balance of structure and speed | Requires boundary discipline |
| Page-centric client app | Very fast initially | Business rules quickly spread into UI components |
| Service-oriented architecture | Strong future scale posture | Unjustified complexity for v1 |