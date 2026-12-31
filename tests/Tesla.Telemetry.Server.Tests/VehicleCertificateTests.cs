using System.Security.Cryptography.X509Certificates;
using Tesla.Abstractions.Errors;
using Tesla.Telemetry.Server;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace Tesla.Telemetry.Server.Tests;

public sealed class VehicleCertificateTests
{
    [Test]
    public async Task Production_And_Engineering_Bundles_Load()
    {
        IReadOnlyList<X509Certificate2> production = TeslaVehicleCertificateBundle.LoadProduction();
        IReadOnlyList<X509Certificate2> engineering = TeslaVehicleCertificateBundle.LoadEngineering();
        await Assert.That(production.Count).IsGreaterThan(0);
        await Assert.That(engineering.Count).IsGreaterThan(0);
    }

    [Test]
    public async Task Identity_Uses_Common_Name_With_Dots_Replaced()
    {
        using IssuedCertificate authority = CertificateFactory.CreateCertificateAuthority();
        using IssuedCertificate vehicle = CertificateFactory.CreateVehicleCertificate(authority, "5YJ3.E1EA0.KF000001");
        VehicleIdentity identity = VehicleIdentity.FromCertificate(vehicle.Certificate);
        await Assert.That(identity.DeviceId).IsEqualTo("5YJ3-E1EA0-KF000001");
        await Assert.That(identity.ClientType).IsEqualTo("vehicle_device");
        await Assert.That(identity.SenderId).IsEqualTo("vehicle_device.5YJ3-E1EA0-KF000001");
    }

    [Test]
    public async Task Validator_Accepts_Current_Client_Certificate()
    {
        using IssuedCertificate authority = CertificateFactory.CreateCertificateAuthority();
        using IssuedCertificate vehicle = CertificateFactory.CreateVehicleCertificate(authority);
        VehicleCertificateValidator validator = new([authority.Certificate], TimeProvider.System);
        VehicleIdentity identity = validator.Validate(vehicle.Certificate);
        await Assert.That(identity.DeviceId).IsEqualTo(CertificateFactory.SampleVin);
    }

    [Test]
    public async Task Validator_Rejects_Wrong_Ca_Expired_And_Missing_Client_Auth()
    {
        using IssuedCertificate authority = CertificateFactory.CreateCertificateAuthority();
        using IssuedCertificate otherAuthority = CertificateFactory.CreateCertificateAuthority("Other CA");
        using IssuedCertificate vehicle = CertificateFactory.CreateVehicleCertificate(authority);
        using IssuedCertificate expired = CertificateFactory.CreateVehicleCertificate(
            authority,
            notBefore: DateTimeOffset.UtcNow.AddDays(-10),
            notAfter: DateTimeOffset.UtcNow.AddDays(-1));
        using IssuedCertificate serverAuth = CertificateFactory.CreateVehicleCertificate(authority, clientAuth: false);
        VehicleCertificateValidator validator = new([authority.Certificate], TimeProvider.System);

        VehicleIdentity accepted = validator.Validate(vehicle.Certificate);
        await Assert.That(accepted.DeviceId).IsEqualTo(CertificateFactory.SampleVin);
        await Assert.That(() => new VehicleCertificateValidator([otherAuthority.Certificate], TimeProvider.System).Validate(vehicle.Certificate))
            .Throws<TeslaException>();
        await Assert.That(() => validator.Validate(expired.Certificate)).Throws<TeslaException>();
        await Assert.That(() => validator.Validate(serverAuth.Certificate)).Throws<TeslaException>();
    }

    [Test]
    public async Task Rfc9440_Parser_Reads_Leaf_And_Chain()
    {
        using IssuedCertificate authority = CertificateFactory.CreateCertificateAuthority();
        using IssuedCertificate vehicle = CertificateFactory.CreateVehicleCertificate(authority);
        using X509Certificate2 leaf = Rfc9440CertificateParser.ParseLeaf(CertificateFactory.ToRfc9440(vehicle.Certificate));
        IReadOnlyList<X509Certificate2> chain = Rfc9440CertificateParser.ParseList(
            CertificateFactory.ToRfc9440(authority.Certificate));
        await Assert.That(leaf.Thumbprint).IsEqualTo(vehicle.Certificate.Thumbprint);
        await Assert.That(chain[0].Thumbprint).IsEqualTo(authority.Certificate.Thumbprint);
        foreach (X509Certificate2 certificate in chain)
        {
            certificate.Dispose();
        }
    }
}
