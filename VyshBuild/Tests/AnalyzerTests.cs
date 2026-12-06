using System.IO.Compression;
using System.Text;
using Xunit;
public class AnalyzerTests{
    private readonly BuildAnalyzer analyzer = new();
    [Theory]
    [InlineData("Program.cs", "Console.WriteLine(42);", true)]
    [InlineData("Program.cs", "class Program { static void Main() {} }", true)]
    [InlineData("Program.cs", "", false)]
    [InlineData("Program.cs", "// Console.WriteLine(42);", false)]
    [InlineData("README.md", "Console.WriteLine(42);", false)]
    [InlineData("broken.zip", "not zip", false)]
    public void ChecksSingleFile(string name,string content,bool expected){
        var checks = analyzer.Analyze(name,Encoding.UTF8.GetBytes(content));
        Assert.Equal(expected,checks.All(c => c.Passed));
    }
    [Theory]
    [InlineData(true, true, true)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    public void ChecksZip(bool project,bool source,bool expected){
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream,ZipArchiveMode.Create,true)){
            if (project){
                Write(zip,"App.csproj","<Project Sdk=\"Microsoft.NET.Sdk\" />");
            }
            if (source){
                Write(zip,"Program.cs","Console.WriteLine(42);");
            }
        }
        var checks = analyzer.Analyze("app.zip",stream.ToArray());
        Assert.Equal(expected,checks.All(c => c.Passed));
    }
    private static void Write(ZipArchive archive, string name, string content){
        using var writer = new StreamWriter(archive.CreateEntry(name).Open());
        writer.Write(content);
    }
}