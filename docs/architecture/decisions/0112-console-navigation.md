# ADR 0112 — Console navigation and onboarding

**Status** — Accepted. Discussion decisions 215–220.

Give the operator a quick way to find decisions and inspect work across projects while keeping changes scoped to their intended targets. Start with a private single-operator console. Require an authenticated boundary before remote or multi-user access.

## 215 — Landing page

Home opens on decisions and activity. Put urgent issues, items needing the operator, active work and recent outcomes in that order. Offer Inbox or a saved view as the preferred landing page. Include Chat as a choice only after [qualification](0133-delivery-milestones.md#chat-qualification) and enablement.

A returning operator sees what changed since the last visit. An empty installation shows setup and a short welcome. Showing an item never marks it resolved.

## 216 — Navigation

Organize the console into Home, Inbox, Operations, Workflows, Agents, Insights and Settings. Keep search available everywhere. Once enabled, Chat is accessible from every section.

Operations shows tickets, runs, queues, PRs and schedule activity. Workflows defines stages, routing, policies and versions. Link each run to its exact definition and each definition to its runs. Keep spending and comparisons under Insights.

## 217 — Project scope

Keep project scope visible. Allow All projects for monitoring. Default a new change to the current project only when the target is unambiguous. Label installation-wide settings explicitly.

An aggregate view never implies permission to change everything. Show affected project names and counts before cross-project actions.

## 218 — Search and saved views

Provide searchable, linkable views. Search permitted tickets, agents, runs, workflows, artifacts and settings by name or identifier. Support saved filters, columns, sorting, bookmarks and keyboard access.

Start with indexed fields and plain filters. Recheck access when resolving a link. Keep evidence text, secrets and sensitive filters out of URLs.

## 219 — Device support and accessibility

Design for desktop and smaller screens. Use resizable panels on desktop and one focused view at a time on mobile. Offer keyboard navigation, clear focus, screen-reader labels, text statuses, system theme and reduced motion.

Support chat, inspection and approvals on both. Stack wide diffs with full details available before confirmation. Avoid separate mobile application work initially.

## 220 — Guided setup

Guide setup with a resumable checklist. Connect a tracker, select a project, map repositories, configure model access, assign agent permissions, preview filters and run read-only discovery.

Verify each connection with a scoped check. Offer fictional examples when credentials are missing. Skip optional steps and show which capabilities remain unavailable. Never enable schedules merely because setup succeeded.
