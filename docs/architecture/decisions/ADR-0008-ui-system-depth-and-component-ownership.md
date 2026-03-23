# ADR-0008: Small Shared UI System With Feature-Owned Workflows

## Status

Accepted

## Context

The product's visual identity is important: narrow, paper-like, keyboard-first, and low noise. The interface already has repeatable patterns, but the product is still early enough that a full formal design system would add more ceremony than value.

The architecture needs to balance:

- visual consistency
- accessibility and semantic markup
- speed of feature delivery
- avoiding generic component abstractions too early

## Decision

The Blazor implementation will use a small shared UI system for stable primitives and keep workflow-heavy components inside their owning features.

Shared UI examples:

- page shell
- section heading
- summary strip
- status chip
- prose command input
- timer ribbon
- filter pill group
- grouped reporting list primitives

Feature-owned workflow examples:

- migration review queue
- task row with inline timer actions
- stand-up preview
- project lens block
- reporting range panels

## Consequences

### Positive

- preserves consistency without over-generalizing the UI layer
- keeps domain-heavy components close to the workflows they serve
- supports gradual extraction of stable shared primitives as the app matures

### Negative

- some duplicated markup may exist temporarily while patterns stabilize
- requires periodic review to decide when feature-local pieces should be promoted to shared UI

## Alternatives Considered

| Option | Pros | Cons |
|---|---|---|
| Small shared UI plus feature ownership | Best balance of speed and consistency | Needs judgment about promotion timing |
| Extract everything into shared components early | High reuse potential | Over-abstraction risk and slower delivery |
| Page-first extraction later | Fastest early coding | Higher visual drift and duplicated behavior |