using Microsoft.AspNetCore.Mvc;
using Contracts;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpClient("store", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["StoreUrl"] ?? "http://localhost:8081");
    client.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddHttpClient("build", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["BuildUrl"] ?? "http://localhost:8082");
    client.Timeout = TimeSpan.FromSeconds(30);
});
var app = builder.Build();
app.UseSwagger();
app.UseSwaggerUI();
app.MapGet("/health", () => Results.Ok()).WithSummary("Check API Gateway availability").Produces(200);
app.MapPost("/submissions", async (
    IFormFile file,
    [FromForm] string student,
    [FromForm] string assignment,
    IHttpClientFactory factory,
    CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(student) || string.IsNullOrWhiteSpace(assignment) || file.Length > 10 * 1024 * 1024){
        return Results.BadRequest(new {error = "Student, assignment and file up to 10 MB required"});
    }
    Submission submission;
    try
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(student),"student");
        form.Add(new StringContent(assignment),"assignment");
        form.Add(new StreamContent(file.OpenReadStream()),"file",file.FileName);
        using var response = await factory.CreateClient("store").PostAsync("/submissions", form, ct);
        if (!response.IsSuccessStatusCode){
            return await Forward(response, "Store", ct);
        }
        submission = await response.Content.ReadFromJsonAsync<Submission>(ct) ?? throw new HttpRequestException("Missing submission");
    }
    catch (HttpRequestException)
    {
        return Results.Problem("File Storing Service unavailable",statusCode: 503);
    }
    catch (OperationCanceledException)
        when (!ct.IsCancellationRequested){
        return Results.Problem("File Storing Service timed out",statusCode: 504);
    }
    return await Analyze(submission.Id, factory, ct);
}).DisableAntiforgery().WithSummary("Submit homework for analysis").Produces<BuildReport>(200).Produces(400).Produces(413).Produces(502).Produces(503).Produces(504);
app.MapPost("/submissions/{id:guid}/analyze", (
    Guid id,
    IHttpClientFactory factory,
    CancellationToken ct) =>
{
    return Analyze(id, factory, ct);
}).WithSummary("Repeat submission analysis").Produces<BuildReport>(200).Produces(404).Produces(502).Produces(503).Produces(504);

app.MapGet("/reports/{id:guid}", (
    Guid id,
    IHttpClientFactory factory,
    CancellationToken ct) =>
{
    return Get($"/reports/{id}", factory, ct);
}).WithSummary("Get build report by submission ID").Produces<BuildReport>(200).Produces(404).Produces(502).Produces(503).Produces(504);

app.MapGet("/assignments/{assignment}/reports", (
    string assignment,
    IHttpClientFactory factory,
    CancellationToken ct) =>
{
    return Get($"/assignments/{Uri.EscapeDataString(assignment)}/reports",factory,ct);
}).WithSummary("Get assignment reports and statistics").Produces<AssignmentSummary>(200).Produces(502).Produces(503).Produces(504);
app.Run();
static async Task<IResult> Analyze(Guid id, IHttpClientFactory factory, CancellationToken ct){
    try
    {
        using var response = await factory.CreateClient("build").PostAsync($"/reports/{id}", null, ct);
        return await Forward(response, "Build", ct, id);
    }
    catch (HttpRequestException)
    {
        return Results.Json(new {error = "Build Service unavailable; retry analysis using submissionId",submissionId = id}, statusCode: 503);
    }
    catch (OperationCanceledException)
        when (!ct.IsCancellationRequested){
        return Results.Json(new {error = "Build Service timed out; retry analysis using submissionId",submissionId = id}, statusCode: 504);
    }
}

static async Task<IResult> Get(
    string path,
    IHttpClientFactory factory,
    CancellationToken ct)
{
    try
    {
        using var response = await factory.CreateClient("build").GetAsync(path, ct);
        return await Forward(response, "Build", ct);
    }
    catch (HttpRequestException)
    {
        return Results.Problem("Build Service unavailable",statusCode: 503);
    }
    catch (OperationCanceledException)
        when (!ct.IsCancellationRequested){
        return Results.Problem("Build Service timed out",statusCode: 504);
    }
}

static async Task<IResult> Forward(HttpResponseMessage response,string service,CancellationToken ct,Guid? id = null){
    var body = await response.Content.ReadAsStringAsync(ct);
    var status = (int)response.StatusCode;
    if (!response.IsSuccessStatusCode){
        return Results.Json(new {error = $"{service} returned HTTP {status}",detail = status < 500 || status is 503 or 504 ? body : null, submissionId = id}, statusCode: status >= 500 && status is not (503 or 504) ? 502 : status);
    }
    return Results.Content(body,"application/json",statusCode: status);
}