# NUnit Skeleton Generation

The application creates C# NUnit source text from validated manual cases; it does not accept model-authored code. Each skeleton includes `NUnit.Framework`, a unique fixture and sanitized descriptive method name, Arrange/Act/Assert sections, the test case ID, linked acceptance criteria, and an explicit TODO failure placeholder. `IsExecutable` is always false until a developer supplies approved fixtures, endpoint/UI details, and assertions.

Automation recommendations state a type (Playwright UI, HttpClient API, database validation, or manual-only), reason, dependencies, missing technical information, and suggested framework. Manual-only cases receive no code skeleton. Generated text is response data only; it is never compiled, loaded, or executed by the platform.

Review and adapt skeletons in the test project after selecting real test fixtures and non-sensitive test data. Do not replace placeholders with real credentials or production selectors.

Each generated placeholder includes an explicit failing NUnit assertion until a developer implements it. This prevents an incomplete skeleton from appearing as a passing test if copied into a test project prematurely.

