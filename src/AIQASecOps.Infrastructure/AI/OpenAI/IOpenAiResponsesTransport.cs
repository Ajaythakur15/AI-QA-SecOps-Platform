namespace AIQASecOps.Infrastructure.AI.OpenAI;

public interface IOpenAiResponsesTransport
{
    Task<OpenAiTransportResponse> CreateStructuredResponseAsync(
        string systemInstructions,
        string userInput,
        string model,
        string schemaName,
        BinaryData jsonSchema,
        int maximumOutputTokens,
        CancellationToken cancellationToken);
}
