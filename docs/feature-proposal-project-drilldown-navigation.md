# Feature Proposal: Project Drill-Down Navigation

## 1. Status

Proposed for a later implementation pass.

This proposal describes a small but high-leverage navigation feature that connects the daily workspace, reporting views, and project detail route into a clearer workflow.

## 2. Summary

Make project labels clickable anywhere they act as a meaningful reporting dimension so the user can move directly from:

- a daily task or time entry
- a project summary card
- a reporting row or grouped entry

to the dedicated project detail page for that project.

The intent is to turn project context from static metadata into a drill-down path.

## 3. Problem

The current application can show project information in multiple places, but the user still has to manually reorient when they want to answer a project-level question.

Examples:

- On the daily page, the user sees `@platform` on a task row but cannot immediately inspect all work for that project.
- On the reporting page, the user sees a project total that looks unusual but still needs to manually switch context to investigate it.
- On the project page, the data already exists, but discovery depends on the user knowing the route or navigating there intentionally.

This creates unnecessary friction between:

- immediate work context
- aggregated reporting context
- project-specific analysis

## 4. Opportunity

This feature would make the application feel more coherent by establishing a predictable drill-down rule:

- if a project label is visible and meaningful in context, it should usually be a navigation affordance

That improves:

- discoverability of the project page
- speed of investigation
- confidence in project totals
- continuity between planning and reporting workflows

## 5. Example Scenario

The user is on today’s daily page and sees:

- `API migration audit`
- `@platform`
- `1h 24m logged`

They click `@platform` and land on the `platform` project page, where they can immediately inspect:

- day, week, and month totals for `@platform`
- billable vs non-billable split
- all itemized entries for the project
- top recurring tags

This supports the transition from:

- “What am I working on right now?”

to:

- “How is this project trending overall?”

## 6. User Value

The feature is valuable when the user wants to:

- investigate unexpected project totals
- validate whether today’s work aligns with the intended project
- understand where billable time is accumulating
- review project activity without rebuilding filters manually
- move from one concrete task to the broader body of project work

## 7. Proposed Behavior

### 7.1 Navigation rule

Wherever a project label is presented as a meaningful filter dimension, it should navigate to the matching project route.

Default target:

- `/projects/{projectSlug}`

### 7.2 Candidate UI surfaces

Apply this first to:

- daily page project lens cards
- reporting page project summary cards

Potential later expansion:

- daily task row project labels
- daily logged time entry project labels
- reporting item rows
- stand-up preview references where project labels are rendered

### 7.3 Interaction model

- Clicking a project label opens the project detail page.
- Keyboard users must be able to reach the same affordance through normal tab order.
- The linked label must retain the calm visual style of the application and should not feel like generic dashboard chrome.

## 8. Scope

### In scope

- make selected project labels navigable
- use existing project slug routing
- preserve the current paper-like single-column UI language
- ensure keyboard focus and accessible link semantics
- add regression coverage for drill-down navigation

### Out of scope

- redesigning the project page information architecture
- adding breadcrumbs or complex global navigation
- adding multi-project compare views
- introducing separate project search or project management workflows
- changing how reporting aggregation is computed

## 9. Functional Requirements

### FP-PDN-001 Clickable project metadata

The system should render project labels as links when they appear in approved drill-down surfaces.

Acceptance criteria:

- clicking the project label opens the matching project route
- keyboard users can tab to the same link
- labels for missing or unassigned project values either do not link or link to a clearly defined fallback route

### FP-PDN-002 Context-preserving drill-down

The destination project page should immediately present project-filtered data without requiring the user to reapply the project filter.

Acceptance criteria:

- opening `/projects/{projectSlug}` shows only data for that project
- totals and grouped entries match the current reporting derivation rules
- no additional selector work is required to see the project-specific breakdown

### FP-PDN-003 Accessible link treatment

Project links should be visually understated but discoverable and accessible.

Acceptance criteria:

- links are keyboard-focusable
- focus state is visible
- hover and focus treatments are consistent with the shared design system
- link styling does not overpower the paper-like visual hierarchy

### FP-PDN-004 Regression coverage

The application should include automated tests that verify drill-down navigation works from at least one source surface into the project page.

Acceptance criteria:

- browser coverage verifies navigation into a project detail page
- destination totals and entries are validated against seeded persisted data

## 10. UX Notes

- The project label should read like content first and navigation second.
- Avoid loud button-like styling.
- Prefer text-link treatment that preserves the current typographic rhythm.
- Do not scatter competing navigation affordances around the same row.
- If a row already contains multiple actions, the project link must remain secondary.

## 11. Design System Notes

This feature should rely on:

- existing typography tokens
- existing paper/card surfaces
- a shared or lightly reused project-link treatment

This feature should not introduce:

- a new button variant
- badge-based link overload
- separate icon-only navigation affordances unless there is a demonstrated need

## 12. Technical Notes

- Reuse the existing project slug route and reporting service.
- Do not duplicate reporting logic in the source surface.
- Keep drill-down rendering logic in the feature-owned page and shared low-level link styling in the UI system.
- Prefer stable `data-testid` hooks on linked project labels if browser coverage is added.

## 13. Risks

- Over-linking too many labels can make the interface noisy.
- Linking low-value project metadata in dense rows may dilute the primary task workflow.
- If unassigned projects are made clickable, the fallback semantics must be explicit and not confusing.

## 14. Recommendation

Implement this as a small follow-on enhancement after the project page is stable.

Recommended rollout order:

1. project lens cards
2. reporting project summary cards
3. task-row and entry-row project labels only if real usage shows the extra drill-down is valuable

This keeps the feature useful without overloading the interface.