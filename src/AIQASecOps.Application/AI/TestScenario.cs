namespace AIQASecOps.Application.AI;

public sealed record TestScenario(
    string ScenarioTitle,
    string Description,
    string ExpectedOutcome,
    ScenarioPriority Priority);
