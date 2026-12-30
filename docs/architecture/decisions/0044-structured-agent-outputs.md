# ADR 0044 — Fully structured agent outputs

**Status** — Accepted. Option A requires a versioned, language-independent schema for every agent output. The [Analyzer contract](0060-analysis-contracts.md) defines required content and validation. Use [JSON and JSON Schema](0100-assignment-contracts.md) with [layered validation and bounded correction](0105-contract-validation.md). Concrete field definitions remain implementation details.

## Decision

Each agent returns a typed result for its assigned task. The schema defines the fields, allowed values, required information and relationships among fields. It covers the entire result, including explanations, findings, assumptions, unresolved questions and evidence references where applicable. There is no separate free-form report.

An explanation can be text in a defined field. The Orchestrator reads explicit fields for decisions and conditions. It never has to infer a verdict from that text. The console can render readable reports from the same validated data. Large supporting artifacts remain in storage behind typed references.

## Handoff and failure behavior

1. AgentForge identifies the expected output type and schema version for the operation. The agent returns its result with references to the inputs and evidence it used.
2. AgentForge checks [schema compatibility](0043-artifact-compatibility.md), validates the result and verifies the required references. A malformed or contradictory result fails the attempt. Preserve the validation errors and follow the bounded retry and escalation policy.
3. AgentForge applies [controlled acceptance](0041-controlled-result-acceptance.md) to valid submissions. A structurally valid result still needs current evidence and applicable authorization before it can advance work.

## Example

An Implementation Analyzer reports `NeedsClarification`. The contract requires at least one question with the unresolved decision and the evidence already checked. If the list is empty, AgentForge reports a validation error. If the result is valid and accepted, the Orchestrator can start the clarification wait and the console can display the questions directly.

## Consequences

The same fields support routing, operator inspection and comparisons across runs. Each new kind of information requires an explicit place in the contract, so schema maintenance and compatibility testing become part of agent development.
