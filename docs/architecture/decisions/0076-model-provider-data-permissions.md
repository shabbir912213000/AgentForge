# ADR 0076 — Data permissions per model provider connection

**Status** — Accepted. Discussion decision 95 selects Option B with basic secret detection and redaction for all providers.

**Later amendments**

- [0134 A12](0134-architecture-audit-resolutions.md#357--publication-safety) · Before publishing, screen all outgoing commits, files and text against source restrictions and the destination audience. Hold if disclosure scope is unknown.

## Decision

The operator configures which categories of project data each hosted model provider connection may receive. Apply the same settings to every agent using that connection. Check the provider's data policy before enabling real project data.

Start with separate permissions for ticket descriptions, ticket comments, source code, internal documentation, attachments, and build or application logs. Withhold categories without an explicit grant. Credentials and secrets are always excluded from model input. The operator cannot enable them as a category.

## Responsibilities and handoff

1. The Access Gateway checks the agent's [permission to retrieve evidence](0066-knowledge-access-and-retention.md). Permission to read a source grants no permission to share it with a model.
2. The runtime assembles context with source and category information. Before each model request, the Gateway applies the selected connection's current policy to the complete input, including tool results, previous messages and derived summaries. Preserve restrictions when content is copied. For example, a code excerpt in an allowed ticket comment still requires permission to send source code.
3. Exclude disallowed content. Apply basic secret detection and redaction to the remaining input for every provider. Remove known credentials before assembling context and redact detected values such as tokens, private keys and passwords in connection strings. Withhold content that cannot be safely separated or inspected. Never send unchecked input if screening fails.
4. Report relevant gaps and their effect on the task. Record the connection, categories withheld and reason in the access audit without recording secret values or sensitive payloads. Apply the [readiness policy](0059-analyzer-readiness.md) to the remaining evidence. A missing mandatory prerequisite cannot yield a passing verdict.

## Example and consequences

The Analyzer can read a ticket and its repository. Its model connection allows ticket descriptions and logs but excludes source code. The runtime omits the source excerpt and masks a token in the log before submission. If the available evidence cannot establish the current behavior, the console explains which evidence was withheld and why it matters.

Connection-level settings reduce repeated configuration. Basic detection can miss unfamiliar secrets or mask useful text. More advanced personal data detection and classification remain deferred. When essential evidence is withheld, [model selection](0077-intelligent-model-selection.md) can consider another approved destination under its own data policy.
