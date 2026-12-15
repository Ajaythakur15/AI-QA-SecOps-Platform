using AIQASecOps.Api.Endpoints;
using AIQASecOps.Application.Services.TestDesign;
using AIQASecOps.Application.Interfaces;
using AIQASecOps.Application;
using AIQASecOps.Application.Services;
using AIQASecOps.Api.ExceptionHandling;
using AIQASecOps.Application.AI;
using AIQASecOps.Application.AI.QualityEvaluation;
using AIQASecOps.Application.Services.QualityEvaluation;
using AIQASecOps.Infrastructure.AI.OpenAI;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddScoped<IRequirementAnalyzer, RequirementAnalyzer>();
builder.Services.AddScoped<IRequirementAnalysisUseCase, RequirementAnalysisUseCase>();
builder.Services.AddScoped<IRequirementIntelligenceService, RequirementIntelligenceService>();
builder.Services.AddScoped<IAiQualityEvaluationService, AiQualityEvaluationService>();
builder.Services.AddScoped<ITestDesignService, TestDesignService>();
builder.Services.AddRequirementIntelligence(builder.Configuration);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = RequirementAnalysisLimits.MaximumRequestBodyBytes);

var app = builder.Build();
app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!app.Environment.IsDevelopment() || app.Urls.Any(address => Uri.TryCreate(address, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps))
{
    app.UseHttpsRedirection();
}
app.MapRequirementEndpoints();
app.MapRequirementIntelligenceEndpoints();
app.MapAiQualityEvaluationEndpoints();
app.MapTestDesignEndpoints();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast = Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

app.Run();

public partial class Program;

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}


