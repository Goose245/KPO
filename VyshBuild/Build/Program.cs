using System.Net;
using Contracts;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<BuildAnalyzer>();
builder.Services.AddSingleton(new ReportStorage(builder.Configuration["DataPath"] ?? "data"));
builder.Services.AddHttpClient("store", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["StoreUrl"] ?? "http://localhost:8081");
    client.Timeout = TimeSpan.FromSeconds(10);
});
var app = builder.Build();
app.MapGet("/health", () => Results.Ok());
app.MapPost("/reports/{id:guid}", async (
    Guid id,
    IHttpClientFactory factory,
    BuildAnalyzer analyzer,
    ReportStorage storage,
    CancellationToken ct) =>
{
    try
    {
        var client = factory.CreateClient("store");
        using var metadata = await client.GetAsync($"/submissions/{id}",ct);
        if (metadata.StatusCode == HttpStatusCode.NotFound){
            return Results.NotFound();
        }
        metadata.EnsureSuccessStatusCode();
        var submission = await metadata.Content.ReadFromJsonAsync<Submission>(ct) ?? throw new HttpRequestException("Missing submission");
        var bytes = await client.GetByteArrayAsync($"/artifacts/{id}",ct);
        var checks = analyzer.Analyze(submission.FileName,bytes);
        var report = new BuildReport(submission,DateTimeOffset.UtcNow,checks.All(c => c.Passed),checks);
        await storage.SaveAsync(report, ct);
        return Results.Ok(report);
    }
    catch (HttpRequestException)
    {
        return Results.Problem(
            "File Storing Service unavailable or returned an error",
            statusCode: 503
        );
    }
    catch (OperationCanceledException)
        when (!ct.IsCancellationRequested){
        return Results.Problem("File Storing Service timed out",statusCode: 504
        );
    }
});
app.MapGet("/reports/{id:guid}", async (
    Guid id,
    ReportStorage storage,
    CancellationToken ct) =>
{
    var report = await storage.FindAsync(id, ct);
    return report is not null ? Results.Ok(report) : Results.NotFound();
});
app.MapGet("/assignments/{assignment}/reports", async (
    string assignment,
    ReportStorage storage,
    CancellationToken ct) =>
{
    return Results.Ok(await storage.SummarizeAsync(assignment, ct));
});
app.Run();