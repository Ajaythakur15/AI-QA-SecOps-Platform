using System.Text.Json;

namespace AIQASecOps.UnitTests.AI;

public sealed class GoldenQaDatasetTests
{
    [Test]
    public void GoldenDataset_ContainsFiveHumanAuthoredRequirementsAndExpectedReviewCategories()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "golden-qa-dataset.json")));
        var records = document.RootElement.EnumerateArray().ToArray();
        var expectedIds = new HashSet<string>(StringComparer.Ordinal)
        {
            "user-login-security", "password-reset", "user-registration", "payment-processing", "file-upload-validation"
        };

        Assert.That(records, Has.Length.EqualTo(5));
        foreach (var record in records)
        {
            Assert.That(expectedIds.Remove(record.GetProperty("id").GetString()!), Is.True);
            Assert.That(record.GetProperty("description").GetString(), Is.Not.Empty);
            Assert.That(record.GetProperty("acceptanceCriteria").GetArrayLength(), Is.GreaterThan(0));
            var expected = record.GetProperty("expected");
            foreach (var property in new[]
            {
                "functionalCoverage", "negativeScenarios", "boundaryScenarios",
                "baClarificationQuestions", "securityConcerns", "knownUnspecifiedBusinessRules"
            })
            {
                Assert.That(expected.GetProperty(property).GetArrayLength(), Is.GreaterThan(0), $"{record.GetProperty("id").GetString()} is missing {property}.");
            }
        }

        Assert.That(expectedIds, Is.Empty);
    }
}
