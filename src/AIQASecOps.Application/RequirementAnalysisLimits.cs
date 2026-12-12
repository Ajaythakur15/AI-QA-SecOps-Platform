namespace AIQASecOps.Application;

public static class RequirementAnalysisLimits
{
    public const int MaximumTitleLength = 200;
    public const int MaximumDescriptionLength = 10_000;
    public const int MaximumAcceptanceCriteria = 50;
    public const int MaximumAcceptanceCriterionLength = 1_000;
    public const int MaximumRequestBodyBytes = 128 * 1024;
    public const int MaximumIntelligenceOutputFieldLength = 2_000;
    public const int MaximumIntelligenceItemsPerSection = 50;
}
