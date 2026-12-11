namespace AIQASecOps.Domain.Models;

public sealed class Requirement
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public string Title { get; private set; }

    public string Description { get; private set; }

    public List<string> AcceptanceCriteria { get; private set; } = [];

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    public Requirement(
        string title,
        string description,
        IEnumerable<string>? acceptanceCriteria = null)
    {
        Title = RequireText(title, nameof(title));
        Description = RequireText(description, nameof(description));

        var criteria = acceptanceCriteria?.ToList() ?? [];
        if (criteria.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException(
                "Acceptance criteria cannot contain null, empty, or whitespace values.",
                nameof(acceptanceCriteria));
        }

        AcceptanceCriteria = criteria;
    }

    private static string RequireText(string value, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(value, parameterName);

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value cannot be empty or whitespace.", parameterName);
        }

        return value;
    }
}
