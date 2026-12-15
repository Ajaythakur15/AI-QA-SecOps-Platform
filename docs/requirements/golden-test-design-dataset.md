# Golden Test Design Dataset

The machine-readable, human-authored dataset is `golden-test-design-dataset.json`. It defines five domains and gives each criterion a stable `AC-nnn` identifier. Every expected traceability row maps a scenario to one acceptance criterion. The expected scenario categories include positive, negative, boundary, and security cases. Unspecified product rules remain questions instead of test expectations.

The login scenario explicitly requires separate checks for empty username, empty password, both empty, response secrecy, and repeated-attempt monitoring. The dataset deliberately does not set attempt counts, lockout time, MFA, or session duration. Password-reset, registration, payment, and upload rules likewise leave expiry, password policy, idempotency, size/type limits, and retention for BA decisions.

To extend the dataset, add a requirement, stable criterion IDs, scenario categories, questions, unspecified rules, and at least one explicit traceability link for each criterion. Keep expected business behavior authored by a human.
