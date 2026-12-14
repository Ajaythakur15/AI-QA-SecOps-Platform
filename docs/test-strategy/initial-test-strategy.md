# Initial test strategy

## Objectives

Verify deterministic requirement-analysis behavior, Domain invariants, and the HTTP boundary without external providers or persistence. Keep tests repeatable and independent of execution order.

## Frameworks and style

- NUnit is the test framework.
- NSubstitute replaces `IAiProvider` and the OpenAI transport at unit boundaries. The deterministic analyzer has no collaborators, so those tests instantiate the real `RequirementAnalyzer`.
- Use Arrange, Act, Assert sections and descriptive names in the form `Method_WhenCondition_ExpectedResult`.
- Assert on structured fields and issue codes, not on serialized JSON or broad placeholder text.

## Current coverage

The initial suite covers:

- Valid analysis and correct `RequirementAnalysisResult` fields.
- Multiple acceptance criteria, preserving order and assigning positions.
- Null and empty acceptance-criteria collections, which the model supports as empty collections.
- Empty, whitespace, and null title/description values rejected by the Domain model.
- Null or blank acceptance-criteria entries rejected by the Domain model.
- Null analyzer input and an already-cancelled token.
- Generated non-empty requirement IDs and UTC `CreatedAtUtc` timestamps.

The Domain constructor enforces title and description invariants before an invalid Requirement can reach the analyzer. The analyzer also retains defensive required-field checks for invalid states introduced by future persistence/deserialization paths.

## Test organization

- `tests/AIQASecOps.UnitTests/Domain`: model invariants and value boundaries.
- `tests/AIQASecOps.UnitTests/Application`: analyzer behavior and result shape.
- `tests/AIQASecOps.UnitTests/Infrastructure`: future adapter tests; use substitutes/fakes at external boundaries where useful.
- `tests/AIQASecOps.IntegrationTests`: `WebApplicationFactory<Program>` tests use the real API, DI registrations, use case, and deterministic analyzer. They cover success/response shape, DI execution, missing and oversized fields, collection limits, criterion limits, null criteria, and malformed JSON.
- `tests/AIQASecOps.UnitTests/AI`: tests shared validation, orchestration, output schema/business validation, provider JSON parsing, cancellation, timeout, provider failure, refusal, incomplete output, and missing configuration. Tests use fake transport responses and never call OpenAI.

The unit test project references Application, Domain, and Infrastructure to directly test its adapter seam. The integration test project references API and uses ASP.NET Core's in-process test host; it does not mock the deterministic analyzer.

## Running tests

From the repository root:

```powershell
dotnet test AIQASecOps.sln
```

For focused runs:

```powershell
dotnet test tests/AIQASecOps.UnitTests/AIQASecOps.UnitTests.csproj --filter FullyQualifiedName~RequirementAnalyzerTests
dotnet test tests/AIQASecOps.UnitTests/AIQASecOps.UnitTests.csproj --filter FullyQualifiedName~RequirementTests
dotnet test tests/AIQASecOps.IntegrationTests/AIQASecOps.IntegrationTests.csproj
dotnet test tests/AIQASecOps.UnitTests/AIQASecOps.UnitTests.csproj --filter FullyQualifiedName~AIQASecOps.UnitTests.AI
```

## Next coverage steps

1. Add tests for additional Application use case outcomes and validation codes.
2. Extend HTTP integration coverage when endpoint contracts or security controls change.
3. Keep AI tests deterministic and offline; add a separately managed live-provider smoke test only when a real API credential is explicitly available.
4. Add Infrastructure tests for persistence mapping, retries, and secret/configuration handling without real credentials.
5. Keep end-to-end tests separate from unit tests and run external-service scenarios only in explicitly configured test environments.

## AI output quality evaluation

The deterministic evaluation tests and local workflow are documented in [ai-output-evaluation-strategy.md](ai-output-evaluation-strategy.md). They include scoring, missing coverage, reviewer classifications, numeric assumption checks, and the five-case human-authored golden dataset. The evaluation endpoint uses no AI provider.
