using System;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Xml.Linq;
using System.Xml.Serialization;
using STIL.ServiceClient.DTOs.BPI.Common;
using STIL.ServiceClient.Tests.Util;
using STIL.ServiceClient.Util.SoapHelper;
using Xunit;

namespace STIL.ServiceClient.Tests.BPI;

public class BpiSoapRequestGeneratorTests
{
    private const string ServiceUrl = "https://example.stil.dk/bpi/service";
    private const string SystemId = "test-system-id";

    [XmlInclude(typeof(DerivedTestRequest))]
    public class BaseTestRequest
    {
    }

    public class DerivedTestRequest : BaseTestRequest
    {
    }

    private static X509Certificate2 CreateCertificate() =>
        TestHelper.CreateSelfSignedCertificate("test", DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1));

    [Fact]
    public void GetSignedRequest_DerivedRequestPassedAsBaseReference_UsesRuntimeTypeNameAsWsaAction()
    {
        using X509Certificate2 certificate = CreateCertificate();
        BpiSoapRequestGenerator generator = new(ServiceUrl, SystemId);
        BaseTestRequest request = new DerivedTestRequest();

        string signedXml = generator.GetSignedRequest(request, certificate);

        XDocument document = XDocument.Parse(signedXml);
        string? action = document
            .Descendants(SoapRequestBuilder<BaseTestRequest>.WSAdressingNamespace + "Action")
            .SingleOrDefault()?.Value;

        Assert.Equal($"{ServiceUrl}/{nameof(DerivedTestRequest)}", action);
    }

    [Fact]
    public void GetSignedRequest_ConcreteRequest_UsesRequestTypeNameAsWsaAction()
    {
        using X509Certificate2 certificate = CreateCertificate();
        BpiSoapRequestGenerator generator = new(ServiceUrl, SystemId);
        helloWorldWithCertificate request = new();

        string signedXml = generator.GetSignedRequest(request, certificate);

        XDocument document = XDocument.Parse(signedXml);
        string? action = document
            .Descendants(SoapRequestBuilder<helloWorldWithCertificate>.WSAdressingNamespace + "Action")
            .SingleOrDefault()?.Value;

        Assert.Equal($"{ServiceUrl}/{nameof(helloWorldWithCertificate)}", action);
    }

    [Fact]
    public void GetSignedRequest_NullRequest_ThrowsArgumentNullException()
    {
        using X509Certificate2 certificate = CreateCertificate();
        BpiSoapRequestGenerator generator = new(ServiceUrl, SystemId);

        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
            () => generator.GetSignedRequest<BaseTestRequest>(null!, certificate));

        Assert.Equal("requestObject", exception.ParamName);
    }
}
