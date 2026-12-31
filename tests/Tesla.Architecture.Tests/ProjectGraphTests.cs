using System.Xml.Linq;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace Tesla.Architecture.Tests;

public sealed class ProjectGraphTests
{
    private static readonly Dictionary<string, string[]> ExpectedProjectReferences = new(StringComparer.Ordinal)
    {
        ["Tesla.Abstractions"] = [],
        ["Tesla.Auth"] = ["Tesla.Abstractions"],
        ["Tesla.FleetApi"] = ["Tesla.Abstractions"],
        ["Tesla.Telemetry"] = ["Tesla.Abstractions"],
        ["Tesla.Telemetry.Server"] = ["Tesla.Abstractions", "Tesla.Telemetry"],
        ["Tesla.Extensions.DependencyInjection"] = ["Tesla.Abstractions", "Tesla.Auth", "Tesla.FleetApi"],
        ["Tesla.Testing"] = ["Tesla.Abstractions", "Tesla.Auth", "Tesla.FleetApi"],
    };

    [Test]
    public async Task Library_Projects_Match_Expected_Reference_Graph()
    {
        string src = FindSrcRoot();
        foreach ((string project, string[] expected) in ExpectedProjectReferences)
        {
            string csproj = Path.Combine(src, project, project + ".csproj");
            await Assert.That(File.Exists(csproj)).IsTrue();
            string[] actual = ReadProjectReferences(csproj);
            await Assert.That(actual).IsEquivalentTo(expected);
        }
    }

    [Test]
    public async Task Core_Packages_Do_Not_Reference_GoogleProtobuf()
    {
        string src = FindSrcRoot();
        foreach (string project in new[] { "Tesla.Abstractions", "Tesla.Auth", "Tesla.FleetApi" })
        {
            string text = await File.ReadAllTextAsync(Path.Combine(src, project, project + ".csproj")).ConfigureAwait(false);
            await Assert.That(text.Contains("Google.Protobuf", StringComparison.Ordinal)).IsFalse();
        }
    }

    [Test]
    public async Task Solution_Does_Not_Contain_A_Commands_Package()
    {
        string src = FindSrcRoot();
        await Assert.That(Directory.Exists(Path.Combine(src, "Tesla.Commands"))).IsFalse();
    }

    private static string[] ReadProjectReferences(string csproj)
    {
        XDocument document = XDocument.Load(csproj);
        return document.Descendants("ProjectReference")
            .Select(static e => Path.GetFileNameWithoutExtension((string?)e.Attribute("Include") ?? string.Empty))
            .Where(static n => n.Length > 0)
            .OrderBy(static n => n, StringComparer.Ordinal)
            .ToArray();
    }

    private static string FindSrcRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "src");
            if (Directory.Exists(candidate) && File.Exists(Path.Combine(directory.FullName, "Tesla.slnx")))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not locate Tesla.slnx from the test output directory.");
    }
}
