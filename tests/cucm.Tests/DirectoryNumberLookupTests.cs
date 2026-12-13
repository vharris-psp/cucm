using System.Net;
using System.Xml;
using System.Xml.Linq;
using VSharp.Cucm;
using VSharp.Cucm.Models;
using Xunit;

public sealed class DirectoryNumberLookupTests
{
    [Theory]
    [InlineData("AllPhones", "Wrong", "AllPhones")]
    [InlineData(" AllPhones ", "Wrong", "AllPhones")]
    [InlineData(null, " AllPhones ", "AllPhones")]
    [InlineData("", "AllPhones", "AllPhones")]
    [InlineData(null, null, null)]
    public void RoutePartitionUsesSelectedValueThenNormalizedDefault(
        string? selected,
        string? configuredDefault,
        string? expected)
    {
        Assert.Equal(
            expected,
            DirectoryNumberLookup.ResolveRoutePartition(selected, configuredDefault));
    }

    [Fact]
    public void FailureIncludesPhoneLineAndExactDnContexts()
    {
        var phone = new CucmPhone(
            "phone-uuid",
            "SEP001122334455",
            "Classroom",
            "Cisco 8841",
            null,
            null,
            "alice",
            [new CucmPhoneLineAppearance(1, "1205", "Users-PT", null, null, null)]);
        var matches = new[]
        {
            Line(
                "line-uuid-1",
                "1205",
                "Alice primary",
                "Device",
                "Users-PT"),
            Line(
                "line-uuid-2",
                "1205",
                "Old duplicate",
                "Device",
                "Legacy-PT"),
        };

        var message = DirectoryNumberLookup.FormatFailure(
            "1205",
            null,
            phone,
            1,
            matches,
            "The specified directory number is not unique.");

        Assert.Contains("pattern '1205'", message);
        Assert.Contains("Phone 'SEP001122334455'", message);
        Assert.Contains("UUID 'phone-uuid'", message);
        Assert.Contains("line 1", message);
        Assert.Contains("partition 'Users-PT'", message);
        Assert.Contains("UUID='line-uuid-1'", message);
        Assert.Contains("description='Alice primary'", message);
        Assert.Contains("usage='Device'", message);
        Assert.Contains("UUID='line-uuid-2'", message);
        Assert.Contains("partition='Legacy-PT'", message);
        Assert.Contains("not unique", message);
    }

    [Fact]
    public async Task DiagnosticFailurePreservesOriginalAxlErrorAndSecondaryException()
    {
        var secondary = new HttpRequestException("listLine unavailable");
        var handler = new FaultThenFailureHandler(secondary);
        using var cucm = CreateService(handler);

        var failure = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DirectoryNumberLookup.GetForPhoneLineAsync(
                cucm, "1205", "AllPhones", Phone(), 1, CancellationToken.None));

        Assert.Contains("getLine failed", failure.Message);
        Assert.Contains("listLine diagnostic failed", failure.Message);
        Assert.Contains("listLine unavailable", failure.Message);
        Assert.DoesNotContain("returned no exact matching", failure.Message);
        Assert.IsType<InvalidOperationException>(failure.InnerException);
        Assert.Contains("getLine failed", failure.InnerException!.Message);
        Assert.Same(secondary, failure.Data["ListLineDiagnosticException"]);
        Assert.Equal(2, handler.RequestCount);
    }

    [Fact]
    public async Task DiagnosticCancellationIsNotSuppressed()
    {
        var handler = new FaultThenFailureHandler(new OperationCanceledException("cancelled"));
        using var cucm = CreateService(handler);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            DirectoryNumberLookup.GetForPhoneLineAsync(
                cucm, "1205", "AllPhones", Phone(), 1, CancellationToken.None));
        Assert.Equal(2, handler.RequestCount);
    }

    [Fact]
    public async Task ExpectedDiagnosticFailuresPreserveBothErrors()
    {
        Exception[] diagnosticFailures =
        [
            new IOException("response stream failed"),
            new XmlException("malformed response"),
            new InvalidOperationException("CUCM AXL fault: listLine failed"),
            new InvalidOperationException("CUCM AXL returned HTTP 200 with a non-XML response."),
        ];

        foreach (var diagnosticFailure in diagnosticFailures)
        {
            var handler = new FaultThenFailureHandler(diagnosticFailure);
            using var cucm = CreateService(handler);

            var failure = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                DirectoryNumberLookup.GetForPhoneLineAsync(
                    cucm, "1205", "AllPhones", Phone(), 1, CancellationToken.None));

            Assert.Contains("getLine failed", failure.InnerException!.Message);
            Assert.Contains(diagnosticFailure.Message, failure.Message);
            Assert.Same(diagnosticFailure, failure.Data["ListLineDiagnosticException"]);
        }
    }

    [Fact]
    public async Task UnexpectedDiagnosticFailuresPropagateUnchanged()
    {
        Exception[] unexpectedFailures =
        [
            new InvalidOperationException("program invariant failed"),
            new NullReferenceException("programming failure"),
        ];

        foreach (var unexpectedFailure in unexpectedFailures)
        {
            var handler = new FaultThenFailureHandler(unexpectedFailure);
            using var cucm = CreateService(handler);

            var failure = await Record.ExceptionAsync(() =>
                DirectoryNumberLookup.GetForPhoneLineAsync(
                    cucm, "1205", "AllPhones", Phone(), 1, CancellationToken.None));

            Assert.Same(unexpectedFailure, failure);
        }
    }

    private static CucmPhone Phone() =>
        new(
            "phone-uuid", "SEP001122334455", "Classroom", "Cisco 8841",
            null, null, "alice",
            [new CucmPhoneLineAppearance(1, "1205", "AllPhones", null, null, null)]);

    private static CucmService CreateService(HttpMessageHandler handler) =>
        new(
            new CucmServiceConfig("https://cucm.example.test/axl/", "15.0", "user", "password"),
            new HttpClient(handler));

    private sealed class FaultThenFailureHandler(Exception diagnosticFailure) : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestCount++;
            if (RequestCount > 1)
            {
                return Task.FromException<HttpResponseMessage>(diagnosticFailure);
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """
                    <soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/">
                      <soapenv:Body><soapenv:Fault>
                        <faultcode>soapenv:Server</faultcode><faultstring>getLine failed</faultstring>
                      </soapenv:Fault></soapenv:Body>
                    </soapenv:Envelope>
                    """),
            });
        }
    }

    private static CucmDirectoryNumber Line(
        string uuid,
        string pattern,
        string description,
        string usage,
        string partition) =>
        CucmDirectoryNumber.FromXml(new XElement(
            "line",
            new XAttribute("uuid", uuid),
            new XElement("pattern", pattern),
            new XElement("description", description),
            new XElement("usage", usage),
            new XElement("routePartitionName", partition)));
}
