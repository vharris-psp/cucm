using System.Net;
using System.Xml.Linq;
using VSharp.Cucm;
using VSharp.Cucm.Models;

public sealed class ClassroomPhoneWorkflowTests
{
    [Fact]
    public void ConfigurationRequiresExplicitClassroomTemplateNames()
    {
        var configuration = new Dictionary<string, string>
        {
            ["classroom-room-line-template"] = " PHS Classroom ",
            ["classroom-user-line-template"] = "UserDN",
        };

        Assert.Equal(
            "PHS Classroom",
            ClassroomConfiguration.RequireValue(configuration, "classroom-room-line-template"));
        Assert.Equal(
            "UserDN",
            ClassroomConfiguration.RequireValue(configuration, "classroom-user-line-template"));
        Assert.Throws<InvalidOperationException>(() =>
            ClassroomConfiguration.RequireValue(configuration, "missing-template"));
    }

    [Fact]
    public void NavigationSelectsPhoneThenUserThenRoomAndCarriesReviewFingerprint()
    {
        var plan = CreatePlan();

        Assert.Equal(
            ["phones", "template", "SEP0001"],
            ClassroomWorkflowNavigation.SelectTemplate("SEP0001"));
        Assert.Equal(
            ["phones", "classroom", "SEP0001"],
            ClassroomWorkflowNavigation.Apply("SEP0001"));
        Assert.Equal(
            ["phones", "classroom-user", "SEP0001", "alice"],
            ClassroomWorkflowNavigation.SelectUser("SEP0001", "alice"));
        Assert.Equal(
            ["phones", "classroom-room", "SEP0001", "alice", "HS"],
            ClassroomWorkflowNavigation.SelectBuilding("SEP0001", "alice", "HS"));
        Assert.Equal(
            ["phones", "classroom-scope", "SEP0001", "alice", "HS"],
            ClassroomWorkflowNavigation.SelectScope("SEP0001", "alice", "HS"));
        Assert.Equal(
            ["phones", "classroom-review", "SEP0001", "alice", "HS", "130", "both"],
            ClassroomWorkflowNavigation.ReviewRoom("SEP0001", "alice", "HS", "130", ClassroomApplyScope.Both));
        Assert.Equal(
            ["phones", "classroom-review", "SEP0001", "alice", "HS", "130", "room"],
            ClassroomWorkflowNavigation.ReviewRoom(
                "SEP0001", "alice", "HS", "130", ClassroomApplyScope.RoomOnly));
        Assert.Equal(
            ["phones", "classroom-apply", "SEP0001", "alice", "HS", "130", "both", plan.Fingerprint],
            ClassroomWorkflowNavigation.Save(plan));
    }

    [Fact]
    public void PlannerUsesPolicySlotsAndReviewsEveryManagedFieldDeterministically()
    {
        var first = CreatePlan();
        var second = CreatePlan();

        Assert.Equal(2, first.UserLine!.Index);
        Assert.Equal(4, first.RoomLine.Index);
        Assert.Equal(first.Fingerprint, second.Fingerprint);
        Assert.Equal(
            [
                "phone.device-pool",
                "phone.location",
                "phone.button-template",
                "phone.device-css",
                "room.dn",
                "room.partition",
                "room.description",
                "room.alerting-name",
                "room.caller-id",
                "room.label",
                "room.external-mask",
                "room.external-presentation-number",
                "room.external-presentation-name",
                "room.enterprise-alternate-number",
                "room.voicemail",
                "user.dn",
                "user.partition",
                "user.description",
                "user.css",
                "user.alerting-name",
                "user.caller-id",
                "user.label",
                "user.external-mask",
                "user.external-presentation-number",
                "user.external-presentation-name",
                "user.enterprise-alternate-number",
                "user.voicemail",
                "user.owner",
                "user.dn-association",
                "user.association",
                "previous-owner.association",
                "phone.description",
                "inventory.assignment",
            ],
            first.Changes.Select(change => change.Key));
        Assert.All(first.Changes, change => Assert.False(string.IsNullOrWhiteSpace(change.Action)));
    }

    [Fact]
    public void PlannerDerivesDevicePoolFromSelectedLocation()
    {
        var plan = CreatePlan();
        var devicePoolChange = Assert.Single(
            plan.Changes.Where(change => change.Key == "phone.device-pool"));

        Assert.Equal("HS-Classroom", plan.DevicePoolName);
        Assert.Equal("PHS", plan.LocationName);
        Assert.Equal("Old Pool", devicePoolChange.Current);
        Assert.Equal("HS-Classroom", devicePoolChange.Target);
        Assert.Equal("Update", devicePoolChange.Action);
        Assert.Equal("HS-Rooms", plan.RoomLine.RoutePartitionName);
    }

    [Fact]
    public void PlannerBuildsRoomIdentityFromEachSelectedLocation()
    {
        var highSchoolInput = CreateInput();
        var buildingPatterns = new Dictionary<string, BuildingPattern>(
            highSchoolInput.BuildingPatterns,
            StringComparer.OrdinalIgnoreCase)
        {
            ["MS"] = new BuildingPattern(
                "MS-Rooms",
                ["MS-Legacy"],
                "MS-UserRoom",
                "MS-Classroom",
                LocationName: "PMS"),
        };
        var policies = new Dictionary<string, TemplateCompliancePolicy>(
            highSchoolInput.CompliancePolicies,
            StringComparer.OrdinalIgnoreCase)
        {
            ["MS-UserRoom"] = new TemplateCompliancePolicy(
                [
                    new TemplateComplianceSlot(2, TemplateComplianceSlotKind.User),
                    new TemplateComplianceSlot(4, TemplateComplianceSlotKind.Room),
                ]),
        };

        var highSchool = ClassroomPhonePlanner.Create(highSchoolInput with
        {
            BuildingPatterns = buildingPatterns,
            CompliancePolicies = policies,
        });
        var middleSchool = ClassroomPhonePlanner.Create(highSchoolInput with
        {
            BuildingPatterns = buildingPatterns,
            CompliancePolicies = policies,
            BuildingCode = "MS",
        });

        Assert.Equal("HS-Rooms", highSchool.RoomLine.RoutePartitionName);
        Assert.Equal("HS Room 130", highSchool.RoomLine.Label);
        Assert.Equal("HS Room 130", highSchool.RoomLine.Display);
        Assert.Equal("HS Room 130", highSchool.RoomLine.AlertingName);
        Assert.Equal("HS Room 130", highSchool.RoomLine.Description);
        Assert.Equal("MS-Rooms", middleSchool.RoomLine.RoutePartitionName);
        Assert.Equal("MS Room 130", middleSchool.RoomLine.Label);
        Assert.Equal("MS Room 130", middleSchool.RoomLine.Display);
        Assert.Equal("MS Room 130", middleSchool.RoomLine.AlertingName);
        Assert.Equal("MS Room 130", middleSchool.RoomLine.Description);
    }

    [Fact]
    public void PlannerLeavesRoomExternalMaskUnmanagedWhenBuildingHasNoMaskConfigured()
    {
        var input = CreateInput();
        var withoutMask = input with
        {
            BuildingPatterns = new Dictionary<string, BuildingPattern>(
                input.BuildingPatterns, StringComparer.OrdinalIgnoreCase)
            {
                ["HS"] = input.BuildingPatterns["HS"] with { RoomExternalPhoneNumberMask = null },
            },
        };

        var plan = ClassroomPhonePlanner.Create(withoutMask);

        Assert.Null(plan.RoomLine.ExternalPhoneNumberMask);
        Assert.False(plan.RoomLine.UpdateExternalMask);
        var maskChange = Assert.Single(plan.Changes.Where(change => change.Key == "room.external-mask"));
        Assert.Equal("<Not configured for building>", maskChange.Target);
        Assert.Equal("Configure via 'configure buildings'", maskChange.Action);
    }

