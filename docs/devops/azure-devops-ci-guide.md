# Azure DevOps CI guide

`pipelines/azure-pipelines.yml` is the Microsoft-hosted CI definition. It defaults to `ubuntu-24.04`, SDK `10.0.404`, Release, and API port `5233`; these are pipeline variables that can be changed deliberately. The SDK task installs the configured version and a following check fails if `dotnet --version` does not match it. Keep the `dotnetSdkVersion` variable aligned with `global.json`.

## Pipeline setup

1. In Azure DevOps, create a pipeline from the existing repository and select **Existing Azure Pipelines YAML file**.
2. Set the path to `/pipelines/azure-pipelines.yml` and select the repository's `main` branch for initial setup.
3. Run the pipeline once and inspect the Tests and Artifacts tabs.
4. For Azure Repos Git, configure a build-validation branch policy on `main`; YAML `pr` triggers are supported for GitHub repositories, while Azure Repos PR validation is controlled by branch policies.
5. Set artifact retention in the organization/project pipeline retention settings. Pipeline Artifact retention is governed by those settings rather than a per-artifact YAML property.

The pipeline uses hosted Linux agents and requires no Azure subscription, service connection, variable group, or deployment credential. It restores, builds, runs all four local test categories, publishes TRX test runs, and emits category-specific artifacts. AI providers are disabled for the API test host; no external AI or deployment endpoint is called.

Reusable step templates live in `pipelines/templates/`: SDK setup, restore/build, test execution, test publication, and artifact publication. The templates stay within one job so compiled Release outputs and generated reports are available without publishing/re-downloading build binaries.

Do not add secrets to YAML. If a future pipeline needs credentials, use an approved secure variable group or service connection, and keep deployment in a separate, explicitly approved CD stage.
