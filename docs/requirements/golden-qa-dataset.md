# Golden QA dataset

This small, curated set is written by a human for reviewing requirement-analysis quality. It is not generated from model output and is not used to silently change an evaluation score. The JSON companion file is the source for the documented expected coverage.

## Records

| ID | Requirement type | Key unspecified rules to check |
| --- | --- | --- |
| `user-login-security` | User Login Security | Retry threshold/window, lockout policy, MFA |
| `password-reset` | Password Reset | Token expiry/reuse, password policy, request limits |
| `user-registration` | User Registration | Password policy, verification expiry/resend, rate limits |
| `payment-processing` | Payment Processing | Provider, currencies/limits, idempotency, timeout/retry, refunds |
| `file-upload-validation` | File Upload Validation | Types, size, malware scanning, storage, retention |

Every record contains an original description and acceptance criteria, expected functional coverage, negative and boundary scenarios, BA questions, security concerns, and known unspecified business rules. Expected items are prompts for human review, not a complete oracle; valid analyses can use different wording or additional relevant cases.

## Use

Select a record and submit its requirement to the AI endpoint. Save the AI result, then submit both original input and result to `POST /api/ai/quality/evaluate`. Compare `MissingCoverage`, `UnsupportedClaims`, and reviewer-facing findings with the authored expectations. Do not expect exact phrase matching from the evaluator except where it explicitly reports a source excerpt or unsupported numeric rule.

The current runtime evaluator does not load this file or automatically compare analysis against every dataset expectation. A future dataset runner can add explicit test reporting without turning this small set into an automatic release gate.
