using System.Text.Json;
using Contracts;
public sealed class SubmissionStorage(string root){
        public async Task<Submission> SaveAsync(
        string student,
        string assignment,
        IFormFile file,
        CancellationToken ct)
    {
        var submission = new Submission(
            Guid.NewGuid(),
            student.Trim(),
            assignment.Trim(),
            Path.GetFileName(file.FileName.Replace('\\', '/')),
            DateTimeOffset.UtcNow
        );
        var directory = Path.Combine(root, submission.Id.ToString());
        Directory.CreateDirectory(directory);
        try
        {
            await using (var stream = File.Create(Path.Combine(directory, "artifact"))){await file.CopyToAsync(stream, ct);}
            await File.WriteAllTextAsync(
                Path.Combine(directory, "submission.json"),
                JsonSerializer.Serialize(submission),
                ct
            );
            return submission;
        }
        catch
        {
            Directory.Delete(directory, true);
            throw;
        }
    }
    public async Task<Submission?> FindAsync(Guid id, CancellationToken ct){
        var path = Path.Combine(
            root,
            id.ToString(),
            "submission.json"
        );
        return File.Exists(path) ? JsonSerializer.Deserialize<Submission>(await File.ReadAllTextAsync(path, ct)) : null;
    }
    public string ArtifactPath(Guid id){
        return Path.GetFullPath(Path.Combine(root, id.ToString(), "artifact"));
    }
}