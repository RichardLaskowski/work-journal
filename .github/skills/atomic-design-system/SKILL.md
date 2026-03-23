---
name: atomic-design-system
description: "Use when implementing, refactoring, auditing, or documenting a Blazor UI design system with atomic design principles. Applies to Razor components, design tokens, shared UI primitives, layout shells, component taxonomy, and migration from ad hoc UI toward a reusable, accessible system."
argument-hint: "Describe the Blazor app, current UI maturity, and whether you need an audit, new design system, refactor, or migration plan."
---

# Atomic Design System

Use this skill when the task is to create, refactor, scale, or document a reusable Blazor UI system using atomic design in a pragmatic way.

Goal: improve consistency, accessibility, and reuse without introducing unnecessary abstraction, taxonomy debates, or confusion between shared UI and feature-owned components.

## Use This Skill When

- The user wants a design system or shared component library for a Blazor app
- The UI has inconsistent buttons, inputs, typography, spacing, status treatments, or layout patterns
- The codebase contains duplicated Razor components with small visual variations
- The team needs a shared vocabulary for tokens, primitives, and composition
- The task involves atoms, molecules, organisms, templates, pages, or design-token alignment
- The user wants to migrate from page-specific markup to reusable components

## Do Not Use This Skill When

- The task is a one-off page with little or no reuse
- The project is too small to justify formal taxonomy beyond a few primitives
- The task is primarily about domain modeling, backend architecture, or data access
- The user needs visual polish only, with no reusable component work

## Core Principle

Treat atomic design as a compositional model, not as the application architecture.

Use it to create consistent, reusable UI building blocks.
Do not use it to force every component into a rigid classification.
In medium and large Blazor applications, pair it with feature or domain boundaries.

## Blazor-Specific Mental Model

Map atomic design onto Blazor in a way that respects Razor component ergonomics.

- Atoms are small, stable Razor components, CSS tokens, icons, and utility classes
- Molecules are focused composed components that solve one interaction or display problem
- Organisms are larger regions or workflows composed from smaller components
- Templates are reusable layouts and page structures, often expressed through layout components or shared shells
- Pages are routed `.razor` files with real content, feature state, and actual data flows

Blazor-specific rules:

- Prefer semantic Razor components over thin wrappers with no behavior or consistency value
- Keep rendering concerns in shared UI components and feature-specific workflow logic in feature folders
- Use parameters and named `RenderFragment` slots deliberately; do not create overly generic component APIs too early
- Validate components against real pages before promoting them into the shared system
- Keep accessibility behavior close to the component rather than assuming pages will patch it later

## Atomic Levels

### Atoms

Small reusable primitives with minimal responsibility and stable semantics.

Examples:
- Color, typography, spacing, radius, elevation, and motion tokens
- Icons
- Buttons
- Inputs
- Labels
- Chips
- Status badges
- Loading indicators

Rules:
- Start with tokens and the most obviously repeated primitives
- Atoms should have clear variants and accessible defaults
- Avoid creating atom wrappers that merely rename native HTML without adding semantics, consistency, or accessibility
- Keep atom APIs narrow and predictable

### Molecules

Small combinations of atoms that solve one focused interaction or presentation need.

Examples:
- Labeled input with validation text
- Search box with input and button
- Avatar with presence state
- Filter chip group
- Inline status row

Rules:
- Molecules should do one job well
- Prefer small, concrete APIs over abstract composition frameworks
- Keep speculative reuse local until the need is proven across features

### Organisms

Larger composed regions that provide meaningful structure or workflow support.

Examples:
- App header
- Navigation rail
- Dashboard summary band
- Table toolbar
- Record summary panel
- Command surface

Rules:
- Promote organisms only when they represent repeatable structural patterns
- Do not place feature-specific workflow behavior in the global shared layer unless it is truly cross-feature
- Organisms may include state and layout, but their responsibilities should still be comprehensible at a glance

### Templates

Reusable layout structures that define placement and rhythm without depending on one specific record or page instance.

Examples:
- Dashboard shell
- Settings layout
- Detail page shell
- Reporting layout

Rules:
- Templates describe structure, spacing, and placement more than business behavior
- In Blazor, templates often align with layout components, shells, or shared page sections
- Use templates only when layout reuse is real across multiple pages

### Pages

Concrete routed pages that validate the design system with real content, data states, and workflow constraints.

Examples:
- User profile page
- Reporting page
- Team settings page
- Task review page

Rules:
- Pages are not reusable primitives
- Pages prove whether the shared system is actually usable
- Validate edge cases here: loading, empty states, long content, errors, narrow widths, and keyboard flow

## Strengths

- Creates a shared vocabulary between design and implementation
- Improves consistency through reusable primitives and tokens
- Works naturally with Razor component composition
- Helps large UI surfaces stay understandable over time
- Makes refactoring easier when shared patterns are genuine and stable

## Weaknesses

- Taxonomy alone does not create good component architecture
- Rigid decomposition can make simple work slower
- Molecule-versus-organism boundaries can be subjective
- Shared component folders can become dumping grounds
- Atomic design does not replace feature ownership or domain boundaries

