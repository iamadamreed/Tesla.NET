using Tesla.Abstractions.Identifiers;
using Tesla.Auth;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace Tesla.Auth.Tests;

public sealed class PkceAndVinTests
{
    [Test]
    public async Task Pkce_Challenge_Is_Base64Url_S256()
    {
        PkceChallenge challenge = Pkce.Create();
        await Assert.That(challenge.CodeVerifier.Length).IsGreaterThan(20);
        await Assert.That(challenge.CodeChallenge).IsEqualTo(Pkce.ComputeS256Challenge(challenge.CodeVerifier));
        await Assert.That(challenge.CodeChallenge.Contains('+', StringComparison.Ordinal)).IsFalse();
        await Assert.That(challenge.State).IsNotEmpty();
    }

    [Test]
    public async Task Valid_Vin_RoundTrips()
    {
        Vin vin = new("5yj3e1ea0kf000001");
        await Assert.That(vin.Value).IsEqualTo("5YJ3E1EA0KF000001");
        await Assert.That(Vin.TryParse("5YJ3E1EA0KF000001", out Vin parsed)).IsTrue();
        await Assert.That(parsed.Value).IsEqualTo(vin.Value);
    }

    [Test]
    [Arguments("SHORT")]
    [Arguments("5YJ3E1EA0KF00000I")]
    [Arguments("")]
    public async Task Invalid_Vin_Throws(string value)
    {
        await Assert.That(() => new Vin(value)).Throws<ArgumentException>();
    }
}
