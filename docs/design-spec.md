# Ledger Leaf Mockup Spec

## Visual Thesis

Quiet, focused, and tactile: the interface should feel like writing on a plain white sheet with black ink, using typography and spacing rather than ruled lines to create structure.

## Primary Surface

The main surface is one narrow centered paper sheet containing the full daily workflow in a strict single column, sized for an always-on-top utility window.

### Layout

```text
┌──────────────────────────────────────────────┐
│ top day navigation                           │
├──────────────────────────────────────────────┤
│ Quick Capture                                │
│ Live Preview                                 │
│ Active Timer Ribbon                          │
│ In Progress                                  │
│ Not Started                                  │
│ Blocked                                      │
│ Completed                                    │
│ Ad-hoc Time Entries                          │
│ Daily Summary                                │
└──────────────────────────────────────────────┘
```

### Supporting Views

Supporting information remains inside the same vertical column as short utility notes:

- Migration status
- Project lens
- Keyboard map

This keeps the entire application readable as one continuous list.

## Component Notes

### Quick Capture

Purpose: primary keyboard-first command surface.

Behavior:

- Multiline input with prose grammar examples
- Immediate live preview below input
- Example chips rotate common commands without opening menus

Accessibility:

- Labeled textarea
- `aria-describedby` for grammar help text
- Preview region uses `aria-live="polite"`

### Active Timer Ribbon

Purpose: show the one active timer rule without a floating widget.

Behavior:

- Sits inline near the top of the page
- Contains current task, project, tags, billable state, and duration
- Pause/Stop remain visible and keyboard accessible

### Task Groups

Purpose: preserve BuJo readability while making state obvious inside a narrow list surface.

Visual rules:

- No cards for normal tasks
- Hairline separators only
- Bullet glyphs communicate state
- Time stays aligned on the right edge

### Daily Summary

Purpose: close the page with totals and stand-up synthesis.

Contents:

- Billable vs non-billable totals
- Time by project
- Natural-prose stand-up excerpt

## Design Tokens

| Token | Value | Use |
|---|---|---|
| `--paper` | `#ffffff` | main sheet background |
| `--ink` | `#111111` | primary text |
| `--ink-soft` | `#5f5f5f` | metadata and notes |
| `--accent` | `#1d1d1d` | active state, preview, timer ribbon |
| `--danger` | `#6f2e2e` | blocked state |
| `--success` | `#31523a` | completed state |

## Responsive Behavior

- Desktop: centered narrow sheet suitable for a pinned utility window
- Tablet: same single-column structure with stacked controls
- Mobile: timestamps wrap under task copy, controls stack in reading order

## Interaction Notes

- `Ctrl + .` cycles Quick Capture grammar examples
- Example chips populate the composer for fast learning
- Focus states use a soft charcoal outline to preserve the ink-on-paper feel

## Why This Direction Fits The Requirements

- Single-column daily page remains the only mental model
- Plain white paper styling reinforces natural prose instead of dashboard chrome
- Secondary needs like migration, projects, and shortcuts stay available without breaking the single-list reading flow
- Keyboard-first workflows are visible in the UI, not buried in documentation