public sealed class BuildingProfileStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        $"cucm-building-profiles-{Guid.NewGuid():N}");

    [Fact]
    public async Task SaveAsyncPersistsNormalizedProfile()
    {
        var store = new BuildingProfileStore(_directory);

        await store.SaveAsync(
            " CE ",
            new BuildingPattern(
                " CE-Rooms ",
                [" CentralElem ", "CentralElem_SRST", "centralElem"],
                " Standard 7841 SIP 1DN-1SdBLF-2DN ",
                " CentralElem_SRST ",
                AllCallNumber: " #9000 ",
                LocationName: " CE ",
                AllCallRoutePartitionName: " Local ",
                DeviceCallingSearchSpaceName: " HS_Internal_Local_231_FAC "));

        var profiles = await store.LoadAsync();
        var profile = Assert.Single(profiles).Value;
        Assert.Equal("CE-Rooms", profile.RoutePartitionName);
        Assert.Equal("CentralElem_SRST", profile.DevicePoolName);
        Assert.Equal(["CentralElem", "CentralElem_SRST"], profile.DevicePoolNames);
        Assert.Equal("Standard 7841 SIP 1DN-1SdBLF-2DN", profile.PhoneTemplateName);
        Assert.Equal("CE", profile.LocationName);
        Assert.Equal("#9000", profile.AllCallNumber);
        Assert.Equal("Local", profile.AllCallRoutePartitionName);
        Assert.Equal("HS_Internal_Local_231_FAC", profile.DeviceCallingSearchSpaceName);
        Assert.True(store.Exists);
    }

    [Fact]
    public async Task ReplaceAsyncRejectsPoolAssignedToMultipleBuildings()
    {
        var store = new BuildingProfileStore(_directory);
        var profiles = new Dictionary<string, BuildingPattern>(StringComparer.OrdinalIgnoreCase)
        {
            ["CE"] = new("CE-Rooms", ["SharedPool"], DevicePoolName: "SharedPool"),
            ["LE"] = new("LE-Rooms", ["SharedPool"], DevicePoolName: "SharedPool"),
        };

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => store.ReplaceAsync(profiles));

        Assert.Contains("already assigned", exception.Message);
        Assert.False(store.Exists);
    }

    [Fact]
    public async Task LoadEffectiveAsyncUsesLegacyUntilLocalStoreIsCreated()
    {
        var store = new BuildingProfileStore(_directory);
        const string legacy =
            "{\"PHS\":{\"routePartitionName\":\"HS-Rooms\",\"devicePoolName\":\"HighSchool\"," +
            "\"devicePools\":[\"HighSchool\"],\"allCallNumber\":\"#9000\"}}";

        var beforeImport = await store.LoadEffectiveAsync(legacy);
        Assert.Equal("HS-Rooms", Assert.Single(beforeImport).Value.RoutePartitionName);
        Assert.Null(Assert.Single(beforeImport).Value.AllCallRoutePartitionName);

        await store.ReplaceAsync(new Dictionary<string, BuildingPattern>
        {
            ["CE"] = new("CE-Rooms", ["CentralElem_SRST"], DevicePoolName: "CentralElem_SRST"),
        });

        var afterImport = await store.LoadEffectiveAsync(legacy);
        Assert.False(afterImport.ContainsKey("PHS"));
        Assert.Equal("CE-Rooms", Assert.Single(afterImport).Value.RoutePartitionName);
    }

    [Fact]
    public async Task LoadEffectiveAsyncWithInvalidLegacyAndNoStoreFailsWithRepairHint()
    {
        var store = new BuildingProfileStore(_directory);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => store.LoadEffectiveAsync("c"));

        Assert.Contains("'building-patterns' contains invalid JSON", exception.Message);
        Assert.Contains("vt module configure cucm", exception.Message);
        Assert.Contains("'vt cucm configure' > Buildings", exception.Message);
    }

    [Fact]
    public async Task LoadEffectiveAsyncIgnoresInvalidLegacyWhenStoreExists()
    {
        var store = new BuildingProfileStore(_directory);
        await store.SaveAsync(
            "CE",
            new BuildingPattern("CE-Rooms", ["CentralElem_SRST"], DevicePoolName: "CentralElem_SRST"));

        var profiles = await store.LoadEffectiveAsync("c");

        Assert.Equal("CE-Rooms", Assert.Single(profiles).Value.RoutePartitionName);
    }

    [Fact]
    public async Task DeleteAsyncKeepsEmptyLocalStoreAuthoritative()
    {
        var store = new BuildingProfileStore(_directory);
        await store.SaveAsync(
            "CE",
            new BuildingPattern("CE-Rooms", ["CentralElem_SRST"], DevicePoolName: "CentralElem_SRST"));

        Assert.True(await store.DeleteAsync("CE"));

        Assert.True(store.Exists);
        Assert.Empty(await store.LoadEffectiveAsync(
            "{\"PHS\":{\"routePartitionName\":\"HS-Rooms\"}}"));
    }

    [Fact]
    public async Task Legacy0122UserCssKeyIsReadAsDeviceCssAndRewrittenOnSave()
    {
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, "building-profiles.json");
        await File.WriteAllTextAsync(
            path,
            "{\"schema\":\"vt-cucm-building-profiles/v1\",\"buildings\":{\"PHS\":{" +
            "\"routePartitionName\":\"HS-Rooms\",\"devicePools\":[\"HighSchool\"]," +
            "\"userCallingSearchSpaceName\":\"HS_Internal_Local_231_FAC\"}}}");
        var store = new BuildingProfileStore(_directory);

        var profiles = await store.LoadAsync();
        Assert.Equal("HS_Internal_Local_231_FAC", profiles["PHS"].DeviceCallingSearchSpaceName);

        await store.ReplaceAsync(profiles);
        var saved = await File.ReadAllTextAsync(path);
        Assert.Contains("\"deviceCallingSearchSpaceName\": \"HS_Internal_Local_231_FAC\"", saved, StringComparison.Ordinal);
        Assert.DoesNotContain("userCallingSearchSpaceName", saved, StringComparison.Ordinal);
    }

    [Fact]
    public void DeviceCssResolvesBuildingThenModuleDefaultThenSelection()
    {
        var building = new BuildingPattern("HS-Rooms", [], DeviceCallingSearchSpaceName: "Building_CSS");
        var unset = new BuildingPattern("HS-Rooms", []);
        var defaults = new ModuleDefaults(DeviceCallingSearchSpace: "Default_CSS");

        Assert.Equal(
            new DeviceCallingSearchSpaceResolution("Building_CSS", DeviceCallingSearchSpaceSource.Building),
            PhoneDeviceCallingSearchSpace.Resolve(building, defaults, "Picked_CSS"));
        Assert.Equal(
            new DeviceCallingSearchSpaceResolution("Default_CSS", DeviceCallingSearchSpaceSource.ModuleDefault),
            PhoneDeviceCallingSearchSpace.Resolve(unset, defaults, "Picked_CSS"));
        Assert.Equal(
            new DeviceCallingSearchSpaceResolution("Picked_CSS", DeviceCallingSearchSpaceSource.Selected),
            PhoneDeviceCallingSearchSpace.Resolve(unset, new ModuleDefaults(), " Picked_CSS "));
        Assert.Null(PhoneDeviceCallingSearchSpace.Resolve(unset, new ModuleDefaults()));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}