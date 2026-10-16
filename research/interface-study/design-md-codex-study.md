# DESIGN.md and Codex UI study

Date: 2026-10-16. Scope: documentary research and visual inspection; no application implementation or live interaction test.

## Findings about agent-facing design guidance
The [Google Labs format repository](https://github.com/google-labs-code/design.md) pairs structured tokens with explanatory prose; the [draft specification](https://github.com/google-labs-code/design.md/blob/main/docs/spec.md) supplies token groups and section order. It is an alpha convention, not an industry-wide standard or an automatic instruction loader. The [Stitch extraction guidance](https://github.com/google-labs-code/stitch-skills/blob/main/plugins/stitch-utilities/skills/design-md/SKILL.md) emphasizes atmosphere, color roles, typography, shapes, components and layout. Its workflow assumes Stitch assets; this project has screenshots and no existing UI source, so it cannot truthfully extract source tokens.

Project-specific conclusion: provide a small, explicit visual baseline, reusable component/state rules and observable review cases. Distinguish selected defaults from measured reference values. Separate product behavior from visual guidance and link to canonical contracts. Ensure the normal project context routes UI work to DESIGN.md; the filename alone cannot ensure agent compliance.

## Codex evidence and limitations
All three supplied 1920×1200 PNGs were visually inspected. They depict the user-visible Codex/ChatGPT desktop interface on Windows. App build, display scaling and selected theme configuration were not established. No source styles, exact font metrics, live hover/focus behavior or animation timing were inspected.

| Reference | Direct observations | Adoption decision |
|---|---|---|
| Screenshot 1: conversation | Pale outer shell; narrow icon rail; broad project sidebar; white content surface; subtle dividers; muted labels; rounded selection; generous content margins; small floating Outputs card | Retain quiet surfaces and consistent selection. Use one project panel initially; give canvas the area occupied by conversation. Dock diagnostics instead of covering ports. |
| Screenshot 2: account menu | Small anchored menu with rounded boundary, subtle shadow, divided groups, leading icons, text and shortcut hints | Use this treatment for contextual menus; do not add account/billing/social features. |
| Screenshot 3: settings | Category/search navigation; constrained reading width; large page heading; grouped settings with separators; labels and help on left, values on right | Use this pattern for application settings, with denser inspector rows in the editor. |

These are visual observations, not proof that Codex passes accessibility or task-efficiency tests. The screenshots remain conversation attachments; temporary clipboard paths are not project dependencies, and personal information was not copied into repository image assets.

The [official settings documentation](https://learn.chatgpt.com/docs/reference/settings) confirms configurable appearance and keyboard shortcuts. This matters because a screenshot is one appearance configuration, not the product's universal palette. The [official project documentation](https://learn.chatgpt.com/docs/projects?surface=app) describes project/chat navigation; its content model differs from an AV project. Neither source establishes internal Codex design tokens.

## Critical adaptation
The laboratory needs persistent time controls, selectable ports, dense object properties and causal diagnostics. Large conversational whitespace would reduce usable engineering space. Faint text and hidden actions would reduce discoverability. A second navigation rail is unnecessary until a real set of global destinations exists. Selection, signal family and runtime status need different visual channels; blue alone cannot represent all three.

Use a neutral light shell, a restrained blue accent and consistent rounded controls, but increase text and interactive-boundary contrast. Keep canvas navigation stable across views. Give menus elevation; avoid repeated shadows on docked inspector rows. Reference exact behavior from Phase 03/05/09 rather than inventing simulation rules in DESIGN.md.

## Verification basis
Use [W3C text contrast guidance](https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html) for 4.5:1 normal-text contrast and [non-text contrast guidance](https://www.w3.org/WAI/WCAG22/Understanding/non-text-contrast.html) for 3:1 essential control/state cues. These are project targets, not a claim of desktop WCAG certification. Keyboard, scaling, focus and canvas interactions still require Phase 01 mockups and later application checks.

When implementation is authorized, map the design baseline into shared Avalonia resources/styles, consistent with [Avalonia styling documentation](https://docs.avaloniaui.net/docs/styling/styles); no web runtime or CSS dependency is implied by portable token notation.

## Resulting document strategy
DESIGN.md uses the draft's token/prose structure with project extensions in subsections: agent contract, component state behavior, AV rules and a review matrix. Numerical values are chosen baseline defaults for mockups, not sampled Codex constants. Evidence and source research stay here so agents need not reload them for every small UI task. Phase 01 must test the baseline and record changes; visual approval and product completion are not implied by this study.