## Pragmatic Rules

- Choose the minimum level of abstraction that solves a repeated problem
- Define tokens first, then stable atoms, then practical composition
- Treat molecules as the default working layer for most Blazor teams
- Promote organisms only when reuse and structure are both real
- Use templates only when multiple pages share layout patterns
- Keep domain-specific components in the owning feature unless reuse is established
- Avoid arguments about taxonomy when ownership and responsibility are already clear
- Favor maintainability and adoption over purity

## Project Scale Guidance

### Small Projects

Focus on:
- Tokens
- A few atoms
- A few practical molecules

De-emphasize:
- Organisms
- Templates
- Heavy documentation

Priorities:
- Delivery speed
- Obvious consistency wins
- Low ceremony

### Medium Projects

Focus on:
- Real design tokens
- Stable atoms
- Reusable molecules
- Selective organisms
- Shared layout patterns where justified

Priorities:
- Consistency
- Reuse
- Clear ownership
- Lightweight documentation

### Large Projects

Focus on:
- Governed tokens and naming
- Shared primitives with version discipline
- Explicit ownership rules
- Cross-feature organisms only when stable
- Layout templates with real adoption
- Alignment with feature-based architecture

Priorities:
- Governance
- Migration safety
- Discoverability
- Long-term maintainability

## Shared Versus Feature-Local Rules

Put a component in the shared system only if:

- It is reused or clearly reusable across multiple features
- Its semantics are broad enough to survive product changes
- Its API can remain stable without leaking feature assumptions
- It improves consistency or accessibility for the wider app

Keep a component inside a feature if:

- It encodes domain-specific workflow behavior
- It is tightly coupled to one route, one record type, or one process
- Reuse is speculative rather than demonstrated
- Generalizing it would make the API harder to understand

## Recommended Blazor Placement

Use these as default placement rules and adapt to the repo's conventions if they already exist.

- Shared tokens and global styles: shared styling layer
- Shared atoms: common UI component area
- Shared molecules: common UI component area, grouped by purpose
- Cross-feature organisms: shared UI or layout area
- Feature-specific organisms and workflows: feature folder next to the consuming pages
- Templates and shells: shared layout area when reused across features
- Pages: routed feature pages only

Do not centralize everything under a generic `Components` folder if the application already has clear feature boundaries.

## Workflow

When using this skill, follow this order:

1. Audit the current UI
Identify repeated patterns, inconsistent styling, duplicated Razor markup, and implicit design tokens.

2. Choose the correct system depth
Decide whether the project needs only tokens and atoms, or whether molecules, organisms, and templates are justified.

3. Define tokens first
Establish color, typography, spacing, radius, elevation, motion, and breakpoint decisions before expanding the component set.

4. Extract stable atoms
Build the smallest reusable primitives with semantic markup, accessible states, and predictable variants.

5. Compose practical molecules
Create focused combinations that solve repeated UI tasks without over-generalizing.

6. Identify true organisms
Promote larger regions only when they recur and improve consistency across multiple surfaces.

7. Validate against real pages
Test the system on actual routed pages with real or realistic content, including empty, loading, and overflow states.

8. Map ownership clearly
Separate shared design-system components from feature-owned components and document the boundary.

9. Produce adoption guidance
Document naming, placement, variants, usage rules, and migration steps.

## Deliverables

Depending on the task, produce some or all of the following:

- Design token inventory
- Shared component taxonomy
- Shared versus feature-local ownership map
- Recommended folder and naming strategy for Razor components and styles
- Accessibility expectations for shared primitives
- Layout and template guidance
- Real-page validation examples
- Refactor or migration plan
- Anti-pattern list tailored to the codebase

## Blazor Implementation Guidance

When generating or refactoring code:

- Prefer clear parameter names over overly generic abstractions
- Use `RenderFragment` only when the flexibility is actually needed
- Keep variant sets disciplined; avoid combinatorial explosion from too many boolean parameters
- Prefer semantic HTML inside Razor components before adding wrapper divs
- Ensure keyboard behavior, focus treatment, labels, and status messaging are handled at the component level
- Keep CSS tokens and component styling consistent with the project's existing styling strategy
- If introducing a shared component, validate at least one real usage site during the same change

## Anti-Patterns

Reject these failures:

- Creating many shared atoms before proving they improve reuse
- Building wrapper components that add no semantic, accessibility, or consistency value
- Treating every feature component as a shared organism
- Promoting route-specific workflow panels into the global system too early
- Using templates as catch-all wrappers with no real structural reuse
- Debating molecule versus organism classification when practical ownership is obvious
- Building a design system without validating real page usage
- Leaving accessibility to be fixed at page level after composition

## Acceptance Checklist

Before considering the work complete, verify:

- Tokens are defined before component sprawl expands
- Shared atoms are accessible and consistent
- Molecules solve focused repeated UI problems
- Organisms are justified by real reuse and structure
- Templates exist only when layout reuse is real
- Real pages validate the system under realistic data conditions
- Shared and feature-local ownership boundaries are explicit
- The system reduces duplication without increasing ceremony