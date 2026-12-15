using System.Text.Json;

namespace AIQASecOps.UnitTests.AI;

[TestFixture]
public sealed class GoldenTestDesignDatasetTests
{
    [Test]
    public void Dataset_CoversFiveDomainsAndEveryTraceReferenceIsValid()
    {
        var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "golden-test-design-dataset.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var requirements = document.RootElement.GetProperty("requirements").EnumerateArray().ToArray();

        Assert.That(requirements.Select(item => item.GetProperty("id").GetString()), Is.EquivalentTo(new[]
        {
            "user-login-security", "password-reset", "user-registration", "payment-processing", "file-upload-validation"
        }));
        foreach (var requirement in requirements)
        {
            var criteria = requirement.GetProperty("acceptanceCriteria").EnumerateArray()
                .Select(item => item.GetProperty("id").GetString()).ToHashSet(StringComparer.Ordinal);
            var expected = requirement.GetProperty("expectedScenarios");
            Assert.Multiple(() =>
            {
                Assert.That(expected.GetProperty("positive").GetArrayLength(), Is.GreaterThan(0));
                Assert.That(expected.GetProperty("negative").GetArrayLength(), Is.GreaterThan(0));
                Assert.That(expected.GetProperty("boundary").GetArrayLength(), Is.GreaterThan(0));
                Assert.That(expected.GetProperty("security").GetArrayLength(), Is.GreaterThan(0));
                Assert.That(requirement.GetProperty("clarificationQuestions").GetArrayLength(), Is.GreaterThan(0));
                Assert.That(requirement.GetProperty("knownUnspecifiedRules").GetArrayLength(), Is.GreaterThan(0));
                Assert.That(requirement.GetProperty("traceability").EnumerateArray()
                    .All(link => criteria.Contains(link.GetProperty("acceptanceCriteriaId").GetString()!)), Is.True);
            });
        }
    }
}
