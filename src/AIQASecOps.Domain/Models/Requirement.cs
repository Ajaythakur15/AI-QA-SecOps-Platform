using System.Collections.ObjectModel;

namespace AIQASecOps.Domain.Models;

public sealed class Requirement
{
    private readonly ReadOnlyCollection<string> _acceptanceCriteria;

    public Guid Id { get; private set; }

    public string Title { get; private set; }

    public string Description { get; private set; }

    public IReadOnlyList<string> AcceptanceCriteria => _acceptanceCriteria;

    public DateTime CreatedAtUtc { get; private set; }

    public Requirement(
        string title,
        string description,
        IEnumerable<string>? acceptanceCriteria = null)
    {
        var criteria = acceptanceCriteria?.Select(criterion => (string?)criterion).ToList() ?? [];
        var errors = CollectValidationErrors(title, description, criteria);
        if (errors.Count > 0)
        {
            throw CreateArgumentException(errors[0], title, description);
        }

        Id = Guid.NewGuid();
        Title = title;
        Description = description;
        _acceptanceCriteria = new ReadOnlyCollection<string>(criteria.Select(criterion => criterion!).ToList());
        CreatedAtUtc = DateTime.UtcNow;
    }

    public static bool TryCreate(
        string? title,
        string? description,
        IEnumerable<string?>? acceptanceCriteria,
        out Requirement? requirement,
        out IReadOnlyList<RequirementValidationError> validationErrors)
    {
        var criteria = acceptanceCriteria?.ToList() ?? [];
        var errors = CollectValidationErrors(title, description, criteria);
        if (errors.Count > 0)
        {
            requirement = null;
            validationErrors = errors.AsReadOnly();
            return false;
        }

        requirement = new Requirement(title!, description!, criteria);
        validationErrors = Array.Empty<RequirementValidationError>();
        return true;
    }

    private Requirement(string title, string description, List<string?> acceptanceCriteria)
    {
        Id = Guid.NewGuid();
        Title = title;
        Description = description;
        _acceptanceCriteria = new ReadOnlyCollection<string>(acceptanceCriteria.Select(criterion => criterion!).ToList());
        CreatedAtUtc = DateTime.UtcNow;
    }

    private static List<RequirementValidationError> CollectValidationErrors(
        string? title,
        string? description,
        IReadOnlyList<string?> acceptanceCriteria)
    {
        var errors = new List<RequirementValidationError>();

        if (string.IsNullOrWhiteSpace(title))
        {
            errors.Add(new RequirementValidationError(
                "requirement.title.required",
                "title",
                "Title is required."));
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            errors.Add(new RequirementValidationError(
                "requirement.description.required",
                "description",
                "Description is required."));
        }

        for (var index = 0; index < acceptanceCriteria.Count; index++)
        {
            if (string.IsNullOrWhiteSpace(acceptanceCriteria[index]))
            {
                errors.Add(new RequirementValidationError(
                    "requirement.acceptance_criterion.required",
                    $"acceptanceCriteria[{index}]",
                    $"Acceptance criterion at position {index + 1} is required."));
            }
        }

        return errors;
    }

    private static ArgumentException CreateArgumentException(
        RequirementValidationError error,
        string? title,
        string? description)
    {
        if (error.Field == "title" && title is null)
        {
            return new ArgumentNullException(nameof(title), error.Message);
        }

        if (error.Field == "description" && description is null)
        {
            return new ArgumentNullException(nameof(description), error.Message);
        }

        return new ArgumentException(error.Message, error.Field);
    }
}
