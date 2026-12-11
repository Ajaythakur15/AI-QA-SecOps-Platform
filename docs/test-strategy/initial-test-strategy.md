# Initial test strategy

## Objectives

Verify the deterministic requirement-analysis behavior and the Domain invariants without network calls, AI providers, persistence, or external services. Keep tests repeatable and independent of execution order.

## Frameworks and style

- NUnit is the test framework.
- NSubstitute is available for future tests that need to replace an external boundary. The current analyzer has no collaborators, so its tests instantiate the real `RequirementAnalyzer` rather than add unnecessary mocks.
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

The test project references Application and Domain only, matching the solution dependency rules.

## Running tests

From the repository root:

```powershell
dotnet test AIQASecOps.sln
```

For focused runs:

```powershell
dotnet test tests/AIQASecOps.UnitTests/AIQASecOps.UnitTests.csproj --filter FullyQualifiedName~RequirementAnalyzerTests
dotnet test tests/AIQASecOps.UnitTests/AIQASecOps.UnitTests.csproj --filter FullyQualifiedName~RequirementTests
```

## Next coverage steps

1. Add tests for each new Application service and its validation result codes.
2. Add API integration tests for HTTP 200, HTTP 400 field errors, JSON response shape, and cancellation behavior.
3. When provider abstractions are introduced, test request mapping and failure handling with NSubstitute; keep provider SDK calls outside unit tests.
4. Add Infrastructure tests for serialization, persistence mapping, retries, and secret/configuration handling without real credentials.
5. Keep end-to-end tests separate from unit tests and run external-service scenarios only in explicitly configured test environments.
