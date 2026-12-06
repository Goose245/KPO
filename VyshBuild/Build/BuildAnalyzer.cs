using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Contracts;
public sealed class BuildAnalyzer
{
    public IReadOnlyList<Check> Analyze(string fileName, byte[] bytes){
        var checks = new List<Check>();
        void Add(string name, bool passed, string detail){
            checks.Add(new Check(name, passed, detail));
        }
        Add("NonEmpty", bytes.Length > 0, $"{bytes.Length} bytes");
        if (bytes.Length == 0){
            return checks;
        }
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        Add("Format", extension is ".cs" or ".zip", extension);
        if (extension == ".cs"){
            CheckSources([System.Text.Encoding.UTF8.GetString(bytes)],checks);
        }
        else if (extension == ".zip"){
            try
            {
                using var archive = new ZipArchive(new MemoryStream(bytes),ZipArchiveMode.Read);
                if (archive.Entries.Count > 2000 || archive.Entries.Any(e => e.Length > 20 * 1024 * 1024) || archive.Entries.Sum(e => e.Length) > 40 * 1024 * 1024){
                    Add("ArchiveLimits",false,"Archive exceeds inspection limits");
                    return checks;
                }
                Add("Archive", true, "ZIP directory readable");
                var projects = archive.Entries.Where(e => e.Name.EndsWith(".csproj",StringComparison.OrdinalIgnoreCase)).ToArray();
                Add("Project",projects.Any(e =>XDocument.Parse(Read(e)).Root?.Name.LocalName == "Project"),"Valid project XML required");
                var sources = archive.Entries.Where(e => e.Name.EndsWith(".cs",StringComparison.OrdinalIgnoreCase)&& !e.FullName.Split('/').Any(p => p is "obj" or "bin")).Select(Read).ToArray();
                CheckSources(sources, checks);
            }
            catch (Exception ex) when (
                ex is InvalidDataException or IOException
                or System.Xml.XmlException or NotSupportedException)
            {
                Add( "ArchiveContent",false,"Invalid archive or project XML");
            }
        }
        return checks;
    }
    private static string Read(ZipArchiveEntry entry){
        using var reader = new StreamReader(entry.Open());
        return reader.ReadToEnd();
    }
    private static void CheckSources(string[] sources,List<Check> checks){
        var code = sources.Select(s => Regex.Replace(s, @"/\*[\s\S]*?\*/|//[^\r\n]*", "")).ToArray();
        checks.Add(new Check("Sources",code.Any(s => !string.IsNullOrWhiteSpace(s)),$"{sources.Length} source files"));
        checks.Add(new Check("EntryPoint",code.Any(s => Regex.IsMatch(s, @"\bMain\s*\(|\bConsole\s*\.\s*Write(?:Line)?\s*\(|\bWebApplication\s*\.\s*CreateBuilder\s*\(")),"Recognized Main or common top-level entry point pattern"));
    }
}