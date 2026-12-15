# Page Object Model

The page objects live in `automation/AIQASecOps.Playwright/Pages`.

- `BasePage` wraps an `IPage` and provides async navigation plus current URL.
- `LoginPage` uses accessible `GetByLabel`, `GetByRole`, and `GetByRole(AriaRole.Alert)` locators. It exposes username/password entry, submit, combined login, validation retrieval, and password clearing.
- `HomePage` identifies the welcome heading and logout button by accessible role and name.

Tests use Playwright's locator auto-waiting and the configured default timeout. There are no fixed sleeps or XPath selectors. When the real product UI becomes available, add page objects around its accessible labels, roles, and stable test IDs; keep this isolated fixture for deterministic framework checks.
