using Contracts;
using Xunit;
public class StorageTests{
    [Fact]
    public async Task ReportsPersistAndFilter(){
        var path = Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
        try
        {
            var storage = new ReportStorage(path);
            var first = new Submission(Guid.NewGuid(),"Student","HW3","Program.cs",DateTimeOffset.UtcNow);
            var second = first with{Id = Guid.NewGuid(),Assignment = "HW4"};
            await storage.SaveAsync(
                new BuildReport(first,DateTimeOffset.UtcNow,true,[new Check("Source", true, "OK")]),
                default
            );

            await storage.SaveAsync(
                new BuildReport(second,DateTimeOffset.UtcNow,false,[new Check("Source", false, "Empty")]),
                default
            );
            var reopened = new ReportStorage(path);
            var saved = await reopened.FindAsync(first.Id,default);
            Assert.NotNull(saved);
            Assert.Equal(first.Id, saved!.Submission.Id);
            var summary = await reopened.SummarizeAsync("HW3",default);
            Assert.Equal(1, summary.Total);
            Assert.Equal(1, summary.Successful);
            Assert.Equal(0, summary.Failed);
        }
        finally{
            Directory.Delete(path, true);
        }
    }
}