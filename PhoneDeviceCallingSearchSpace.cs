using System.Xml.Linq;
using VSharp.Cucm;

internal enum DeviceCallingSearchSpaceSource
{
    Building,
    ModuleDefault,
    Selected,
}

internal sealed record DeviceCallingSearchSpaceResolution(
    string Name,
    DeviceCallingSearchSpaceSource Source)
{
    internal string Describe(string buildingCode) => Source switch
    {
        DeviceCallingSearchSpaceSource.Building => $"building {buildingCode}",
        DeviceCallingSearchSpaceSource.ModuleDefault => "module default",
        DeviceCallingSearchSpaceSource.Selected => "selected for this apply",
        _ => throw new ArgumentOutOfRangeException(nameof(Source)),
    };
}

// Phone device-level calling search space (AXL phone 'callingSearchSpaceName'). Calls must route by
// the phone's physical location, so the building's CSS belongs on the device, never on the user DN.
// VSharp 2.0.0's CucmPhone/UpdatePhoneAsync/CucmPhoneCreateRequest do not expose the device CSS, so
// this reads/writes it through CucmService's public raw AXL ExecuteAsync.
internal static class PhoneDeviceCallingSearchSpace
{
    internal const string ElementName = "callingSearchSpaceName";

    // Precedence: building profile > module default > a one-time interactive selection.
    internal static DeviceCallingSearchSpaceResolution? Resolve(
        BuildingPattern? building,
        ModuleDefaults? defaults,
        string? selected = null)
    {
        if (Normalize(building?.DeviceCallingSearchSpaceName) is { } buildingCss)
        {
            return new(buildingCss, DeviceCallingSearchSpaceSource.Building);
        }
        if (Normalize(defaults?.DeviceCallingSearchSpace) is { } defaultCss)
        {
            return new(defaultCss, DeviceCallingSearchSpaceSource.ModuleDefault);
        }
        return Normalize(selected) is { } selectedCss
            ? new(selectedCss, DeviceCallingSearchSpaceSource.Selected)
            : null;
    }

    internal static string MissingMessage(string buildingCode) =>
        $"No phone device calling search space is configured for building '{buildingCode}', and no " +
        "module default device calling search space is set, so the phone's calls would not route by " +
        "its physical location. Set one with 'vt cucm configure' > Buildings > " +
        $"{buildingCode} > Building device calling search space (or 'vt cucm configure' > Defaults > " +
        "Default device calling search space), then retry.";

    internal static XElement CreateGetOperation(XNamespace axlNamespace, string phoneName) =>
        new(axlNamespace + "getPhone",
            new XElement("name", phoneName),
            new XElement("returnedTags", new XElement(ElementName)));

    internal static XElement CreateUpdateOperation(
        XNamespace axlNamespace,
        string phoneName,
        string callingSearchSpaceName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneName);
        ArgumentException.ThrowIfNullOrWhiteSpace(callingSearchSpaceName);
        return new(axlNamespace + "updatePhone",
            new XElement("name", phoneName),
            new XElement(ElementName, callingSearchSpaceName.Trim()));
    }

    internal static string? ParseGetResponse(XDocument response)
    {
        var phone = response.Descendants().FirstOrDefault(element => element.Name.LocalName == "phone");
        var css = phone?.Elements().FirstOrDefault(element => element.Name.LocalName == ElementName);
        return Normalize(css?.Value);
    }

    internal static async Task<string?> GetAsync(
        CucmService cucm,
        string phoneName,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneName);
        var response = await cucm.ExecuteAsync(
            "getPhone",
            CreateGetOperation(cucm.AxlNamespace, phoneName),
            cancellationToken);
        return ParseGetResponse(response);
    }

    internal static Task SetAsync(
        CucmService cucm,
        string phoneName,
        string callingSearchSpaceName,
        CancellationToken cancellationToken) =>
        cucm.ExecuteAsync(
            "updatePhone",
            CreateUpdateOperation(cucm.AxlNamespace, phoneName, callingSearchSpaceName),
            cancellationToken);

    internal static PhoneCheckResult Evaluate(
        string? buildingCode,
        DeviceCallingSearchSpaceResolution? expected,
        string? actual)
    {
        const string name = "Device calling search space";
        if (buildingCode is null)
        {
            return new(name, "<building unresolved>", Display(actual), PhoneCheckStatus.Unresolved,
                "The phone's device pool does not map to exactly one building profile.");
        }
        if (expected is null)
        {
            return new(name, "<not configured>", Display(actual), PhoneCheckStatus.Unresolved,
                MissingMessage(buildingCode));
        }
        var passed = string.Equals(expected.Name, Normalize(actual), StringComparison.OrdinalIgnoreCase);
        return new(
            name,
            expected.Name,
            Display(actual),
            passed ? PhoneCheckStatus.Passed : PhoneCheckStatus.Failed,
            passed
                ? $"Phone device CSS matches the {expected.Describe(buildingCode)} value."
                : $"Phone device CSS should be the {expected.Describe(buildingCode)} value; re-apply " +
                    "the classroom template to correct it.");
    }

    private static string Display(string? value) => Normalize(value) ?? "<none>";

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
