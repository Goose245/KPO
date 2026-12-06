using System.Text.Json;
using Contracts;
public sealed class ReportStorage(string root){
    public async Task SaveAsync(BuildReport report,CancellationToken ct){
        Directory.CreateDirectory(root);
        var path = Path.Combine(root,$"{report.Submission.Id}.json");
        var temporary = path + $".{Guid.NewGuid()}.tmp";
        try
        {
            await File.WriteAllTextAsync(temporary,JsonSerializer.Serialize(report),ct);
            File.Move(temporary, path, true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
    public async Task<BuildReport?> FindAsync(Guid id, CancellationToken ct){
        var path = Path.Combine(root, $"{id}.json");
        return File.Exists(path) ? JsonSerializer.Deserialize<BuildReport>(await File.ReadAllTextAsync(path, ct)) : null;
    }
    public async Task<AssignmentSummary> SummarizeAsync(string assignment, CancellationToken ct){
        Directory.CreateDirectory(root);
        var reports = new List<BuildReport>();
        foreach (var path in Directory.EnumerateFiles(root, "*.json")){
            var report = JsonSerializer.Deserialize<BuildReport>(await File.ReadAllTextAsync(path, ct));
            if (report?.Submission.Assignment == assignment){
                reports.Add(report);
            }
        }
        var ordered = reports.OrderByDescending(r => r.Submission.SubmittedAt).ToArray();
        return new AssignmentSummary(assignment, ordered.Length, ordered.Count(r => r.IsSuccessful), ordered.Count(r => !r.IsSuccessful), ordered);
    }
}