using AIQASecOps.Domain.Models;

namespace AIQASecOps.UnitTests.Domain;

public sealed class RequirementTests
{
    [TestCase("")]
    [TestCase("   ")]
    public void Constructor_WhenTitleIsEmptyOrWhitespace_ThrowsArgumentException(string title)
    {
        // Arrange
        const string description = "A requirement description.";

        // Act
        TestDelegate act = () => { _ = new Requirement(title, description); };

        // Assert
        Assert.Throws<ArgumentException>(act);
    }

    [Test]
    public void Constructor_WhenTitleIsNull_ThrowsArgumentNullException()
    {
        // Arrange
        const string description = "A requirement description.";

        // Act
        TestDelegate act = () => { _ = new Requirement(null!, description); };

        // Assert
        Assert.Throws<ArgumentNullException>(act);
    }

    [TestCase("")]
    [TestCase("   ")]
    public void Constructor_WhenDescriptionIsEmptyOrWhitespace_ThrowsArgumentException(string description)
    {
        // Arrange
        const string title = "User Login";

        // Act
        TestDelegate act = () => { _ = new Requirement(title, description); };

        // Assert
        Assert.Throws<ArgumentException>(act);
    }

    [Test]
    public void Constructor_WhenDescriptionIsNull_ThrowsArgumentNullException()
    {
        // Arrange
        const string title = "User Login";

        // Act
        TestDelegate act = () => { _ = new Requirement(title, null!); };

        // Assert
        Assert.Throws<ArgumentNullException>(act);
    }

    [Test]
    public void Constructor_WhenAcceptanceCriteriaAreNull_InitializesAnEmptyCollection()
    {
        // Arrange and Act
        var requirement = new Requirement("User Login", "Secure login.", acceptanceCriteria: null);

        // Assert
        Assert.That(requirement.AcceptanceCriteria, Is.Not.Null);
        Assert.That(requirement.AcceptanceCriteria, Is.Empty);
    }

    [Test]
    public void Constructor_WhenAcceptanceCriteriaAreEmpty_InitializesAnEmptyCollection()
    {
        // Arrange and Act
        var requirement = new Requirement("User Login", "Secure login.", []);

        // Assert
        Assert.That(requirement.AcceptanceCriteria, Is.Not.Null);
        Assert.That(requirement.AcceptanceCriteria, Is.Empty);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("  ")]
    public void Constructor_WhenAcceptanceCriterionIsNullOrBlank_ThrowsArgumentException(string? criterion)
    {
        // Arrange
        var acceptanceCriteria = new[] { criterion! };

        // Act
        TestDelegate act = () => { _ = new Requirement("User Login", "Secure login.", acceptanceCriteria); };

        // Assert
        Assert.Throws<ArgumentException>(act);
    }

    [Test]
    public void Constructor_WhenRequirementIsCreated_AssignsIdAndUtcTimestamp()
    {
        // Arrange
        var beforeCreation = DateTime.UtcNow;

        // Act
        var requirement = new Requirement("User Login", "Secure login.");
        var afterCreation = DateTime.UtcNow;

        // Assert
        Assert.That(requirement.Id, Is.Not.EqualTo(Guid.Empty));
        Assert.That(requirement.CreatedAtUtc.Kind, Is.EqualTo(DateTimeKind.Utc));
        Assert.That(requirement.CreatedAtUtc, Is.InRange(beforeCreation, afterCreation));
    }
}

