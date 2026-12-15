using AIQASecOps.Application.AI.TestDesign;

namespace AIQASecOps.Application.Interfaces;

public interface ITestDesignService
{
    Task<TestDesignOutcome> GenerateAsync(TestDesignRequest? request, CancellationToken cancellationToken = default);
}
