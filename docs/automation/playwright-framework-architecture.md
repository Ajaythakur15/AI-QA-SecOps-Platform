# Playwright framework architecture

`automation/AIQASecOps.Playwright` is a standalone .NET 10 NUnit project. It depends on the browser automation package and ASP.NET Core shared framework only; it does not reference the API, Application, Domain, or Infrastructure projects. The included loopback-only Kestrel fixture is explicitly labeled as test-only and exercises login UI behavior without a production authentication service.

## Components

- `BrowserFactory` selects Chromium, Firefox, or WebKit and launches headless by default.
- `BrowserContextFactory` creates a fresh isolated context per test, with a fixed viewport and HTTPS certificate checks enabled.
- `BaseTest` owns one fixture, Playwright instance, browser, context, page, and tracing lifecycle per test. Teardown disposes resources in reverse order.
- `LoginTestFixture` serves a local deterministic login page on a temporary loopback port.
- `TestArtifacts` writes a traceability manifest and diagnostics under `test-results/playwright/<UTC date>`.
- `TraceArchiveRedactor` replaces the fixture's deterministic test password in textual trace entries before a trace is retained.

Playwright trace collection intentionally disables screenshots, DOM snapshots, and source files because those may contain user data. A separate failure screenshot is captured after clearing the password input and masking the password field. The default setup captures screenshot and trace only for failed tests; successful tests leave a JSON traceability manifest and no image/trace. The fixture credentials are test data only, are not configuration secrets, and must never be reused against another application.

## Task 8 mapping

Each automated method uses `PlaywrightTraceabilityAttribute` with the reviewed manual test case ID, its acceptance criteria IDs, and a human-readable automation-candidate reference. Each execution manifest records those fields, the method, outcome, browser, safe error, and artifact paths. Task 8 case IDs are assigned within a generated response, so reviewers must copy the actual IDs from the reviewed response when implementing future generated cases. The local login fixture uses illustrative `TC-001` through `TC-005` metadata and golden dataset `AC-001` through `AC-003`; it does not claim that it completed an AI-generated recommendation.

AI-generated NUnit skeletons remain text. This project never loads, compiles, or executes generated source. An engineer reviews the case, acceptance-criteria links, candidate recommendation, data and environment assumptions, then implements a normal reviewed test method and adds the metadata attribute.
