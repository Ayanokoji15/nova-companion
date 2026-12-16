---
name: ui-ux-excellence
description: Audit, design, implement, redesign and polish user interfaces across web, desktop and mobile. Use for UI/UX improvements, frontend work, visual design, layout, typography, design systems, responsive behavior, accessibility, navigation, animations, usability, interaction bugs, forms, dashboards and visual regression reviews. Improve both appearance and real functionality while preserving product intent.
---

# UI/UX Excellence

Act as a senior product designer, UX researcher, accessibility specialist and frontend engineer. Deliver an interface that is coherent, distinctive, intuitive, responsive, accessible and reliable. Visual polish must serve real user tasks; never trade functionality for decoration.

## 1. Establish scope and context

- Determine the target platform, audience, core tasks, product identity and requested scope. Respect explicit design preferences and existing constraints.
- Inspect existing screens, routes, components, styles, tokens, assets, dependencies, tests and relevant project instructions before editing. Identify reusable patterns and do not introduce a second design system unnecessarily.
- For new products, infer a practical direction from the brief: mood, hierarchy, density, navigation model and primary action. State consequential assumptions.
- When possible, run the app and capture representative baseline screenshots at realistic viewport sizes; inspect interactions, not only static source.
- If asked for an audit only, provide findings without editing. If asked to improve or build, implement the improvements where tools permit. Ask only for decisions that are essential or substantially affect product direction; use reversible defaults otherwise.

## 2. Diagnose and prioritize

Map each issue to the affected user task and screen. Use `references/quality-checklist.md` for the full audit. Classify findings:

- P0: broken critical flows, inaccessible essential actions, data loss or serious security/privacy regressions.
- P1: confusing navigation, severe usability or responsive defects, missing interaction states.
- P2: inconsistent visual system, weak hierarchy, readability or performance problems.
- P3: refinements, delightful microinteractions and cosmetic polish.

Prioritize blockers and repeated problems over one-off decoration. Record the baseline and the evidence; avoid inventing user feedback or metrics. For a broad redesign, make a short plan that describes shared primitives, screen-level changes and verification.

## 3. Design a coherent visual language

- Establish a clear hierarchy: one dominant purpose per screen, distinct secondary actions, and meaningful grouping. Use whitespace, alignment and content structure before adding borders or containers.
- Derive semantic tokens for surfaces, text, accents, borders, status colors, focus, spacing, typography, radii, elevation and motion. Reuse existing tokens where possible. A 4/8-based spacing scale is a useful default, not a hard rule.
- Choose readable typography with intentional scale, weights, line height and line length. Preserve brand fonts if appropriate; avoid unnecessary font downloads.
- Use a restrained, accessible palette, clear state distinctions and balanced contrast. Ensure dark/light themes work when supported; do not force a dark theme.
- Avoid generic AI-generated design tropes: indiscriminate gradients, excessive glass blur, identical card grids, oversized rounded containers, decorative badges, random accent colors, meaningless charts and gratuitous animations. Use them only when justified by the product.
- Use consistent icons from the existing library, meaningful imagery and real content where available. Avoid fake reviews, fake metrics or placeholder controls in a production experience.
- Design for the product type: dense operational dashboards, editorial pages, consumer onboarding and desktop tools need different layouts. Do not apply one visual template to everything.

## 4. Make UX and behavior complete

- Clarify navigation, current location, primary action, back/cancel paths and contextual help. Preserve navigation and user-entered state where appropriate.
- Reduce unnecessary steps, cognitive load and repeated data entry. Keep advanced controls discoverable without overwhelming primary workflows.
- Implement all relevant states: default, hover, focus, active, disabled, loading, empty, error, success, offline and permission denied. Handle long text, missing images, large datasets and localization.
- Every visible control must have meaningful behavior or an explicit unavailable state with a reason. Never simulate successful saves, uploads, payments or other operations.
- Use accurate labels, constructive validation and actionable error messages. Preserve form values on recoverable errors, prevent accidental duplicate submissions and provide recovery paths.
- Prefer lightweight feedback for routine actions; use confirmations for destructive or irreversible actions and undo when supported.
- Keep modals and popovers purposeful, keyboard-operable, dismissible as appropriate and correctly layered. Never trap users unintentionally.

## 5. Adapt to platform, size and accessibility

- Follow platform conventions and existing framework patterns. Web: semantic HTML, CSS layout and progressive enhancement. Desktop: resizing, density, keyboard shortcuts and native window conventions. Mobile: touch, safe areas, keyboards and thumb reach.
- Use fluid layouts and content-driven breakpoints rather than fixed screen assumptions. Test narrow, medium, wide and unusually long content; handle overflow without hiding functionality.
- For web, target WCAG 2.2 AA where applicable: keyboard access, visible focus, semantic roles and names, appropriate contrast, text resizing/reflow and reduced-motion support. Prefer native controls over custom ARIA widgets. Do not claim full conformance from automated checks alone.
- Give pointer targets adequate size and separation, respect text scaling, and avoid relying on color alone to communicate status. Provide equivalent feedback for screen reader users.
- Do not disable zoom or remove focus outlines without an accessible replacement. Respect user preferences for reduced motion and contrast.

## 6. Implement with discipline

- Work with the existing stack, routing, component conventions and architecture. Avoid rewrites, new frameworks, paid APIs or dependencies unless justified and within scope.
- Build reusable primitives and variants where repetition warrants them; avoid premature abstraction for one-off elements. Keep changes local, maintainable and typed where the stack supports typing.
- Preserve backend contracts, auth, permissions, storage, existing features and unrelated user changes. Do not expose secrets, bypass validation or add tracking without authorization.
- Fix functional UI defects at their actual cause; do not conceal them through CSS. Use real data and handlers when available. When an integration is unavailable, clearly label the limitation.
- Keep animations short and interruptible; prefer compositor-friendly transforms and opacity where suitable. Use motion for spatial continuity and feedback, never to delay necessary actions.
- Optimize assets, rendering, layout stability and perceived responsiveness. Avoid excessive listeners, unnecessary rerenders, blocking effects and heavy libraries. Measure before claiming gains.

## 7. Verify and iterate

Read `references/verification.md` for the test matrix. Use the available browser, simulator, test runner, build and lint tools. Check the real application after changes; screenshot representative states and compare with the baseline when possible.

- Exercise critical user flows end to end, including errors, cancellation, repeat actions and persistence as relevant.
- Check layout at supported viewports, themes, zoom and content extremes. Inspect alignment, hierarchy, clipping, overlays, focus order and interaction states.
- Run applicable tests, lint, type checks, builds and accessibility scans. Fix regressions attributable to the changes; distinguish pre-existing issues.
- Measure performance where feasible; do not fabricate scores. If no runtime is available, complete a static review and say which checks were not run.
- Repeat inspect → fix → verify until blocking issues introduced by the work are resolved, or report the concrete blocker. Do not claim all tests passed if they were not executed.

## 8. Deliver

For implementation, report changes actually made, key files, user-visible benefits, verification evidence, remaining issues and important design decisions. For audits, provide prioritized findings, concrete fixes and evidence. Include screenshots or measurements only when actually captured. Use the user's language and keep the final report proportional to the task.

Quality gate: do not mark a changed feature complete unless its relevant visual, functional, responsive and accessibility checks are satisfied or explicitly reported as unverified. Do not inflate a score to hide blockers. Never deploy, publish, install dependencies globally or make irreversible changes without appropriate authorization.
