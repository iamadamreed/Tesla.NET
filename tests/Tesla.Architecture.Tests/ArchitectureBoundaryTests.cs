using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.Loader;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Tesla.Architecture.Tests;

public sealed class ArchitectureBoundaryTests
{
    private static readonly ArchUnitNET.Domain.Architecture SdkArchitecture = new ArchLoader()
        .LoadAssemblies(
            typeof(Tesla.Abstractions.Identifiers.Vin).Assembly,
            typeof(Tesla.Auth.Pkce).Assembly,
            typeof(Tesla.FleetApi.FleetApiClient).Assembly,
            typeof(Tesla.Telemetry.FleetTelemetryConfig).Assembly,
            typeof(Tesla.Extensions.DependencyInjection.TeslaOptions).Assembly,
            typeof(Tesla.Testing.FakeHttpMessageHandler).Assembly)
        .Build();

    private static readonly string[] Ring0Namespaces = ["Tesla.Abstractions"];

    private static readonly string[] Ring1Namespaces =
    [
        "Tesla.Auth",
        "Tesla.FleetApi",
        "Tesla.Telemetry",
    ];

    private static readonly string[] Ring2Namespaces =
    [
        "Tesla.Extensions.DependencyInjection",
        "Tesla.Testing",
    ];

    [Test]
    public async Task Ring0_Assemblies_Must_Not_Depend_On_Ring1_Or_Ring2()
    {
        IObjectProvider<IType> ring0 = TypesIn(Ring0Namespaces);
        IObjectProvider<IType> forbidden = TypesIn([.. Ring1Namespaces, .. Ring2Namespaces]);

        IArchRule rule = Types().That().Are(ring0).Should().NotDependOnAny(forbidden);
        await AssertRuleAsync(rule).ConfigureAwait(false);
    }

    [Test]
    public async Task Ring1_Assemblies_Must_Not_Depend_On_Ring2()
    {
        IObjectProvider<IType> ring1 = TypesIn(Ring1Namespaces);
        IObjectProvider<IType> forbidden = TypesIn(Ring2Namespaces);

        IArchRule rule = Types().That().Are(ring1).Should().NotDependOnAny(forbidden);
        await AssertRuleAsync(rule).ConfigureAwait(false);
    }

    [Test]
    public async Task Abstractions_Must_Not_Depend_On_GoogleProtobuf()
    {
        IArchRule rule = Types()
            .That().Are(TypesIn("Tesla.Abstractions"))
            .Should().NotDependOnAny(Types().That().ResideInNamespaceMatching(@"^Google\.Protobuf(\.|$)"));

        await AssertRuleAsync(rule).ConfigureAwait(false);
    }

    private static ArchUnitNET.Fluent.Syntax.Elements.Types.GivenTypesConjunction TypesIn(params string[] namespacePrefixes) =>
        Types().That().ResideInNamespaceMatching($"^({string.Join("|", namespacePrefixes.Select(System.Text.RegularExpressions.Regex.Escape))})(\\.|$)");

    private static async Task AssertRuleAsync(IArchRule rule)
    {
        EvaluationResult[] results = rule.Evaluate(SdkArchitecture).Where(static r => !r.Passed).ToArray();
        string message = string.Join(Environment.NewLine, results.Select(static r => r.Description));
        await Assert.That(results).IsEmpty().Because(message);
    }
}
