# API test traceability

Each API test can use `ApiTraceabilityAttribute`:

```csharp
[ApiTraceability("REQ-LOGIN-001", "AC-001", "TC-001", "Positive", "High")]
public async Task Analyze_valid_requirement_returns_response_contract() { /* ... */ }
```

The attribute records requirement ID, acceptance-criteria ID, Task 8 manual test-case ID, API test method, test type, and priority. Each HTTP request report includes that mapping when the current NUnit method declares it. The run summary also records outcomes by test name and sanitized HTTP method, path, response status, duration, and response details.

IDs are explicit metadata, not inferred coverage. For Task 8 generated drafts, copy the IDs from the reviewed response and confirm the acceptance-criteria relationship before attaching or changing the attribute. A successful test does not imply coverage of an unlinked criterion. Reports are stored in ignored `test-results/api-tests/` as timestamped JSON and NUnit XML; TRX can be produced with the VSTest logger.
