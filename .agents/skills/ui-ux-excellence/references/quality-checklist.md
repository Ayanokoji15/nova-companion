# Quality checklist

Use the relevant sections, not every item indiscriminately. Mark each finding Pass, Fail, Not applicable or Unverified. Record screen, reproduction, impact and proposed fix for failures.

| Dimension | Review criteria |
| --- | --- |
| Product identity | Brand coherence; appropriate tone, visual density and differentiation; real content and assets. |
| Information architecture | Logical grouping; meaningful labels; clear navigation, hierarchy and primary actions; context and return path. |
| Layout | Consistent spacing, alignment, rhythm, grids, maximum widths and appropriate whitespace; no collisions or clipped controls. |
| Typography | Readable size and line height, useful hierarchy, consistent weights; no truncated essential labels or forced uppercase. |
| Color | Semantic roles, readable contrast, consistent statuses, accessible focus, theme parity. |
| Components | Unified buttons, inputs, cards, menus, tables, dialogs and icons; variants and interaction states; reuse without overengineering. |
| UX flows | Discoverability, minimal friction, input preservation, safe destructive actions, clear progress, recovery and undo where supported. |
| Forms | Visible labels, input types, autofill, inline validation, error summaries where helpful, disabled/submission behavior and retained data. |
| State design | Initial, loading, empty, partial, error, success, offline, permissions, long content, missing data and duplicate actions. |
| Responsive design | Content-driven breakpoints, fluid sizing, touch targets, safe areas, orientation, desktop resizing and scrolling. |
| Accessibility | Keyboard-only flow, focus management, semantics, accessible names, status announcements, contrast, zoom/reflow, reduced motion. |
| Motion | Purpose, duration, smoothness, cancellation, reduced-motion alternatives and no focus or layout interference. |
| Performance | Load and interaction latency, asset sizes, layout shifts, render cost, slow networks and weaker devices. |
| Content and localization | Clear copy, meaningful actions, long labels, wrapping, locale-aware numbers/dates, RTL if supported. |
| Reliability | Real handlers, state persistence, retry/recovery, no dead controls, no new console errors, correct back/forward behavior. |
| Privacy and safety | Honest permissions, clear destructive actions, no hidden tracking, no misleading consent, no leaked user data. |
| Maintainability | Existing architecture, semantic tokens, reusable patterns, minimal dependencies and regression tests. |

## Design choices by surface

- Landing page: communicate value quickly, use a clear primary CTA, meaningful proof and a coherent editorial rhythm. Avoid fake testimonials and repetitive filler cards.
- Dashboard: prioritize tasks and metrics, disclose data units and time ranges, use tables/charts with clear labels and useful empty states. Let dense interfaces be dense when useful.
- Chat or assistant: stable composer, readable message rhythm, clear streaming/cancel/retry, accessible controls and understandable conversation state.
- Desktop tool: keyboard and mouse efficiency, resizable panes, persistent settings, sensible shortcuts and window-size resilience.
- Mobile app: clear navigation, thumb reach, safe areas, keyboard-aware forms and touch feedback.
- Settings: group related controls, distinguish immediate from saved changes, explain risky options, provide defaults and preserve settings correctly.

## Web accessibility targets

WCAG 2.2 AA reference: https://www.w3.org/TR/WCAG22/

Use at least 4.5:1 contrast for normal text, 3:1 for large text and applicable non-text components; account for exceptions in the standard. For applicable targets, use at least 24 x 24 CSS px or meet the spacing/other exceptions of WCAG 2.2 criterion 2.5.8; prefer larger touch targets when practical. Check reflow at 320 CSS px where applicable and text resize to 200%. Test actual focus and keyboard behavior manually as well as with automation.