    [Fact]
    public void PlannerExpandsConfiguredMaskIntoDnExternalPresentationInformation()
    {
        var input = CreateInput();
        var plan = ClassroomPhonePlanner.Create(input with
        {
            UserTemplate = input.UserTemplate! with { ExternalPhoneNumberMask = "231348XXXX" },
        });

        Assert.Equal("2313481234", plan.UserLine!.ExternalPresentationNumber);
        Assert.Equal("Alice Example", plan.UserLine.ExternalPresentationName);
        Assert.Equal("231348XXXX", plan.UserLine.EnterpriseAlternateNumberMask);
        Assert.Equal(
            "2313481234",
            Assert.Single(plan.Changes, change => change.Key == "user.external-presentation-number").Target);
    }

    [Fact]
    public void PlannerUpdatesExistingDnIdentityAndExternalPresentationInformation()
    {
        var initial = CreatePlan();
        var input = CreateInput();
        var plan = ClassroomPhonePlanner.Create(input with
        {
            UserDirectoryNumber = ToDirectoryNumber(initial.UserLine!) with
            {
                Description = "Previous user",
                AlertingName = "Previous user",
                ExternalPresentationNumber = "2313489999",
                ExternalPresentationName = "Previous user",
                EnterpriseAlternateNumberMask = initial.UserLine!.EnterpriseAlternateNumberMask,
                UseEnterpriseAlternateNumber = false,
            },
            RoomDirectoryNumber = ToDirectoryNumber(initial.RoomLine) with
            {
                Description = "Previous room",
                AlertingName = "Previous room",
                ExternalPresentationNumber = "2313489998",
                ExternalPresentationName = "Previous room",
                EnterpriseAlternateNumberMask = "2313489998",
                UseEnterpriseAlternateNumber = false,
            },
        });

        Assert.True(plan.UserLine!.UpdateDirectoryNumber);
        Assert.True(plan.RoomLine.UpdateDirectoryNumber);
        Assert.Equal(
            "User DID 1234",
            Assert.Single(plan.Changes, change => change.Key == "user.description").Target);
        Assert.Equal(
            "HS Room 130",
            Assert.Single(plan.Changes, change => change.Key == "room.alerting-name").Target);
        var userEnterpriseAlternate = Assert.Single(
            plan.Changes, change => change.Key == "user.enterprise-alternate-number");
        Assert.Equal("<disabled>", userEnterpriseAlternate.Current);
        Assert.Equal("Update", userEnterpriseAlternate.Action);
    }

    [Fact]
    public void PlannerPlansAllCallSpeedDialWhenPolicyAndBuildingBothConfigureIt()
    {
        var input = CreateInput();
        var withSpeedDial = input with
        {
            BuildingPatterns = new Dictionary<string, BuildingPattern>(
                input.BuildingPatterns, StringComparer.OrdinalIgnoreCase)
            {
                ["HS"] = input.BuildingPatterns["HS"] with
                {
                    AllCallNumber = "#9000",
                    AllCallRoutePartitionName = "Local",
                },
            },
            CompliancePolicies = new Dictionary<string, TemplateCompliancePolicy>(
                input.CompliancePolicies, StringComparer.OrdinalIgnoreCase)
            {
                ["HS-UserRoom"] = new TemplateCompliancePolicy(
                    [
                        .. input.CompliancePolicies["HS-UserRoom"].Slots,
                        new TemplateComplianceSlot(6, TemplateComplianceSlotKind.SpeedDial),
                    ]),
            },
        };

        var plan = ClassroomPhonePlanner.Create(withSpeedDial);

        Assert.NotNull(plan.AllCallSpeedDial);
        Assert.Equal(1, plan.AllCallSpeedDial!.BusyLampFieldIndex);
        Assert.Equal("#9000", plan.AllCallSpeedDial.Destination);
        Assert.Equal("Local", plan.AllCallSpeedDial.RoutePartitionName);
        Assert.True(plan.AllCallSpeedDial.Update);
        var speedDialChange = Assert.Single(plan.Changes.Where(change => change.Key == "phone.all-call"));
        Assert.Equal("#9000", speedDialChange.Target);
        Assert.Equal("Update BLF", speedDialChange.Action);
    }

    [Fact]
    public void PlannerMatchesExistingAllCallByBusyLampOrdinalDirectoryNumberAndPartition()
    {
        var input = CreateInput();
        var configured = input with
        {
            Phone = input.Phone with
            {
                BusyLampFields =
                [
                    new CucmPhoneBusyLampField(1, null, "All Call")
                    {
                        DirectoryNumber = "#9000",
                        RoutePartition = "Local",
                    },
                ],
            },
            BuildingPatterns = new Dictionary<string, BuildingPattern>(
                input.BuildingPatterns, StringComparer.OrdinalIgnoreCase)
            {
                ["HS"] = input.BuildingPatterns["HS"] with
                {
                    AllCallNumber = "#9000",
                    AllCallRoutePartitionName = "Local",
                },
            },
            CompliancePolicies = new Dictionary<string, TemplateCompliancePolicy>(
                input.CompliancePolicies, StringComparer.OrdinalIgnoreCase)
            {
                ["HS-UserRoom"] = new TemplateCompliancePolicy(
                    [
                        .. input.CompliancePolicies["HS-UserRoom"].Slots,
                        new TemplateComplianceSlot(6, TemplateComplianceSlotKind.SpeedDial),
                    ]),
            },
        };

        var plan = ClassroomPhonePlanner.Create(configured);

        Assert.NotNull(plan.AllCallSpeedDial);
        Assert.False(plan.AllCallSpeedDial!.Update);
        var speedDialChange = Assert.Single(plan.Changes, change => change.Key == "phone.all-call");
        Assert.Equal("#9000", speedDialChange.Current);
        Assert.Equal("Reapply BLF", speedDialChange.Action);

                var wrongPartition = ClassroomPhonePlanner.Create(configured with
                {
                        Phone = configured.Phone with
                        {
                                BusyLampFields =
                                [
                                        new CucmPhoneBusyLampField(1, null, "All Call")
                                        {
                                                DirectoryNumber = "#9000",
                                                RoutePartition = "Other",
                                        },
                                ],
                        },
                });
                Assert.True(wrongPartition.AllCallSpeedDial!.Update);
    }

        [Fact]
        public async Task LegacyPatternOnlyAllCallResolvesItsPartitionLive()
        {
                var handler = new RecordingCucmHandler(
                        """
                        <soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/">
                            <soapenv:Body>
                                <getLineResponse>
                                    <return>
                                        <line uuid="all-call-uuid">
                                            <pattern>#9000</pattern>
                                            <routePartitionName>Local</routePartitionName>
                                        </line>
                                    </return>
                                </getLineResponse>
                            </soapenv:Body>
                        </soapenv:Envelope>
                        """);
                using var cucm = CreateCucm(handler);

                var resolved = await ClassroomAllCallResolver.ResolveAsync(
                        cucm,
                        new BuildingPattern("HS-Rooms", [], AllCallNumber: "#9000"),
                        CancellationToken.None);

                Assert.Equal("#9000", resolved.AllCallNumber);
                Assert.Equal("Local", resolved.AllCallRoutePartitionName);
                var getLine = XDocument.Parse(handler.RequestBody!)
                        .Descendants()
                        .Single(element => element.Name.LocalName == "getLine");
                Assert.DoesNotContain(
                        getLine.Elements(),
                        element => element.Name.LocalName == "routePartitionName");
        }

