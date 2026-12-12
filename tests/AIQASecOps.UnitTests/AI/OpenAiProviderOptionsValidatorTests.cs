using AIQASecOps.Infrastructure.AI.OpenAI;

namespace AIQASecOps.UnitTests.AI;

public sealed class OpenAiProviderOptionsValidatorTests
{
    [Test]
    public void Validate_WhenProviderIsEnabledWithoutCredentialsOrModel_ReportsMissingConfiguration()
    {
        var validator = new OpenAiProviderOptionsValidator();
        var options = new OpenAiProviderOptions { Enabled = true };

        var result = validator.Validate(null, options);

        Assert.Multiple(() =>
        {
            Assert.That(result.Failed, Is.True);
            var failures = string.Join(" ", result.Failures ?? []);
            Assert.That(failures, Does.Contain("OPENAI_API_KEY"));
            Assert.That(failures, Does.Contain("Model"));
        });
    }
}
