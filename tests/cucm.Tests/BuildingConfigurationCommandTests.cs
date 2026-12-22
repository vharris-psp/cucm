using System.Net;
using VSharp.Cucm;
using Vt.ModuleSdk;

public sealed class BuildingConfigurationCommandTests : IDisposable
{
    private const string LegacyConfiguration =
        "{\"PHS\":{\"routePartitionName\":\"HS-Rooms\",\"devicePoolName\":\"HighSchool\"," +
        "\"devicePools\":[\"HighSchool\",\"HighSchool_SRST\"]," +
        "\"phoneTemplateName\":\"Standard 7841 SIP 1DN-1SdBLF-2DN\",\"locationName\":\"PHS\"}}";

    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        $"cucm-building-command-{Guid.NewGuid():N}");

    [Fact]
    public async Task BuildingsListsLegacyProfilesAndImportActionWithoutWriting()
    {
        using var cucm = CreateCucm();
        var outcome = await BuildingConfigurationCommand.ExecuteAsync(
            CreateContext(["buildings"]),
            cucm);

        var result = Assert.IsType<ModuleCommandResult>(outcome);
        var response = Assert.IsType<ModuleTableResponse>(result.Response);
        var profile = Assert.Single(response.Rows, row => row.Id == "PHS");
        Assert.Equal("Legacy module setting", profile.Cells[6]);
        Assert.Equal(["configure", "buildings", "select", "PHS"], profile.Arguments);
        Assert.Contains(response.Rows, row => row.Id == "add");
        Assert.Contains(response.Rows, row => row.Id == "import");
        Assert.False(new BuildingProfileStore(_directory).Exists);
    }

    [Fact]
    public async Task BuildingsScreenStaysUsableWhenLegacySettingIsInvalidAndNoStoreExists()
    {
        using var cucm = CreateCucm();
        var outcome = await BuildingConfigurationCommand.ExecuteAsync(
            CreateContext(["buildings"], legacyConfiguration: "c"),
            cucm);

        var response = Assert.IsType<ModuleTableResponse>(
            Assert.IsType<ModuleCommandResult>(outcome).Response);
        Assert.Contains(response.Rows, row => row.Id == "add");
        Assert.DoesNotContain(response.Rows, row => row.Id == "import");
        var warning = Assert.Single(response.Rows, row => row.Id == "legacy-invalid");
        Assert.Equal("<Legacy setting invalid>", warning.Cells[0]);
        Assert.Contains("vt module configure cucm", warning.Cells[6]);
        Assert.Null(warning.Arguments);
    }

    [Fact]
    public async Task BuildingsScreenIgnoresInvalidLegacySettingWhenStoreExists()
    {
        await new BuildingProfileStore(_directory).ReplaceAsync(new Dictionary<string, BuildingPattern>
        {
            ["CE"] = new("CE-Rooms", ["CentralElem_SRST"], DevicePoolName: "CentralElem_SRST"),
        });
        using var cucm = CreateCucm();
        var outcome = await BuildingConfigurationCommand.ExecuteAsync(
            CreateContext(["buildings"], legacyConfiguration: "c"),
            cucm);

        var response = Assert.IsType<ModuleTableResponse>(
            Assert.IsType<ModuleCommandResult>(outcome).Response);
        Assert.Equal("Local profile store", Assert.Single(response.Rows, row => row.Id == "CE").Cells[6]);
        Assert.Equal(
            "<Legacy setting invalid - ignored>",
            Assert.Single(response.Rows, row => row.Id == "legacy-invalid").Cells[0]);
    }

    [Fact]
    public async Task ImportReviewWithInvalidLegacySettingFailsWithRepairHint()
    {
        using var cucm = CreateCucm();
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await BuildingConfigurationCommand.ExecuteAsync(
                CreateContext(["buildings", "import-review"], legacyConfiguration: "c"),
                cucm));

        Assert.Contains("invalid JSON", exception.Message);
        Assert.Contains(BuildingProfileStore.LegacyRepairHint, exception.Message);
    }

    [Fact]
    public async Task LocationRowRoutesToDevicePoolSelector()
    {
        using var cucm = CreateCucm();
        var outcome = await BuildingConfigurationCommand.ExecuteAsync(
            CreateContext(["buildings", "select", "PHS"]),
            cucm);

        var response = Assert.IsType<ModuleTableResponse>(
            Assert.IsType<ModuleCommandResult>(outcome).Response);
        Assert.Equal(
            ["configure", "buildings", "edit-device-pool", "PHS", "HS-Rooms"],
            Assert.Single(response.Rows, row => row.Id == "location").Arguments);
    }

    [Fact]
    public async Task AllCallRowRoutesToLiveDirectoryNumberSelector()
    {
        using var cucm = CreateCucm();
        var outcome = await BuildingConfigurationCommand.ExecuteAsync(
            CreateContext(["buildings", "select", "PHS"]),
            cucm);

        var response = Assert.IsType<ModuleTableResponse>(
            Assert.IsType<ModuleCommandResult>(outcome).Response);
        Assert.Equal(
            [
                "configure", "buildings", "edit-allcall", "PHS", "HS-Rooms", "HighSchool",
                "PHS", "HighSchool,HighSchool_SRST", "Standard 7841 SIP 1DN-1SdBLF-2DN", "",
            ],
            Assert.Single(response.Rows, row => row.Id == "all-call").Arguments);
    }

    [Fact]
    public async Task RoomMaskRowRoutesToMaskPrompt()
    {
        using var cucm = CreateCucm();
        var outcome = await BuildingConfigurationCommand.ExecuteAsync(
            CreateContext(["buildings", "select", "PHS"]),
            cucm);

        var response = Assert.IsType<ModuleTableResponse>(
            Assert.IsType<ModuleCommandResult>(outcome).Response);
        Assert.Equal(
            [
                "configure", "buildings", "edit-mask", "PHS", "HS-Rooms", "HighSchool",
                "PHS", "HighSchool,HighSchool_SRST", "Standard 7841 SIP 1DN-1SdBLF-2DN",
            ],
            Assert.Single(response.Rows, row => row.Id == "room-mask").Arguments);
    }

    [Fact]
    public async Task DevicePoolSelectionUsesItsRegionAsPhoneLocation()
    {
        var handler = new FakeHandler(
            """
            <soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/">
              <soapenv:Body>
                <listDevicePoolResponse>
                  <return>
                    <devicePool uuid="pool-uuid">
                      <name>HighSchool</name>
                      <regionName>PHS</regionName>
                    </devicePool>
                  </return>
                </listDevicePoolResponse>
              </soapenv:Body>
            </soapenv:Envelope>
            """);
        using var cucm = CreateCucm(handler);
        var outcome = await BuildingConfigurationCommand.ExecuteAsync(
            CreateContext(["buildings", "edit-device-pool", "PHS", "HS-Rooms"]),
            cucm);

        var response = Assert.IsType<ModuleTableResponse>(
            Assert.IsType<ModuleCommandResult>(outcome).Response);
        var pool = Assert.Single(response.Rows);
        Assert.Equal(["HighSchool", "PHS"], pool.Cells);
        Assert.Equal(
            ["configure", "buildings", "edit-recognized", "PHS", "HS-Rooms", "HighSchool", "PHS"],
            pool.Arguments);
    }

        [Fact]
        public async Task AllCallUsesLiveDirectoryNumberSelector()
        {
            await new BuildingProfileStore(_directory).SaveAsync(
                "PHS",
                new BuildingPattern(
                    "HS-Rooms",
                    ["HighSchool"],
                    "Template",
                    "HighSchool",
                    "2313482160",
                    "#9000",
                    "PHS",
                    "Local"));
                var handler = new FakeHandler(
                        """
                        <soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/">
                            <soapenv:Body>
                                <listLineResponse>
                                    <return>
                                        <line uuid="line-uuid">
                                            <pattern>#9000</pattern>
                                            <routePartitionName>Local</routePartitionName>
                                            <description>All Call</description>
                                        </line>
                                        <line uuid="other-line-uuid">
                                            <pattern>#9000</pattern>
                                            <routePartitionName>Other</routePartitionName>
                                            <description>Wrong partition</description>
                                        </line>
                                    </return>
                                </listLineResponse>
                            </soapenv:Body>
                        </soapenv:Envelope>
                        """);
                using var cucm = CreateCucm(handler);
                var outcome = await BuildingConfigurationCommand.ExecuteAsync(
                        CreateContext(
                                [
                                        "buildings", "edit-allcall", "PHS", "HS-Rooms", "HighSchool",
                                        "HighSchool", "HighSchool", "Template", "2313482160",
                                ]),
                        cucm);

                var response = Assert.IsType<ModuleTableResponse>(
                        Assert.IsType<ModuleCommandResult>(outcome).Response);
                var number = Assert.Single(response.Rows, row => row.Id == "line-uuid");
                Assert.Equal(["#9000", "Local", "All Call", "Current"], number.Cells);
                Assert.Equal(
                        "",
                        Assert.Single(response.Rows, row => row.Id == "other-line-uuid").Cells[3]);
                Assert.Equal(
                        [
                                "configure", "buildings", "edit-review", "PHS", "HS-Rooms", "HighSchool",
                                "HighSchool", "HighSchool", "Template", "2313482160", "#9000", "Local",
                        ],
                        number.Arguments);
                Assert.Contains(response.Rows, row => row.Id == "none");
        }

    [Fact]
    public async Task AllCallReviewAndSavePreserveDirectoryNumberAndPartition()
    {
        using var cucm = CreateCucm();
        var reviewOutcome = await BuildingConfigurationCommand.ExecuteAsync(
            CreateContext(
                [
                    "buildings", "edit-review", "PHS", "HS-Rooms", "HighSchool",
                    "PHS", "HighSchool,HighSchool_SRST", "Template", "2313482160",
                    "#9000", "Local",
                ]),
            cucm);

        var review = Assert.IsType<ModuleTableResponse>(
            Assert.IsType<ModuleCommandResult>(reviewOutcome).Response);
        var saveRow = Assert.Single(review.Rows, row => row.Id == "save");
        Assert.Equal("#9000", saveRow.Cells[7]);
        Assert.Equal("Local", saveRow.Cells[8]);

        var saveOutcome = await BuildingConfigurationCommand.ExecuteAsync(
            CreateContext(saveRow.Arguments!.Skip(1).ToArray()),
            cucm);

        Assert.Equal(0, Assert.IsType<ModuleCommandResult>(saveOutcome).ExitCode);
        var stored = Assert.Single(await new BuildingProfileStore(_directory).LoadAsync()).Value;
        Assert.Equal("#9000", stored.AllCallNumber);
        Assert.Equal("Local", stored.AllCallRoutePartitionName);
    }

    [Fact]
    public async Task ImportRequiresReviewThenCreatesAuthoritativeLocalStore()
    {
        using var cucm = CreateCucm();
        var reviewOutcome = await BuildingConfigurationCommand.ExecuteAsync(
            CreateContext(["buildings", "import-review"]),
            cucm);

        var review = Assert.IsType<ModuleTableResponse>(
            Assert.IsType<ModuleCommandResult>(reviewOutcome).Response);
        Assert.Equal(ModuleTableSubmitMode.Save, review.SubmitMode);
        Assert.Equal(
            ["configure", "buildings", "import-save"],
            Assert.Single(review.Rows, row => row.Id == "save").Arguments);
        Assert.False(new BuildingProfileStore(_directory).Exists);

        var saveOutcome = await BuildingConfigurationCommand.ExecuteAsync(
            CreateContext(["buildings", "import-save"]),
            cucm);

        var save = Assert.IsType<ModuleCommandResult>(saveOutcome);
        Assert.Equal(0, save.ExitCode);
        var stored = await new BuildingProfileStore(_directory).LoadAsync();
        Assert.Equal("HS-Rooms", Assert.Single(stored).Value.RoutePartitionName);
    }

    [Theory]
    [InlineData("edit-mask", "Loading external call mask for 'PHS'")]
    [InlineData("edit-allcall", "Loading All Call number for 'PHS'")]
    public void LoadingStatusDescribesOptionalBuildingValue(string route, string expected)
    {
        var arguments = route == "edit-mask"
            ? new[] { "buildings", route, "PHS", "HS-Rooms", "HighSchool", "PHS", "HighSchool", "Template" }
            : new[] { "buildings", route, "PHS", "HS-Rooms", "HighSchool", "PHS", "HighSchool", "Template", "231347XXXX" };

        Assert.Equal(expected, BuildingConfigurationCommand.LoadingStatus(arguments));
    }

    [Fact]
    public void LoadingStatusDescribesDevicePoolRegionLookup()
    {
        Assert.Equal(
            "Loading CUCM device pools",
            BuildingConfigurationCommand.LoadingStatus(
                ["buildings", "edit-device-pool", "PHS", "HS-Rooms"]));
    }

    [Theory]
    [InlineData("edit-partition", "Loading CUCM route partitions")]
    [InlineData("edit-css", "Loading CUCM calling search spaces")]
    [InlineData("edit-voicemail", "Loading CUCM voicemail profiles")]
    [InlineData("edit-forward-css", "Loading CUCM forward calling search spaces")]
    [InlineData("edit-classroom-room-line-template", "Loading room line templates")]
    [InlineData("edit-classroom-user-line-template", "Loading user line templates")]
    public void DefaultsLoadingStatusDescribesSelectedResource(string route, string expected)
    {
        Assert.Equal(expected, ModuleDefaultsConfigurationCommand.LoadingStatus([route]));
    }

    private ModuleContext CreateContext(
        IReadOnlyList<string> arguments,
        string legacyConfiguration = LegacyConfiguration) =>
        new(
            arguments,
            TextWriter.Null,
            TextWriter.Null,
            CancellationToken.None,
            new Dictionary<string, string>
            {
                ["building-patterns"] = legacyConfiguration,
            },
            new Dictionary<string, string>(),
            new Dictionary<string, string>(),
            _directory);

    private static CucmService CreateCucm(HttpMessageHandler? handler = null)
    {
        var config = new CucmServiceConfig(
            "https://cucm.invalid/axl/",
            "14.0",
            "test-user",
            "test-password");
        return handler is null ? new CucmService(config) : new CucmService(config, new HttpClient(handler));
    }

    private sealed class FakeHandler(string responseBody) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseBody),
            });
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}