        [Fact]
        public async Task MissingConfiguredAllCallFailsClearly()
        {
                var handler = new RecordingCucmHandler(
                        """
                        <soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/">
                            <soapenv:Body>
                                <soapenv:Fault>
                                    <faultcode>soapenv:Server</faultcode>
                                    <faultstring>Item not found</faultstring>
                                </soapenv:Fault>
                            </soapenv:Body>
                        </soapenv:Envelope>
                        """);
                using var cucm = CreateCucm(handler);

                var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                        ClassroomAllCallResolver.ResolveAsync(
                                cucm,
                                new BuildingPattern(
                                        "HS-Rooms",
                                        [],
                                        AllCallNumber: "#9000",
                                        AllCallRoutePartitionName: "Local"),
                                CancellationToken.None));

                Assert.Contains("Configured All Call DN '#9000' in partition 'Local' was not found", exception.Message);
        }

    [Fact]
    public void PlannerDoesNotTreatOrdinarySpeedDialAsConfiguredBlfHardkey()
    {
        var input = CreateInput();
        var configured = input with
        {
            Phone = input.Phone with
            {
                SpeedDials = [new CucmPhoneSpeedDial(1, "#9000", "All Call")],
            },
            BuildingPatterns = new Dictionary<string, BuildingPattern>(
                input.BuildingPatterns, StringComparer.OrdinalIgnoreCase)
            {
                ["HS"] = input.BuildingPatterns["HS"] with
                {
                    AllCallNumber = "#9000",
                    AllCallRoutePartitionName = "Local",
                },
            },
            CompliancePolicies = new Dictionary<string, TemplateCompliancePolicy>(
                input.CompliancePolicies, StringComparer.OrdinalIgnoreCase)
            {
                ["HS-UserRoom"] = new TemplateCompliancePolicy(
                    [
                        .. input.CompliancePolicies["HS-UserRoom"].Slots,
                        new TemplateComplianceSlot(6, TemplateComplianceSlotKind.SpeedDial),
                    ]),
            },
        };

        var plan = ClassroomPhonePlanner.Create(configured);

        Assert.NotNull(plan.AllCallSpeedDial);
        Assert.True(plan.AllCallSpeedDial!.Update);
        Assert.Equal([1], plan.AllCallSpeedDial.MisplacedRegularSpeedDialIndexes);
    }

    [Fact]
    public void PlannerLeavesAllCallUnmanagedWhenBuildingHasNoNumberConfigured()
    {
        var input = CreateInput();
        var withSpeedDialSlotOnly = input with
        {
            CompliancePolicies = new Dictionary<string, TemplateCompliancePolicy>(
                input.CompliancePolicies, StringComparer.OrdinalIgnoreCase)
            {
                ["HS-UserRoom"] = new TemplateCompliancePolicy(
                    [
                        .. input.CompliancePolicies["HS-UserRoom"].Slots,
                        new TemplateComplianceSlot(6, TemplateComplianceSlotKind.SpeedDial),
                    ]),
            },
        };

        var plan = ClassroomPhonePlanner.Create(withSpeedDialSlotOnly);

        Assert.Null(plan.AllCallSpeedDial);
        var speedDialChange = Assert.Single(plan.Changes.Where(change => change.Key == "phone.all-call"));
        Assert.Equal("<Not configured for building>", speedDialChange.Target);
        Assert.Equal("Configure via 'configure buildings'", speedDialChange.Action);
    }

    [Fact]
    public async Task SaveSendsAllCallSpeedDialWriteWhenConfigured()
    {
        var input = CreateInput();
        var withSpeedDial = input with
        {
            Phone = input.Phone with
            {
                SpeedDials =
                [
                    new CucmPhoneSpeedDial(1, "#9000", "All Call"),
                    new CucmPhoneSpeedDial(2, "#9000", "All Call"),
                ],
            },
            BuildingPatterns = new Dictionary<string, BuildingPattern>(
                input.BuildingPatterns, StringComparer.OrdinalIgnoreCase)
            {
                ["HS"] = input.BuildingPatterns["HS"] with
                {
                    AllCallNumber = "#9000",
                    AllCallRoutePartitionName = "Local",
                },
            },
            CompliancePolicies = new Dictionary<string, TemplateCompliancePolicy>(
                input.CompliancePolicies, StringComparer.OrdinalIgnoreCase)
            {
                ["HS-UserRoom"] = new TemplateCompliancePolicy(
                    [
                        .. input.CompliancePolicies["HS-UserRoom"].Slots,
                        new TemplateComplianceSlot(6, TemplateComplianceSlotKind.SpeedDial),
                    ]),
            },
        };
        var plan = ClassroomPhonePlanner.Create(withSpeedDial);
        var writer = new RecordingWriter();

        await ClassroomPhoneExecutor.ExecuteAsync(plan, writer);

        Assert.Contains("all-call-speed-dial", writer.Calls);
        Assert.Contains("remove-misplaced-all-call-speed-dial-1", writer.Calls);
        Assert.Contains("remove-misplaced-all-call-speed-dial-2", writer.Calls);
    }

    [Fact]
    public async Task SaveReappliesMatchingAllCallBlfAndRefreshesPhone()
    {
        var original = CreatePlan();
        var plan = original with
        {
            UpdatePhoneProfile = false,
            RoomLine = Converged(original.RoomLine),
            UserLine = Converged(original.UserLine!),
            AllCallSpeedDial = new ClassroomSpeedDialPlan(1, "#9000", "Local", "All Call", false, []),
            AddUserAssociation = false,
            RemovePreviousOwnerAssociation = false,
            UpdateDescription = false,
            RecordLocalAssignment = false,
        };
        var writer = new RecordingWriter();

        await ClassroomPhoneExecutor.ExecuteAsync(plan, writer);

        Assert.Equal(["all-call-speed-dial", "phone-configuration-refresh"], writer.Calls);

        static ClassroomLinePlan Converged(ClassroomLinePlan line) => line with
        {
            CreateDirectoryNumber = false,
            AssignLine = false,
            UpdateDirectoryNumber = false,
            UpdateDisplay = false,
            UpdateLabel = false,
            UpdateExternalMask = false,
        };
    }

    [Fact]
    public void PlannerRejectsIncompleteClassroomConfiguration()
    {
        var input = CreateInput() with
        {
            UserTemplate = CreateInput().UserTemplate! with { ExternalPhoneNumberMask = null },
        };

        var exception = Assert.Throws<InvalidOperationException>(() => ClassroomPhonePlanner.Create(input));

        Assert.Contains("externalPhoneNumberMask", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExistingUserDnInDefaultPartitionIsAssignedWithoutCreatingIt()
    {
        var input = CreateInput();
        var phone = input.Phone with { OwnerUserName = input.User!.UserId, Lines = [] };
        var handler = new RecordingCucmHandler(
            """
            <soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/">
              <soapenv:Body>
                <getLineResponse><return><line uuid="existing-uuid">
                  <pattern>1234</pattern>
                  <routePartitionName>AllPhones</routePartitionName>
                </line></return></getLineResponse>
              </soapenv:Body>
            </soapenv:Envelope>
            """);
        using var cucm = CreateCucm(handler);
        var partition = DirectoryNumberLookup.ResolveRoutePartition(null, " AllPhones ");

        var existing = await DirectoryNumberLookup.GetForPhoneLineAsync(
            cucm, "1234", partition, phone, 2, CancellationToken.None);
        var plan = ClassroomPhonePlanner.Create(input with
        {
            Phone = phone,
            PreviousOwner = null,
            UserDid = input.UserDid! with { RoutePartitionName = partition },
            UserDirectoryNumber = existing,
        });
        var writer = new RecordingWriter();
        await ClassroomPhoneExecutor.ExecuteAsync(plan, writer);

        var request = XDocument.Parse(handler.RequestBody!);
        Assert.Equal("AllPhones", request.Descendants().Single(
            element => element.Name.LocalName == "routePartitionName").Value);
        Assert.NotNull(existing);
        Assert.Equal("AllPhones", plan.UserLine!.RoutePartitionName);
        Assert.False(plan.UserLine!.CreateDirectoryNumber);
        Assert.True(plan.UserLine.AssignLine);
        Assert.DoesNotContain("create-User", writer.Calls);
    }

    [Fact]
    public void RoomOnlyScopeExcludesEveryUserLineOperationAndAssociation()
    {
        var plan = ClassroomPhonePlanner.Create(
            CreateInput() with { Scope = ClassroomApplyScope.RoomOnly });

        Assert.False(plan.UserLine!.CreateDirectoryNumber);
        Assert.False(plan.UserLine.AssignLine);
        Assert.False(plan.UserLine.UpdateDirectoryNumber);
        Assert.False(plan.UserLine.UpdateDisplay);
        Assert.False(plan.UserLine.UpdateLabel);
        Assert.False(plan.UserLine.UpdateExternalMask);
        Assert.False(plan.AddUserAssociation);
        Assert.False(plan.RemovePreviousOwnerAssociation);
        Assert.False(plan.RecordLocalAssignment);
        Assert.Null(plan.PreviousOwnerUserId);
        Assert.True(plan.RoomLine.CreateDirectoryNumber);
        Assert.True(plan.RoomLine.AssignLine);

        var userDnChange = Assert.Single(plan.Changes.Where(change => change.Key == "user.dn"));
        Assert.Equal("<Not applied>", userDnChange.Target);
        Assert.Equal("Skip (excluded)", userDnChange.Action);
    }

    [Fact]
    public void UserOnlyScopeExcludesEveryRoomLineOperation()
    {
        var plan = ClassroomPhonePlanner.Create(
            CreateInput() with { Scope = ClassroomApplyScope.UserOnly });

        Assert.False(plan.RoomLine.CreateDirectoryNumber);
        Assert.False(plan.RoomLine.AssignLine);
        Assert.False(plan.RoomLine.UpdateDirectoryNumber);
        Assert.False(plan.RoomLine.UpdateDisplay);
        Assert.False(plan.RoomLine.UpdateLabel);
        Assert.False(plan.RoomLine.UpdateExternalMask);
        Assert.True(plan.UserLine!.CreateDirectoryNumber);
        Assert.True(plan.UserLine.AssignLine);
        Assert.True(plan.AddUserAssociation);

        var roomDnChange = Assert.Single(plan.Changes.Where(change => change.Key == "room.dn"));
        Assert.Equal("<Not applied>", roomDnChange.Target);
        Assert.Equal("Skip (excluded)", roomDnChange.Action);
    }

    [Fact]
    public void UserOnlyScopeStillAppliesConfiguredAllCallBlf()
    {
        var input = CreateInput();
        var plan = ClassroomPhonePlanner.Create(input with
        {
            Scope = ClassroomApplyScope.UserOnly,
            BuildingPatterns = new Dictionary<string, BuildingPattern>(
                input.BuildingPatterns, StringComparer.OrdinalIgnoreCase)
            {
                ["HS"] = input.BuildingPatterns["HS"] with
                {
                    AllCallNumber = "#9000",
                    AllCallRoutePartitionName = "Local",
                },
            },
            CompliancePolicies = new Dictionary<string, TemplateCompliancePolicy>(
                input.CompliancePolicies, StringComparer.OrdinalIgnoreCase)
            {
                ["HS-UserRoom"] = new TemplateCompliancePolicy(
                    [
                        .. input.CompliancePolicies["HS-UserRoom"].Slots,
                        new TemplateComplianceSlot(6, TemplateComplianceSlotKind.SpeedDial),
                    ]),
            },
        });

        Assert.NotNull(plan.AllCallSpeedDial);
        Assert.Equal("#9000", plan.AllCallSpeedDial!.Destination);
        Assert.Equal("Local", plan.AllCallSpeedDial.RoutePartitionName);
        Assert.Equal(
            "Update BLF",
            Assert.Single(plan.Changes, change => change.Key == "phone.all-call").Action);
    }

    [Fact]
    public async Task WriterUsesInternalDirectoryNumberAndPartitionForAllCall()
    {
        var handler = new RecordingCucmHandler();
        using var cucm = new CucmService(
            new CucmServiceConfig(
                "https://cucm.invalid/axl/",
                "14.0",
                "test-user",
                "test-password"),
            new HttpClient(handler));
        var writer = new CucmClassroomPhoneWriter(
            cucm,
            new UserDidStore(Path.Combine(Path.GetTempPath(), $"cucm-writer-{Guid.NewGuid():N}")));

        await writer.UpdateAllCallSpeedDialAsync(
            "SEP0001",
            new ClassroomSpeedDialPlan(1, "#9000", "Local", "All Call", true, []),
            CancellationToken.None);

        var busyLampField = XDocument.Parse(handler.RequestBody!)
            .Descendants()
            .Single(element => element.Name.LocalName == "busyLampField");
        Assert.Equal(
            ["blfDirn", "routePartition", "label", "index"],
            busyLampField.Elements().Select(element => element.Name.LocalName));
        Assert.Equal("#9000", busyLampField.Elements().Single(e => e.Name.LocalName == "blfDirn").Value);
        Assert.Equal(
            "Local",
            busyLampField.Elements().Single(e => e.Name.LocalName == "routePartition").Value);
    }

    [Fact]
    public void UserDnNoAnswerForwardsToVoiceMailWithoutChangingOtherForwardTargets()
    {
        var plan = ClassroomPhonePlanner.Create(CreateInput() with
        {
            UserForwardCallingSearchSpaceName = "Subscribe",
            UserNoAnswerRingDurationSeconds = 20,
        });

        Assert.True(plan.UserLine!.ForwardNoAnswerToVoiceMail);
        Assert.False(plan.RoomLine.ForwardNoAnswerToVoiceMail);

        var userForwards = CucmClassroomPhoneWriter.BuildForwardSettings(plan.UserLine);
        Assert.False(userForwards.All!.ForwardToVoiceMail);
        Assert.False(userForwards.Busy!.ForwardToVoiceMail);
        Assert.True(userForwards.NoAnswer!.ForwardToVoiceMail);
        Assert.True(userForwards.NoAnswerInternal!.ForwardToVoiceMail);
        Assert.Equal(20, userForwards.NoAnswer.NoAnswerRingDurationSeconds);
        Assert.False(userForwards.NoCoverage!.ForwardToVoiceMail);
        Assert.False(userForwards.NotRegistered!.ForwardToVoiceMail);
    }

    [Fact]
    public void PlannerTreatsUserDnNoAnswerVoiceMailPolicyAsConverged()
    {
        var forwarding = new CucmCallForwardSettings(
            ForwardToVoiceMail: false, CallingSearchSpaceName: "Subscribe");
        var noAnswer = forwarding with
        {
            ForwardToVoiceMail = true,
            NoAnswerRingDurationSeconds = 20,
        };
        var userDirectoryNumber = new CucmDirectoryNumber(
            "user-dn-uuid", "1234", "User DID 1234", null, "Users-PT", "Users-CSS", "Users-VM",
            forwarding, "Alice Example",
            CallForwardBusy: forwarding,
            CallForwardBusyInternal: forwarding,
            CallForwardNoAnswer: noAnswer,
            CallForwardNoAnswerInternal: noAnswer,
            CallForwardNoCoverage: forwarding,
            CallForwardNoCoverageInternal: forwarding,
            CallForwardOnFailure: forwarding,
            CallForwardNotRegistered: forwarding,
            CallForwardNotRegisteredInternal: forwarding,
            ExternalPresentationNumber: "5551234",
            ExternalPresentationName: "Alice Example",
            EnterpriseAlternateNumberMask: "5551234",
            UseEnterpriseAlternateNumber: true);

        var plan = ClassroomPhonePlanner.Create(CreateInput() with
        {
            UserDirectoryNumber = userDirectoryNumber,
            UserForwardCallingSearchSpaceName = "Subscribe",
            UserNoAnswerRingDurationSeconds = 20,
        });

        Assert.False(plan.UserLine!.UpdateDirectoryNumber);
    }

    [Fact]
    public void PartialScopeDoesNotRequireTheResultingPhoneToBeFullyCompliant()
    {
        // With an empty phone and only the room slot included, the user slot stays unfilled —
        // which would fail the full "Both" compliance check but must not block a partial apply.
        var plan = ClassroomPhonePlanner.Create(
            CreateInput() with { Scope = ClassroomApplyScope.RoomOnly });

        Assert.Equal(ClassroomApplyScope.RoomOnly, plan.Scope);
    }

    [Fact]
    public async Task SaveOnlySendsRoomOperationsWhenScopeIsRoomOnly()
    {
        var writer = new RecordingWriter();
        var plan = ClassroomPhonePlanner.Create(
            CreateInput() with { Scope = ClassroomApplyScope.RoomOnly });

        var result = await ClassroomPhoneExecutor.ExecuteAsync(plan, writer);

        Assert.DoesNotContain(writer.Calls, call => call.Contains("User", StringComparison.Ordinal));
        Assert.DoesNotContain(writer.Calls, call => call == "selected-user-association");
        Assert.DoesNotContain(writer.Calls, call => call == "local-assignment");
        Assert.Contains("create-Room", writer.Calls);
        Assert.Contains("phone-line-appearances", writer.Calls);
        Assert.NotEmpty(result.CompletedOperations);
    }

    [Fact]
    public void SharedRoomUsesExistingClassroomPolicyWithoutUserInputs()
    {
        var input = CreateSharedRoomInput();
        var plan = ClassroomPhonePlanner.Create(input);

        Assert.Equal(["phones", "shared-room", "SEP0001"], ClassroomWorkflowNavigation.SharedRoom("SEP0001"));
        Assert.Equal(ClassroomWorkflowNavigation.SharedRoomIdentity, plan.UserId);
        Assert.Equal("HS-UserRoom", plan.PhoneTemplateName);
        Assert.Equal(4, plan.RoomLine.Index);
        Assert.Null(plan.UserLine);
        Assert.Equal(ClassroomApplyScope.RoomOnly, plan.Scope);
        Assert.False(plan.AddUserAssociation);
        Assert.False(plan.RemovePreviousOwnerAssociation);
        Assert.False(plan.RecordLocalAssignment);
        Assert.DoesNotContain(plan.Changes, change => change.Key.StartsWith("user.", StringComparison.Ordinal));
        Assert.Equal("HS-UserRoom", input.BuildingPatterns["HS"].PhoneTemplateName);
        Assert.Single(input.CompliancePolicies);
        Assert.Equal(plan.Fingerprint, ClassroomPhonePlanner.Create(input).Fingerprint);
        Assert.Equal(plan.UserId, ClassroomWorkflowNavigation.Save(plan)[3]);
        Assert.Equal("shared", ClassroomWorkflowNavigation.Save(plan)[6]);
        Assert.Equal(ClassroomApplyScope.RoomOnly, ClassroomApplyScopes.Parse("shared"));
    }

    [Fact]
    public void SharedRoomNavigationGoesStraightToBuildingAndRoom()
    {
        Assert.Equal(
            ["phones", "shared-room-number", "SEP0001", "HS"],
            ClassroomWorkflowNavigation.SharedRoomBuilding("SEP0001", "HS"));
        Assert.Equal(
            ["phones", "classroom-review", "SEP0001", ClassroomWorkflowNavigation.SharedRoomIdentity, "HS", "130", "shared"],
            ClassroomWorkflowNavigation.SharedRoomReview("SEP0001", "HS", "130"));
    }

    [Fact]
    public void SharedRoomRejectsInvalidScopeAndOccupiedRoomSlot()
    {
        var input = CreateSharedRoomInput();
        Assert.Throws<InvalidOperationException>(() =>
            ClassroomPhonePlanner.Create(input with { Scope = ClassroomApplyScope.Both }));

        var occupied = new CucmPhoneLineAppearance(4, "1234", "Users-PT", null, null, null, null);
        var error = Assert.Throws<InvalidOperationException>(() =>
            ClassroomPhonePlanner.Create(input with { Phone = input.Phone with { Lines = [occupied] } }));
        Assert.Contains("will not replace", error.Message);
    }

    [Fact]
    public void SharedRoomFingerprintIncludesPolicySlot()
    {
        var input = CreateSharedRoomInput();
        var policies = new Dictionary<string, TemplateCompliancePolicy>(input.CompliancePolicies)
        {
            ["HS-UserRoom"] = new([
                new TemplateComplianceSlot(2, TemplateComplianceSlotKind.User),
                new TemplateComplianceSlot(5, TemplateComplianceSlotKind.Room),
            ]),
        };
        Assert.NotEqual(
            ClassroomPhonePlanner.Create(input).Fingerprint,
            ClassroomPhonePlanner.Create(input with { CompliancePolicies = policies }).Fingerprint);
    }

    [Fact]
    public void SharedRoomFallsBackToExistingPhoneTemplateWhenBuildingHasNone()
    {
        var input = CreateSharedRoomInput();
        var buildings = new Dictionary<string, BuildingPattern>(input.BuildingPatterns)
        {
            ["HS"] = input.BuildingPatterns["HS"] with { PhoneTemplateName = null },
        };
        var plan = ClassroomPhonePlanner.Create(input with
        {
            BuildingPatterns = buildings,
            Phone = input.Phone with { PhoneTemplateName = "HS-UserRoom" },
        });

        Assert.Equal("HS-UserRoom", plan.PhoneTemplateName);
        Assert.Equal(4, plan.RoomLine.Index);
        Assert.Null(plan.UserLine);
    }

    [Fact]
    public void SharedRoomDoesNotChangeTemplateWhileOtherLinesExist()
    {
        var input = CreateSharedRoomInput();
        var otherLine = new CucmPhoneLineAppearance(2, "1234", "Users-PT", null, null, null, null);
        var withOtherLine = input with { Phone = input.Phone with { Lines = [otherLine] } };
        var error = Assert.Throws<InvalidOperationException>(() => ClassroomPhonePlanner.Create(withOtherLine));
        Assert.Contains("other line appearances", error.Message);

        var plan = ClassroomPhonePlanner.Create(withOtherLine with
        {
            Phone = withOtherLine.Phone with { PhoneTemplateName = "HS-UserRoom" },
        });
        Assert.Null(plan.UserLine);
    }

    [Fact]
    public async Task SharedRoomExecutionDoesNotWriteUserOrInventory()
    {
        var input = CreateSharedRoomInput();
        var otherLine = new CucmPhoneLineAppearance(2, "1234", "Users-PT", null, null, null, null);
        var plan = ClassroomPhonePlanner.Create(input with
        {
            Phone = input.Phone with { PhoneTemplateName = "HS-UserRoom", Lines = [otherLine] },
        });
        var writer = new RecordingWriter();

        await ClassroomPhoneExecutor.ExecuteAsync(plan, writer);

        Assert.Contains("create-Room", writer.Calls);
        Assert.Contains("phone-line-appearances", writer.Calls);
        Assert.DoesNotContain(writer.Calls, call => call.Contains("User", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain("previous-owner-association", writer.Calls);
        Assert.DoesNotContain("local-assignment", writer.Calls);
    }

    [Fact]
    public async Task SharedRoomLineWriterKeepsOtherLinesAndOmitsOwner()
    {
        var input = CreateSharedRoomInput();
        var otherLine = new CucmPhoneLineAppearance(2, "1234", "Users-PT", null, null, null, null);
        var plan = ClassroomPhonePlanner.Create(input with
        {
            Phone = input.Phone with { PhoneTemplateName = "HS-UserRoom", Lines = [otherLine] },
        });
        var handler = new RecordingCucmHandler(
            """
            <soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/">
              <soapenv:Body><getPhoneResponse><return><phone>
                <name>SEP0001</name><lines><line><index>2</index>
                  <dirn><pattern>1234</pattern><routePartitionName>Users-PT</routePartitionName></dirn>
                </line></lines>
              </phone></return></getPhoneResponse></soapenv:Body>
            </soapenv:Envelope>
            """);
        using var cucm = CreateCucm(handler);
        var writer = new CucmClassroomPhoneWriter(cucm, new UserDidStore(Path.GetTempPath()));
        await writer.UpdateLineAppearancesAsync(plan, CancellationToken.None);

        var request = XDocument.Parse(handler.RequestBody!);
        Assert.DoesNotContain(request.Descendants(), element => element.Name.LocalName == "ownerUserName");
        var lines = request.Descendants().Where(element => element.Name.LocalName == "line").ToArray();
        Assert.Contains(lines, line => line.Elements().Any(element =>
            element.Name.LocalName == "index" && element.Value == "2") &&
            line.Descendants().Any(element => element.Name.LocalName == "pattern" && element.Value == "1234"));
        Assert.Contains(lines, line => line.Elements().Any(element =>
            element.Name.LocalName == "index" && element.Value == "4") &&
            line.Descendants().Any(element => element.Name.LocalName == "pattern" && element.Value == "130"));
    }

    [Fact]
    public async Task SharedRoomPhoneProfileWriterDoesNotChangeOwner()
    {
        var plan = ClassroomPhonePlanner.Create(CreateSharedRoomInput());
        var handler = new RecordingCucmHandler();
        using var cucm = CreateCucm(handler);
        var writer = new CucmClassroomPhoneWriter(cucm, new UserDidStore(Path.GetTempPath()));
        await writer.UpdatePhoneProfileAsync(plan, CancellationToken.None);

        var request = XDocument.Parse(handler.RequestBody!);
        Assert.DoesNotContain(request.Descendants(), element => element.Name.LocalName == "ownerUserName");
        Assert.Contains(request.Descendants(), element =>
            element.Name.LocalName == "phoneTemplateName" && element.Value == "HS-UserRoom");
    }

    [Theory]
    [InlineData("Update", "CHANGED: Update")]
    [InlineData("Create and assign", "CHANGED: Create and assign")]
    [InlineData("No change", "No change")]
    [InlineData("Skip (excluded)", "Skip (excluded)")]
    [InlineData("Not managed", "Not managed")]
    [InlineData("Configure via 'configure buildings'", "Configure via 'configure buildings'")]
    [InlineData("Reapply BLF", "Reapply BLF")]
    [InlineData("Reapply BLF; remove 1 misplaced regular speed dial(s)", "CHANGED: Reapply BLF; remove 1 misplaced regular speed dial(s)")]
    public void ReviewMarksActualChangesUsingPlainText(string action, string expected) =>
        Assert.Equal(expected, ClassroomReview.FormatAction(new("key", "field", "current", "target", action)));

    [Fact]
    public void PlannerRefusesToPlanWithoutDeviceCallingSearchSpace()
    {
        var input = CreateInput() with { DeviceCallingSearchSpace = null };

        var exception = Assert.Throws<InvalidOperationException>(() => ClassroomPhonePlanner.Create(input));

        Assert.Contains("building 'HS'", exception.Message, StringComparison.Ordinal);
        Assert.Contains("'vt cucm configure' > Buildings", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PlannerAppliesBuildingCssToPhoneDeviceNotUserDn()
    {
        var input = CreateInput() with
        {
            CurrentDeviceCallingSearchSpaceName = "Old_Device_CSS",
            DeviceCallingSearchSpace = new DeviceCallingSearchSpaceResolution(
                "HS_Internal_Local_231_FAC",
                DeviceCallingSearchSpaceSource.Building),
        };

        var plan = ClassroomPhonePlanner.Create(input);

        Assert.True(plan.UpdateDeviceCallingSearchSpace);
        Assert.Equal("HS_Internal_Local_231_FAC", plan.DeviceCallingSearchSpaceName);
        // The user DN keeps its own (inventory/global) CSS; the building CSS never lands on the line.
        Assert.Equal("Users-CSS", plan.UserLine!.CallingSearchSpaceName);
        Assert.Null(plan.RoomLine.CallingSearchSpaceName);
        var change = Assert.Single(plan.Changes, change => change.Key == "phone.device-css");
        Assert.Equal("Old_Device_CSS", change.Current);
        Assert.Equal("HS_Internal_Local_231_FAC", change.Target);
        Assert.Equal("Update", change.Action);
        Assert.Contains("building HS", change.Field, StringComparison.Ordinal);

        var writer = new RecordingWriter();
        await ClassroomPhoneExecutor.ExecuteAsync(plan, writer);
        Assert.Equal("phone-device-css", writer.Calls[1]);
        Assert.Equal("phone-profile", writer.Calls[0]);
    }

    [Fact]
    public void PlannerSkipsDeviceCssWriteWhenAlreadyApplied()
    {
        var plan = ClassroomPhonePlanner.Create(CreateInput());

        Assert.False(plan.UpdateDeviceCallingSearchSpace);
        Assert.Equal(
            "No change",
            Assert.Single(plan.Changes, change => change.Key == "phone.device-css").Action);
    }

    [Fact]
    public void DeviceCssChangeIsPartOfReviewedFingerprint()
    {
        var first = ClassroomPhonePlanner.Create(CreateInput());
        var other = ClassroomPhonePlanner.Create(CreateInput() with
        {
            DeviceCallingSearchSpace = new DeviceCallingSearchSpaceResolution(
                "Other_CSS",
                DeviceCallingSearchSpaceSource.ModuleDefault),
        });

        Assert.NotEqual(first.Fingerprint, other.Fingerprint);
    }

    [Fact]
    public void SaveNavigationCarriesOnlyOneTimeSelectedDeviceCss()
    {
        var building = ClassroomPhonePlanner.Create(CreateInput());
        var selected = ClassroomPhonePlanner.Create(CreateInput() with
        {
            DeviceCallingSearchSpace = new DeviceCallingSearchSpaceResolution(
                "Picked_CSS",
                DeviceCallingSearchSpaceSource.Selected),
        });

        Assert.Equal(8, ClassroomWorkflowNavigation.Save(building).Count);
        var selectedRoute = ClassroomWorkflowNavigation.Save(selected);
        Assert.Equal(9, selectedRoute.Count);
        Assert.Equal("Picked_CSS", selectedRoute[^1]);
    }

    [Fact]
    public async Task SharedRoomPlanAlsoAppliesDeviceCss()
    {
        var plan = ClassroomPhonePlanner.Create(CreateSharedRoomInput() with
        {
            CurrentDeviceCallingSearchSpaceName = null,
        });

        Assert.True(plan.UpdateDeviceCallingSearchSpace);
        var writer = new RecordingWriter();
        await ClassroomPhoneExecutor.ExecuteAsync(plan, writer);
        Assert.Contains("phone-device-css", writer.Calls);
    }

    [Fact]
    public async Task DeviceCssWriterSendsPhoneLevelCallingSearchSpace()
    {
        var plan = ClassroomPhonePlanner.Create(CreateInput() with
        {
            CurrentDeviceCallingSearchSpaceName = null,
        });
        var handler = new RecordingCucmHandler();
        using var cucm = CreateCucm(handler);
        var writer = new CucmClassroomPhoneWriter(cucm, new UserDidStore(Path.GetTempPath()));

        await writer.UpdateDeviceCallingSearchSpaceAsync(plan, CancellationToken.None);

        var request = XDocument.Parse(handler.RequestBody!);
        var operation = Assert.Single(request.Descendants(), element => element.Name.LocalName == "updatePhone");
        Assert.Equal("SEP0001", operation.Elements().Single(element => element.Name.LocalName == "name").Value);
        Assert.Equal(
            "HS_Internal_Local_231_FAC",
            operation.Elements().Single(element => element.Name.LocalName == "callingSearchSpaceName").Value);
        Assert.DoesNotContain(request.Descendants(), element => element.Name.LocalName is "lines" or "line");
    }

    private static ClassroomPhonePlanInput CreateSharedRoomInput()
    {
        var input = CreateInput();
        return input with
        {
            User = null,
            UserDid = null,
            UserDidUsesInventoryFallback = false,
            PreviousOwner = null,
            UserTemplate = null,
            Scope = ClassroomApplyScope.RoomOnly,
            SharedRoom = true,
        };
    }

    [Fact]
    public void PlannerRejectsADisplayValueThatExceedsCucmsThirtyCharacterLimit()
    {
        var input = CreateInput() with
        {
            UserTemplate = CreateInput().UserTemplate! with
            {
                Display = "Public Schools of Petoskey:{userDisplayName}",
            },
        };

        var exception = Assert.Throws<InvalidOperationException>(() => ClassroomPhonePlanner.Create(input));

        Assert.Contains("30-character limit", exception.Message, StringComparison.Ordinal);
        Assert.Contains("'display'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void PlannerRejectsALabelValueContainingACharacterCucmForbids()
    {
        var input = CreateInput() with
        {
            UserTemplate = CreateInput().UserTemplate! with { Label = "{userDisplayName} <Line>" },
        };

        var exception = Assert.Throws<InvalidOperationException>(() => ClassroomPhonePlanner.Create(input));

        Assert.Contains("'label'", exception.Message, StringComparison.Ordinal);
        Assert.Contains("does not allow", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SaveExecutesRequiredOperationsInDependencyOrder()
    {
        var writer = new RecordingWriter();

        var result = await ClassroomPhoneExecutor.ExecuteAsync(CreatePlan(), writer);

        Assert.Equal(
            [
                "phone-profile",
                "create-Room",
                "dn-options-Room",
                "create-User",
                "dn-options-User",
                "selected-user-association",
                "previous-owner-association",
                "phone-line-appearances",
                "phone-description",
                "local-assignment",
                "phone-configuration-refresh",
            ],
            writer.Calls);
        Assert.Equal(11, result.CompletedOperations.Count);
    }

    [Fact]
    public async Task SaveSkipsAllWritesWhenReviewedStateIsAlreadyConverged()
    {
        var initial = CreatePlan();
        var convergedInput = CreateInput() with
        {
            Phone = CreateInput().Phone with
            {
                Description = initial.Description,
                DevicePoolName = initial.DevicePoolName,
                LocationName = initial.LocationName,
                PhoneTemplateName = initial.PhoneTemplateName,
                OwnerUserName = initial.UserId,
                Lines =
                [
                    ToAppearance(initial.UserLine!),
                    ToAppearance(initial.RoomLine),
                ],
            },
            User = CreateInput().User! with
            {
                AssociatedDevices = ["SEP0001", "SEPOTHER"],
            },
            UserDid = CreateInput().UserDid! with
            {
                Assignment = new UserDidAssignment(
                    "SEP0001",
                    initial.UserLine!.Index,
                    "alice",
                    initial.UserLine.RoutePartitionName,
                    DateTimeOffset.UnixEpoch),
            },
            UserDirectoryNumber = ToDirectoryNumber(initial.UserLine),
            RoomDirectoryNumber = ToDirectoryNumber(initial.RoomLine),
            PreviousOwner = null,
        };
        var converged = ClassroomPhonePlanner.Create(convergedInput);
        var writer = new RecordingWriter();

        var result = await ClassroomPhoneExecutor.ExecuteAsync(converged, writer);

        Assert.Empty(writer.Calls);
        Assert.Empty(result.CompletedOperations);
        Assert.All(converged.Changes, change => Assert.Equal("No change", change.Action));
    }

    [Fact]
    public async Task SaveReportsCompletedOperationsAndStopsAfterPartialFailure()
    {
        var writer = new RecordingWriter("phone-line-appearances");

        var exception = await Assert.ThrowsAsync<ClassroomPhoneApplyException>(() =>
            ClassroomPhoneExecutor.ExecuteAsync(CreatePlan(), writer));

        Assert.Equal("phone-line-appearances", exception.FailedOperation);
        Assert.Equal(
            [
                "phone-profile",
                "room-line-4-create-dn",
                "room-line-4-dn-options",
                "user-line-2-create-dn",
                "user-line-2-dn-options",
                "selected-user-association",
                "previous-owner-association",
            ],
            exception.CompletedOperations);
        Assert.Equal(
            [
                "phone-profile",
                "create-Room",
                "dn-options-Room",
                "create-User",
                "dn-options-User",
                "selected-user-association",
                "previous-owner-association",
                "phone-line-appearances",
            ],
            writer.Calls);
        Assert.Contains("No automatic rollback", exception.Message, StringComparison.Ordinal);
        Assert.Contains("Synthetic write failure.", exception.Message, StringComparison.Ordinal);
        Assert.IsType<InvalidOperationException>(exception.InnerException);
    }

    [Fact]
    public void PlannerDoesNotRecordInventoryAssignmentForUsersAssignedDn()
    {
        var plan = ClassroomPhonePlanner.Create(CreateInput() with
        {
            UserDidUsesInventoryFallback = false,
        });

        Assert.False(plan.RecordLocalAssignment);
        var inventoryChange = Assert.Single(
            plan.Changes.Where(change => change.Key == "inventory.assignment"));
        Assert.Equal("Not used", inventoryChange.Current);
        Assert.Equal("Not used", inventoryChange.Target);
        Assert.Equal("No change", inventoryChange.Action);
    }

    private static ClassroomPhonePlan CreatePlan() =>
        ClassroomPhonePlanner.Create(CreateInput());

    private static ClassroomPhonePlanInput CreateInput()
    {
        var phone = new CucmPhone(
            "phone-uuid",
            "SEP0001",
            "Legacy description",
            "Cisco 8861",
            "Cisco 8861",
            "SIP",
            "old-owner",
            [],
            "Old Pool",
            "Old-Template",
            LocationName: "Old Location");
        var user = new CucmUser(
            "user-uuid",
            "alice",
            "Alice",
            null,
            "Example",
            "Alice Example",
            null,
            null,
            "1234",
            null,
            ["SEPOTHER"]);
        var previousOwner = new CucmUser(
            "previous-user-uuid",
            "old-owner",
            null,
            null,
            null,
            "Previous Owner",
            null,
            null,
            null,
            null,
            ["SEP0001", "SEPOtherOldPhone"]);
        var buildingPatterns = new Dictionary<string, BuildingPattern>(StringComparer.OrdinalIgnoreCase)
        {
            ["HS"] = new BuildingPattern(
                "HS-Rooms",
                ["HS-Legacy"],
                "HS-UserRoom",
                "HS-Classroom",
                RoomExternalPhoneNumberMask: "555{room}",
                LocationName: "PHS"),
        };
        var policies = new Dictionary<string, TemplateCompliancePolicy>(StringComparer.OrdinalIgnoreCase)
        {
            ["HS-UserRoom"] = new TemplateCompliancePolicy(
                [
                    new TemplateComplianceSlot(2, TemplateComplianceSlotKind.User),
                    new TemplateComplianceSlot(4, TemplateComplianceSlotKind.Room),
                ]),
        };
        var roomTemplate = new LineTemplate(
            LineTemplateKind.Room,
            null,
            "Room {room}",
            "{building} Room {room}",
            "Room {room}",
            "555{room}",
            false,
            "Rooms-VM");
        var userTemplate = new LineTemplate(
            LineTemplateKind.User,
            null,
            "{userDisplayName}",
            "{userDisplayName}",
            "{userDisplayName}",
            "555{pattern}",
            true,
            "Users-VM");

        return new ClassroomPhonePlanInput(
            phone,
            user,
            new UserDid("1234", "Users-PT", "User DID 1234", "Users-CSS", "Users-VM"),
            UserDidUsesInventoryFallback: true,
            UserDirectoryNumber: null,
            RoomDirectoryNumber: null,
            previousOwner,
            buildingPatterns,
            policies,
            "HS",
            "130",
            roomTemplate,
            userTemplate,
            DeviceCallingSearchSpace: new DeviceCallingSearchSpaceResolution(
                "HS_Internal_Local_231_FAC",
                DeviceCallingSearchSpaceSource.Building),
            CurrentDeviceCallingSearchSpaceName: "HS_Internal_Local_231_FAC");
    }

    private static CucmPhoneLineAppearance ToAppearance(ClassroomLinePlan line) =>
        new(
            line.Index,
            line.Pattern,
            line.RoutePartitionName,
            line.Label,
            line.Display,
            line.Display,
            line.ExternalPhoneNumberMask);

    private static CucmDirectoryNumber ToDirectoryNumber(ClassroomLinePlan line) =>
        new(
            $"{line.Kind}-uuid",
            line.Pattern,
            line.Description,
            "Device",
            line.RoutePartitionName,
            line.CallingSearchSpaceName,
            line.VoiceMailProfileName,
            new CucmCallForwardSettings(),
            line.AlertingName,
            ExternalPresentationNumber: line.ExternalPresentationNumber,
            ExternalPresentationName: line.ExternalPresentationName,
            EnterpriseAlternateNumberMask: line.EnterpriseAlternateNumberMask,
            UseEnterpriseAlternateNumber: line.EnterpriseAlternateNumberMask is not null);

        private static CucmService CreateCucm(HttpMessageHandler handler) =>
            new(
                new CucmServiceConfig(
                    "https://cucm.invalid/axl/",
                    "14.0",
                    "test-user",
                    "test-password"),
                new HttpClient(handler));

        private sealed class RecordingCucmHandler(string? responseBody = null) : HttpMessageHandler
        {
                internal string? RequestBody { get; private set; }

                protected override async Task<HttpResponseMessage> SendAsync(
                        HttpRequestMessage request,
                        CancellationToken cancellationToken)
                {
                        RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
                        return new HttpResponseMessage(HttpStatusCode.OK)
                        {
                            Content = new StringContent(responseBody ??
                                        """
                                        <soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/">
                                            <soapenv:Body>
                                                <getPhoneResponse>
                                                    <return>
                                                        <phone>
                                                            <name>SEP0001</name>
                                                            <lines />
                                                            <busyLampFields />
                                                        </phone>
                                                    </return>
                                                </getPhoneResponse>
                                            </soapenv:Body>
                                        </soapenv:Envelope>
                                        """),
                        };
                }
        }

    private sealed class RecordingWriter(string? failAt = null) : IClassroomPhoneWriter
    {
        internal List<string> Calls { get; } = [];

        public Task UpdatePhoneProfileAsync(
            ClassroomPhonePlan plan,
            CancellationToken cancellationToken) => Record("phone-profile");

        public Task UpdateDeviceCallingSearchSpaceAsync(
            ClassroomPhonePlan plan,
            CancellationToken cancellationToken) => Record("phone-device-css");

        public Task CreateDirectoryNumberAsync(
            ClassroomLinePlan line,
            CancellationToken cancellationToken) => Record($"create-{line.Kind}");

        public Task UpdateLineAppearancesAsync(
            ClassroomPhonePlan plan,
            CancellationToken cancellationToken) => Record("phone-line-appearances");

        public Task UpdateDirectoryNumberAsync(
            ClassroomLinePlan line,
            CancellationToken cancellationToken) => Record($"dn-options-{line.Kind}");

        public Task UpdateAllCallSpeedDialAsync(
            string phoneName,
            ClassroomSpeedDialPlan speedDial,
            CancellationToken cancellationToken) => Record("all-call-speed-dial");

        public Task RemoveRegularSpeedDialAsync(
            string phoneName,
            int speedDialIndex,
            CancellationToken cancellationToken) =>
            Record($"remove-misplaced-all-call-speed-dial-{speedDialIndex}");

        public Task UpdateUserAssociationAsync(
            ClassroomPhonePlan plan,
            CancellationToken cancellationToken) => Record("selected-user-association");

        public Task UpdatePreviousOwnerAssociationAsync(
            ClassroomPhonePlan plan,
            CancellationToken cancellationToken) => Record("previous-owner-association");

        public Task UpdateDescriptionAsync(
            ClassroomPhonePlan plan,
            CancellationToken cancellationToken) => Record("phone-description");

        public Task ApplyPhoneConfigurationAsync(
            string phoneName,
            CancellationToken cancellationToken) => Record("phone-configuration-refresh");

        public Task RecordLocalAssignmentAsync(
            ClassroomPhonePlan plan,
            CancellationToken cancellationToken) => Record("local-assignment");

        private Task Record(string operation)
        {
            Calls.Add(operation);
            return operation == failAt
                ? Task.FromException(new InvalidOperationException("Synthetic write failure."))
                : Task.CompletedTask;
        }
    }
}