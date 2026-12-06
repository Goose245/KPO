namespace Contracts;
public record Submission(
    Guid Id,
    string Student,
    string Assignment,
    string FileName,
    DateTimeOffset SubmittedAt
);
public record Check(
    string Name,
    bool Passed,
    string Detail
);
public record BuildReport(
    Submission Submission,
    DateTimeOffset CheckedAt,
    bool IsSuccessful,
    IReadOnlyList<Check> Checks
)
{
    public string Status => IsSuccessful ? "Success" : "Failed";
}
public record AssignmentSummary(
    string Assignment,
    int Total,
    int Successful,
    int Failed,
    IReadOnlyList<BuildReport> Reports
);