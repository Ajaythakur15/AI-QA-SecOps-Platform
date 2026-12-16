namespace AIQASecOps.ApiTests.TestData;

public static class RequirementPayloads
{
    public static object Valid(string? title = null, string? description = null, IReadOnlyList<string?>? criteria = null) => new
    {
        title = title ?? $"API login requirement {Guid.NewGuid():N}",
        description = description ?? "Registered users can log in using valid credentials. Invalid passwords are rejected. Passwords must not be exposed in API responses or application logs.",
        acceptanceCriteria = criteria ?? new[] { "Registered users can log in with valid credentials.", "Invalid passwords are rejected.", "Passwords are never returned in API responses." }
    };

    public static object Evaluation(bool includeNegative = true, bool includeBoundary = true, bool includeSecurityRisk = true,
        bool duplicateScenario = false, bool unsupportedClaim = false) => new
    {
        requirement = new
        {
            title = "User Login Security",
            description = "Registered users can log in with valid credentials. Invalid passwords are rejected. Password values must not be returned in responses.",
            acceptanceCriteria = new[] { "Registered users can log in with valid credentials.", "Invalid passwords are rejected.", "Passwords are never returned in API responses." }
        },
        analysisResult = Analysis(includeNegative, includeBoundary, includeSecurityRisk, duplicateScenario, unsupportedClaim),
        evaluatedProvider = "Curated API test fixture",
        classificationOverrides = Array.Empty<object>()
    };

    public static object TestDesign() => new
    {
        requirement = new
        {
            title = "User Login Security",
            description = "Registered users can log in with valid credentials. Invalid passwords are rejected. Password values must not be returned in responses.",
            acceptanceCriteria = new[] { "Registered users can log in with valid credentials.", "Invalid passwords are rejected.", "Passwords are never returned in API responses." }
        },
        analysisResult = Analysis(),
        evaluationResult = new
        {
            overallScore = 90,
            passed = true,
            status = "Passed",
            dimensionScores = new[] { new { dimension = "RequirementUnderstanding", score = 15, maximumScore = 15, rationale = "Curated test fixture." } },
            findings = Array.Empty<object>(),
            missingCoverage = Array.Empty<string>(),
            unsupportedClaims = Array.Empty<object>(),
            recommendations = Array.Empty<object>(),
            evaluatedProvider = "Curated API test fixture",
            evaluationTimestampUtc = DateTime.UtcNow
        }
    };

    private static object Analysis(bool includeNegative = true, bool includeBoundary = true, bool includeSecurityRisk = true,
        bool duplicateScenario = false, bool unsupportedClaim = false)
    {
        object[] positive = [new { scenarioTitle = "Successful login", description = "Submit valid registered user credentials.", expectedOutcome = "The user is authenticated.", priority = 2 }];
        object[] negative = includeNegative
            ? [new { scenarioTitle = "Reject invalid password", description = "Submit a valid username and incorrect password.", expectedOutcome = "Authentication is rejected.", priority = 2 }]
            : [];
        object[] boundary = includeBoundary
            ? [new { scenarioTitle = duplicateScenario ? "Successful login" : "Empty credentials", description = "Submit empty username and password fields.", expectedOutcome = "The request is rejected with validation feedback.", priority = 1 }]
            : [];
        object[] functions = unsupportedClaim
            ? [new { statement = "Registered users can log in with valid credentials.", evidenceBasis = 0, sourceExcerpt = "Registered users can log in with valid credentials." },
               new { statement = "An account is locked after exactly 5 failed attempts.", evidenceBasis = 0, sourceExcerpt = "An account is locked after exactly 5 failed attempts." }]
            : [new { statement = "Registered users can log in with valid credentials.", evidenceBasis = 0, sourceExcerpt = "Registered users can log in with valid credentials." }];
        object[] security = includeSecurityRisk
            ? [new { description = "Password values could be exposed in responses or logs.", classification = 2 }]
            : [];
        return new
        {
            requirementSummary = "Registered users can authenticate with valid credentials, and invalid passwords are rejected.",
            functionalRequirements = functions,
            ambiguities = new[] { new { gap = "The retry policy is not specified.", impact = "Lockout behavior cannot be tested without clarification." } },
            baClarificationQuestions = new[] { "What policy should apply after repeated failed attempts?" },
            positiveTestScenarios = positive,
            negativeTestScenarios = includeNegative ? negative : null,
            boundaryTestScenarios = includeBoundary ? boundary : null,
            functionalRisks = new[] { new { description = "Unclear retry policy may produce inconsistent behavior.", classification = 1 } },
            securityRisks = security,
            automationCandidates = new[] { new { candidate = "Verify invalid credentials are rejected", rationale = "The behavior is deterministic with a controlled test identity." } },
            requiresQaReview = true
        };
    }
}

