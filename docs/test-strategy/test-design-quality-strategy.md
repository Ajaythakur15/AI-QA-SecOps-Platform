# Test Design Quality Strategy

Unit tests substitute `IAiProvider` and exercise deterministic validation, deduplication, traceability, coverage, clarification propagation, automation classification, NUnit skeleton shape, provider metadata, and cancellation. Integration tests use `WebApplicationFactory` with a local stub provider; tests do not call Ollama, OpenAI, or Azure.

The human-authored golden dataset at `docs/requirements/golden-test-design-dataset.json` covers User Login Security, Password Reset, User Registration, Payment Processing, and File Upload Validation. Tests validate that each record has categorized scenarios, explicit unresolved rules, BA questions, and valid criterion-to-scenario trace links.

Coverage is the ratio of criteria with one or more valid `AC-nnn` links to all criteria. AI-generated but unlinked cases do not count. Duplicate same-type titles are reported and later copies are dropped. Missing preconditions, steps, actions, expected results, and invalid or absent criterion references are reported. A lack of specified expected behavior becomes a BA question; no business threshold is invented.

Run `dotnet test --configuration Release`. Review the generated response manually; scores and generated tests are advisory and are not a release gate.
