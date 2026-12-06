var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(new SubmissionStorage(builder.Configuration["DataPath"] ?? "data"));
var app = builder.Build();
app.MapGet("/health", () => Results.Ok());
app.MapPost("/submissions", async (
    IFormFile file,
    HttpRequest request,
    SubmissionStorage storage,
    CancellationToken ct) =>
{
    var form = await request.ReadFormAsync(ct);
    var student = form["student"].ToString();
    var assignment = form["assignment"].ToString();
    if (string.IsNullOrWhiteSpace(student) || string.IsNullOrWhiteSpace(assignment) || student.Length > 200 || assignment.Length > 100 || file.Length > 10 * 1024 * 1024){
        return Results.BadRequest(new{error = "Invalid submission metadata."});
    }
    return Results.Ok(
        await storage.SaveAsync(
            student,
            assignment,
            file,
            ct
        )
    );
}).DisableAntiforgery();
app.MapGet("/submissions/{id:guid}", async (
    Guid id,
    SubmissionStorage storage,
    CancellationToken ct) => 
{
    var submission = await storage.FindAsync(id, ct);
    return submission is not null ? Results.Ok(submission) : Results.NotFound();
});
app.MapGet("/artifacts/{id:guid}", async (
    Guid id,
    SubmissionStorage storage,
    CancellationToken ct) =>
{
    var submission = await storage.FindAsync(id, ct);
    return submission is not null ? Results.File( storage.ArtifactPath(id), "application/octet-stream", submission.FileName) : Results.NotFound();
});
app.Run();