using System.Xml.Linq;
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
