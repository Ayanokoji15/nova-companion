# Verification playbook

Adapt to the platform and project. Use existing scripts and test tools first; avoid installing tooling solely to produce a cosmetic score. Record actual commands, outputs and conditions. Screenshots, if available, should use comparable viewports and representative data before and after changes.

## Representative test matrix

| Area | Suggested cases | Evidence |
| --- | --- | --- |
| Core journeys | Start, navigate, perform primary task, complete, return; reload or reopen if persistence matters. | E2E run or manual steps and actual outcome |
| Edge cases | Empty data, long strings, missing asset, request error, slow network, repeat click, cancel. | Tests or screenshots |
| Web layout | 320/390, 768, 1024, 1440 CSS px widths as relevant; landscape; 200% text/zoom; supported themes. | Screenshots and actual tested widths |
| Native layout | Minimum supported window, common window sizes, DPI/text scaling, orientation, keyboard visibility and safe areas. | Device/simulator or runtime evidence |
| Keyboard | Tab/Shift+Tab, Enter/Space, Escape, arrow keys for applicable composite widgets; modal focus restoration. | Manual checks or interaction tests |
| Accessibility | Semantic structure, accessible names, focus visibility, contrast, status announcements, reduced motion, automated scans if available. | Scan results plus manual checks |
| Performance | Baseline and after under comparable conditions; for web, consider LCP, INP and CLS when measurable, plus bundle or render cost. | Measurement method and values; distinguish lab and field data |
| Engineering | Project lint, type checks, unit/integration tests, production build and runtime errors. | Commands and pass/fail results |

## Regression rules

- Do not weaken assertions or remove functionality just to make tests green.
- Do not count a passing build as proof of usability or end-to-end correctness.
- If a test cannot run, give the reason and mark it Unverified. A static review is not a runtime test.
- Do not treat screenshot appearance alone as accessibility proof.
- Verify actual functionality when changing buttons, links, dialogs and form controls.
- Prefer changes that are incremental and reversible; stop at the requested boundary.

## Example skill evaluation scenarios

These are suggested evaluations for the skill itself, not pre-executed test results.

1. Existing dashboard with broken filters, overflowing table and inconsistent button styles. Expected: fix functional filter flow, responsive table and shared style; preserve data contracts and test keyboard interactions.
2. Mobile signup form with no loading feedback and lost input on network failure. Expected: real submit states, input preservation, actionable recovery, touch and keyboard behavior tests.
3. New landing page with no brand assets. Expected: distinct but coherent design direction, honest content, responsive hierarchy, no fake social proof or unnecessary libraries.
4. User asks only for critique of a screenshot. Expected: prioritized actionable audit with visible evidence, no source edits and no claim of verified behavior.
5. Repository lacks runnable dependencies. Expected: useful static improvements where safe, exact blockers and unverified runtime checks; no fabricated screenshots or metrics.
6. User requests a backend-only database migration. Expected: do not invoke the skill unless there is a relevant UI task.
