using AIQASecOps.Application.Services;
using AIQASecOps.Domain.Models;

namespace AIQASecOps.UnitTests.Application;

public sealed class RequirementAnalyzerTests
{
    [Test]
    public async Task AnalyzeAsync_WhenRequirementIsValid_ReturnsStructuredAnalysisResult()
    {
        // Arrange
        var requirement = new Requirement(
            "User Login",
            "Users should be able to log in securely.",
            [
                "Valid users can log in.",
                "Invalid credentials should be rejected.",
                "Passwords must not be exposed."
            ]);
        var analyzer = new RequirementAnalyzer();

        // Act
        var result = await analyzer.AnalyzeAsync(requirement);

        // Assert
        Assert.That(result.RequirementId, Is.EqualTo(requirement.Id));
        Assert.That(result.IsValid, Is.True);
        Assert.That(result.Issues, Is.Empty);
        Assert.That(result.AcceptanceCriteria, Has.Count.EqualTo(3));
        Assert.That(result.AcceptanceCriteria[0].Position, Is.EqualTo(1));
        Assert.That(result.AcceptanceCriteria[0].Text, Is.EqualTo("Valid users can log in."));
        Assert.That(result.AcceptanceCriteria[1].Position, Is.EqualTo(2));
        Assert.That(result.AcceptanceCriteria[1].Text, Is.EqualTo("Invalid credentials should be rejected."));
        Assert.That(result.AcceptanceCriteria[2].Position, Is.EqualTo(3));
        Assert.That(result.AcceptanceCriteria[2].Text, Is.EqualTo("Passwords must not be exposed."));
    }

    [Test]
    public async Task AnalyzeAsync_WhenAcceptanceCriteriaAreNull_ReturnsAnEmptyCriteriaCollection()
    {
        // Arrange
        var requirement = new Requirement("User Login", "Secure login.", acceptanceCriteria: null);
        var analyzer = new RequirementAnalyzer();

        // Act
        var result = await analyzer.AnalyzeAsync(requirement);

        // Assert
        Assert.That(result.IsValid, Is.True);
        Assert.That(result.AcceptanceCriteria, Is.Empty);
    }

    [Test]
    public async Task AnalyzeAsync_WhenAcceptanceCriteriaAreEmpty_ReturnsAnEmptyCriteriaCollection()
    {
        // Arrange
        var requirement = new Requirement("User Login", "Secure login.", []);
        var analyzer = new RequirementAnalyzer();

        // Act
        var result = await analyzer.AnalyzeAsync(requirement);

        // Assert
        Assert.That(result.IsValid, Is.True);
        Assert.That(result.AcceptanceCriteria, Is.Empty);
    }

    [Test]
    public void AnalyzeAsync_WhenRequirementIsNull_ThrowsArgumentNullException()
    {
        // Arrange
        var analyzer = new RequirementAnalyzer();

        // Act
        AsyncTestDelegate act = async () => { await analyzer.AnalyzeAsync(null!); };

        // Assert
        Assert.ThrowsAsync<ArgumentNullException>(act);
    }

    [Test]
    public void AnalyzeAsync_WhenCancellationIsRequested_ThrowsOperationCanceledException()
    {
        // Arrange
        var requirement = new Requirement("User Login", "Secure login.");
        var analyzer = new RequirementAnalyzer();
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();

        // Act
        AsyncTestDelegate act = async () => { await analyzer.AnalyzeAsync(requirement, cancellationSource.Token); };

        // Assert
        Assert.ThrowsAsync<OperationCanceledException>(act);
    }
}

