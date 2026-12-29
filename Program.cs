using Vt.ModuleSdk;
using VSharp.Cucm;
using VSharp.Cucm.Models;
using VSharp.Patterns.Strings;
using System.Reflection;

return await ModuleApplication
    .Create("cucm", "CUCM")
    .OperationEvents()
    .Setting("publisher", "CUCM publisher hostname")
    .Setting("port", "CUCM AXL HTTPS port", defaultValue: "8443")
    .Setting("axl-version", "CUCM AXL schema version", defaultValue: "14.0")
    .Setting(
        "trusted-certificate",
        "Absolute or ~/... path to a PEM certificate trusted for CUCM AXL; omit to use system trust",
        required: false)
    .Setting(
        "room-partitions",
        "JSON object mapping phone locations to CUCM room route partitions",
        required: false,
        defaultValue: "{}")
    .Setting(
        "building-patterns",
        "Legacy JSON fallback for building profiles. Manage building routing, device pools, and phone " +
            "templates with 'vt cucm configure'.",
        required: false,
        defaultValue: "{}")
    .Setting(
        "template-compliance-policies",
        "JSON object mapping phone button template names to { slots: [{ index, kind: \"user\"|" +
            "\"room\" }] }, used to auto-compose each phone's Description as a compliance summary. " +
            "Templates with no entry here are always treated as unevaluable ('?').",
        required: false,
        defaultValue: "{}")
    .Setting(
        "line-templates",
        "JSON object mapping line template names to { kind: \"room\"|\"user\", routePartitionName, " +
            "alertingName, display, label, externalPhoneNumberMask, associateEndUser }, applied to a " +
            "phone's line in one step via 'Set DN options' -> Apply Template (F1). String fields may " +
            "use tokens: {room} {building} {pattern} {phoneName} {lineIndex} {devicePoolName} " +
            "{userDisplayName} {userId}. 'room' kind ignores routePartitionName (derived from the " +
            "phone's button template prefix against 'building-patterns' instead).",
        required: false,
        defaultValue: "{}")
    .Setting(
        "classroom-room-line-template",
        "Deprecated: use 'vt cucm configure defaults' instead, which offers a picker built from " +
            "your actual line templates and takes precedence once saved there. Name of the " +
            "room-kind line template supplying shared external-mask and voicemail defaults; the " +
            "classroom workflow derives room identity from the selected location.",
        required: false)
    .Setting(
        "classroom-user-line-template",
        "Deprecated: use 'vt cucm configure defaults' instead, which offers a picker built from " +
            "your actual line templates and takes precedence once saved there. Name of the " +
            "user-kind line template used by the classroom workflow.",
        required: false)
    .Setting(
        "phone-check-placeholder",
        "Legacy JSON assignment used only by the basic-room checker",
        required: false,
        defaultValue: "{\"userDn\":\"1000\",\"roomNumber\":\"3000\",\"location\":\"default\"}")
    .Setting(
        "user-did-partition",
        "Deprecated: use 'vt cucm configure defaults' instead, which offers a live selector and " +
            "takes precedence once saved there. Route partition used when importing and creating " +
            "user DIDs.",
        required: false)
    .Setting(
        "user-did-css",
        "Deprecated: use 'vt cucm configure defaults' instead, which offers a live selector and " +
            "takes precedence once saved there. Calling search space used when creating user DIDs.",
        required: false)
    .Setting(
        "user-did-voicemail-profile",
        "Deprecated: use 'vt cucm configure defaults' instead, which offers a live selector and " +
            "takes precedence once saved there. Voicemail profile used when creating user DIDs.",
        required: false)
    .Setting(
        "user-did-description-prefix",
        "Deprecated: use 'vt cucm configure defaults' instead, which takes precedence once saved " +
            "there. Description prefix used when creating user DIDs.",
        required: false,
        defaultValue: "User DID")
    .Setting(
        "user-did-scan-partitions",
        "Deprecated: use 'vt cucm configure defaults' instead, which takes precedence once saved " +
            "there. Comma-separated CUCM route partition names (e.g. 'AllPhones') to scan when " +
            "reconciling the tracked local DID inventory against numbers actually configured in " +
            "CUCM. Powers 'dids list' and 'dids available' and guards live assignment so a DID " +
            "already in use or reserved by function is never handed out. The tracked inventory " +
            "always remains authoritative for which numbers are valid DIDs; CUCM is only trusted " +
            "for usage status. Without this setting, DID commands fall back to the local " +
            "inventory's recorded assignments only.",
        required: false)
    .Setting(
        "user-did-forward-css",
        "Deprecated: use 'vt cucm configure defaults' instead, which offers a live selector and " +
            "takes precedence once saved there. Calling search space applied to every call-forward " +
            "variant (All, Busy, No Answer, No Coverage, On Failure, Not Registered - internal and " +
            "external) on a classroom user's DN. Forward-to-voicemail is always left off in favor " +
            "of this CSS. Omit to leave a classroom user line's forward settings unmanaged.",
        required: false)
    .Setting(
        "user-did-css-activation-policy",
        "Deprecated: use 'vt cucm configure defaults' instead, which takes precedence once saved " +
            "there. Calling search space activation policy applied to a classroom user's DN. Must " +
            "match the literal text of an option in CUCM's 'Calling Search Space Activation " +
            "Policy' dropdown on this system (Call Routing -> Directory Number) - not " +
            "verified/enumerable via AXL, so copy it exactly from CUCM Administration rather than " +
            "guessing.",
        required: false,
        defaultValue: "Use System Default")
    .Setting(
        "css-activation-policy-choices",
        "Comma-separated list of valid values for CUCM's 'Calling Search Space Activation Policy' " +
            "dropdown on this system, copied verbatim from Call Routing -> Directory Number in CUCM " +
            "Administration (there is no AXL operation to enumerate this - it's a fixed schema enum, " +
            "not a queryable live object like route partitions or calling search spaces). When set, " +
            "'vt cucm configure defaults' offers a picker built from this list instead of free " +
            "text; leave unset to type the value directly.",
        required: false)
    .Setting(
        "user-did-no-answer-ring-duration",
        "Deprecated: use 'vt cucm configure defaults' instead, which takes precedence once saved " +
            "there. Ring duration, in seconds, applied to the 'No Answer' and 'No Answer Internal' " +
            "call forward settings on a classroom user's DN. Omit to leave the ring duration " +
            "unmanaged.",
        required: false)
    .Secret("AXL_USERNAME", "CUCM AXL username")
    .Secret("AXL_PASSWORD", "CUCM AXL password")
    .Default(
        RootAsync,
        "Show the CUCM home menu: users, phones, directory numbers, the local DID inventory, " +
            "phone provisioning, and data export.",
        ModuleResponseKind.Table)
    .Command(
        "users",
        "Browse CUCM users and their phones through AXL.",
        ModuleCommandState.Implemented,
        UsersAsync,
        ModuleResponseKind.Table)
    .Command(
        "phones",
        "Browse CUCM phones and update line appearance labels through AXL.",
        ModuleCommandState.Implemented,
        PhonesAsync,
        ModuleResponseKind.Table)
    .Command(
        "dn",
        "List, inspect, and create CUCM directory numbers through AXL.",
        ModuleCommandState.Implemented,
        DirectoryNumbersAsync,
        ModuleResponseKind.Table)
    .Command(
        "dids",
        "Manage the local approved inventory of user DNs.",
        ModuleCommandState.Implemented,
        UserDidsAsync,
        ModuleResponseKind.Table)
    .Command(
        "number",
        "Alias for the CUCM directory-number command.",
        ModuleCommandState.Implemented,
        DirectoryNumbersAsync,
        ModuleResponseKind.Table)
    .Command(
        "provision",
        "Provision a CUCM phone from scratch for a user (create/claim, assign DN, review, save).",
        ModuleCommandState.Implemented,
        ProvisionAsync,
        ModuleResponseKind.Table)
    .Command(
        "get",
        "Query and export CUCM data (e.g. phones by device pool) to the console or a file.",
        ModuleCommandState.Implemented,
        GetAsync,
        ModuleResponseKind.Table)
    .Command(
        "configure",
        "Manage local CUCM module profiles with live AXL resource selectors.",
        ModuleCommandState.Implemented,
        ConfigureAsync,
        ModuleResponseKind.Table)
    .Command(
        "templates",
        "Create, review, and delete local line templates used by 'Apply template' and the classroom flow.",
        ModuleCommandState.Implemented,
        TemplatesAsync,
        ModuleResponseKind.Table)
    .RunAsync(args);

static ValueTask<ModuleCommandOutcome> RootAsync(ModuleContext context)
{
    var publisher = context.Configuration.GetValueOrDefault("publisher");
    return ValueTask.FromResult<ModuleCommandOutcome>(
        ModuleCommandResult.Render(new ModuleTableResponse(
            string.IsNullOrWhiteSpace(publisher) ? "CUCM" : $"CUCM — {publisher}",
            ["AREA", "DESCRIPTION"],
            [
                new ModuleTableRow(
                    "provision",
                    ["Provision a phone", "Create or claim a phone, assign a user and DN, from scratch"],
                    ["provision"]),
                new ModuleTableRow(
                    "phones",
                    ["Phones", "Browse CUCM phones, lines/DNs, room DNs, checks, and edits"],
                    ["phones", "list"]),
                new ModuleTableRow(
                    "users",
                    ["Users", "Browse CUCM users and assign phones and DNs"],
                    ["users", "list"]),
                new ModuleTableRow(
                    "dn",
                    ["Directory numbers", "List, inspect, and create CUCM directory numbers"],
                    ["dn", "list"]),
                new ModuleTableRow(
                    "dids",
                    ["User DID inventory", "Manage the local approved inventory of user DNs"],
                    ["dids"]),
                new ModuleTableRow(
                    "get",
                    ["Export CUCM data", "Query phones by device pool and export to console or a file"],
                    ["get"]),
                new ModuleTableRow(
                    "configure",
                    ["Configure", "Manage building profiles using live CUCM resources"],
                    ["configure"]),
                new ModuleTableRow(
                    "templates",
                    ["Line templates", "Create and delete local line templates"],
                    ["templates"]),
            ])));
}

static async ValueTask<ModuleCommandOutcome> ConfigureAsync(ModuleContext context)
{
    try
    {
        using var cucm = await CreateCucmAsync(context);
        if (context.Arguments.Count > 0 && context.Arguments[0] == "defaults")
        {
            return await ModuleDefaultsConfigurationCommand.ExecuteAsync(
                context with { Arguments = context.Arguments.Skip(1).ToArray() },
                cucm);
        }
        return await BuildingConfigurationCommand.ExecuteAsync(context, cucm);
    }
    catch (Exception exception) when (IsExpected(exception))
    {
        return ModuleCommandResult.Fail(exception.Message);
    }
}

// Composite wizard that chains the existing phone (add/edit) and user (assign) primitives into
// a single guided flow: pick "new" or "existing" phone, select a user with an available local
// DID, review, then create/claim the phone + assign the DID/line to that user in one submit.
static async ValueTask<ModuleCommandOutcome> ProvisionAsync(ModuleContext context)
{
    try
    {
        using var cucm = await CreateCucmAsync(context);
        if (context.Arguments.Count == 0)
        {
            return ModuleCommandResult.Render(new ModuleTableResponse(
                "Provision a phone",
                ["OPTION", "DETAIL"],
                [
                    new ModuleTableRow(
                        "new",
                        ["New phone", "Create a new CUCM phone from scratch"],
                        ["provision", "new"]),
                    new ModuleTableRow(
                        "existing",
                        ["Existing phone", "Claim an unowned CUCM phone"],
                        ["provision", "existing"]),
                ]));
        }
        if (context.Arguments is ["new"])
        {
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                "Provision a new phone",
                "Phone name",
                ["provision", "new-description"]));
        }
        if (context.Arguments is ["new-description", var newName] &&
            !string.IsNullOrWhiteSpace(newName))
        {
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Provision {newName}",
                "Description",
                ["provision", "new-product", newName],
                AllowEmpty: true));
        }
        if (context.Arguments is ["new-product", var productName, var productDescription])
        {
            // No AXL 'list' operation enumerates phone models/products (only reachable via
            // undocumented internal SQL tables, which Cisco's own AXL docs advise against relying
            // on since they can change without notice) - stays free text.
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Provision {productName}",
                "Product (e.g. \"Cisco 8841\")",
                ["provision", "new-device-pool", productName, productDescription]));
        }
        if (context.Arguments is
            ["new-device-pool", var dpName, var dpDescription, var dpProduct] &&
            !string.IsNullOrWhiteSpace(dpProduct))
        {
            return ModuleCommandResult.Render(await CreateProvisionNamedSelectorResponseAsync(
                context,
                cucm,
                "Select device pool",
                "new-template",
                new ProvisionWizardState(true, dpName, Normalize(dpDescription), dpProduct),
                "device-pool",
                allowNone: false));
        }
        if (TryParseProvisionWizardState(context.Arguments, "new-template", out var templateState))
        {
            return ModuleCommandResult.Render(await CreateProvisionNamedSelectorResponseAsync(
                context,
                cucm,
                "Select phone button template",
                "new-security-profile",
                templateState,
                "phone-template",
                allowNone: true));
        }
        if (TryParseProvisionWizardState(context.Arguments, "new-security-profile", out var securityState))
        {
            return ModuleCommandResult.Render(await CreateProvisionNamedSelectorResponseAsync(
                context,
                cucm,
                "Select security profile",
                "new-user",
                securityState,
                "security-profile",
                allowNone: true));
        }
        if (TryParseProvisionWizardState(context.Arguments, "new-user", out var userSelectionState))
        {
            return ModuleCommandResult.Render(
                await CreateProvisionUserSelectorResponseAsync(context, cucm, userSelectionState));
        }
        if (context.Arguments is ["existing"])
        {
            var rows = new List<ModuleTableRow>();
            await foreach (var phone in cucm.ListPhonesAsync(cancellationToken: context.CancellationToken))
            {
                if (string.IsNullOrWhiteSpace(phone.Name))
                {
                    continue;
                }
                rows.Add(new ModuleTableRow(
                    phone.Name,
                    [
                        Clean(phone.Name), Clean(phone.Description), Clean(phone.Model ?? phone.Product),
                        Clean(phone.DevicePoolName), Clean(phone.OwnerUserName),
                    ],
                    ["provision", "existing-selected", phone.Name]));
            }
            return ModuleCommandResult.Render(new ModuleTableResponse(
                "CUCM phones",
                ["NAME", "DESCRIPTION", "MODEL", "DEVICE POOL", "OWNER"],
                rows));
        }
        if (context.Arguments is ["existing-selected", var existingPhoneName])
        {
            var phone = await RequirePhoneAsync(cucm, existingPhoneName, context.CancellationToken);
            var existingState = new ProvisionWizardState(
                false,
                phone.Name ?? existingPhoneName,
                PhoneConfigurationChecks.ExtractRawDescription(phone.Description),
                phone.Product,
                phone.DevicePoolName,
                phone.PhoneTemplateName,
                phone.SecurityProfileName,
                PreviousOwnerUserName: Normalize(phone.OwnerUserName));
            return ModuleCommandResult.Render(
                await CreateProvisionUserSelectorResponseAsync(context, cucm, existingState));
        }
        if (TryParseProvisionWizardState(context.Arguments, "review", out var reviewState) &&
            !string.IsNullOrWhiteSpace(reviewState.UserId))
        {
            var reviewUser = await RequireUserAsync(cucm, reviewState.UserId, context.CancellationToken);
            var reviewDid = await RequireAvailableUserDidForUserAsync(context, reviewUser);
            return ModuleCommandResult.Render(new ModuleTableResponse(
                PhoneOwnershipPolicy.ReviewTitle(
                    "Review phone provisioning",
                    reviewState.PreviousOwnerUserName,
                    reviewState.UserId),
                ["PHONE", "MODE", "PRODUCT", "DEVICE POOL", "USER", "USER DN", "OWNER ACTION"],
                [
                    new ModuleTableRow(
                        "submit",
                        [
                            reviewState.PhoneName,
                            reviewState.IsNewPhone ? "Create new" : "Use existing",
                            Clean(reviewState.Product),
                            Clean(reviewState.DevicePoolName),
                            reviewUser.DisplayName ?? reviewState.UserId,
                            reviewDid.Pattern,
                            OwnerActionLabel(reviewState.PreviousOwnerUserName, reviewState.UserId),
                        ],
                        [
                            "provision", "create", reviewState.IsNewPhone.ToString(), reviewState.PhoneName,
                            reviewState.Description ?? string.Empty, reviewState.Product ?? string.Empty,
                            reviewState.DevicePoolName ?? string.Empty, reviewState.PhoneTemplateName ?? string.Empty,
                            reviewState.SecurityProfileName ?? string.Empty, reviewState.UserId,
                            reviewState.PreviousOwnerUserName ?? string.Empty,
                            reviewDid.Pattern, reviewDid.RoutePartitionName ?? string.Empty,
                        ]),
                ],
                SubmitMode: ModuleTableSubmitMode.Save));
        }
        if (context.Arguments.Count == 12 && context.Arguments[0] == "create" &&
            bool.TryParse(context.Arguments[1], out var createIsNew))
        {
            var createState = new ProvisionWizardState(
                createIsNew,
                context.Arguments[2],
                Normalize(context.Arguments[3]),
                Normalize(context.Arguments[4]),
                Normalize(context.Arguments[5]),
                Normalize(context.Arguments[6]),
                Normalize(context.Arguments[7]),
                Normalize(context.Arguments[8]),
                Normalize(context.Arguments[9]));
            var createPattern = context.Arguments[10];
            var createPartition = context.Arguments[11];
            var createUserId = createState.UserId ??
                throw new InvalidOperationException("Provisioning state is missing a user ID.");

            var user = await RequireUserAsync(cucm, createUserId, context.CancellationToken);
            var did = await RequireAvailableUserDidAsync(context, cucm, createPattern, createPartition);
            var previousOwnerUserId = createState.PreviousOwnerUserName;
            var replacingOwner = previousOwnerUserId is not null &&
                !previousOwnerUserId.Equals(createUserId, StringComparison.OrdinalIgnoreCase);

            string? phoneUuid = null;
            var provisionDeviceCssNote = string.Empty;
            if (createState.IsNewPhone)
            {
                phoneUuid = await cucm.AddPhoneAsync(
                    new CucmPhoneCreateRequest(
                        createState.PhoneName,
                        createState.Product ?? string.Empty,
                        createState.DevicePoolName ?? string.Empty,
                        createState.Description,
                        PhoneTemplateName: createState.PhoneTemplateName,
                        SecurityProfileName: createState.SecurityProfileName,
                        OwnerUserName: createUserId),
                    context.CancellationToken);
            }
            else
            {
                await cucm.UpdatePhoneAsync(
                    createState.PhoneName,
                    null,
                    null,
                    createUserId,
                    context.CancellationToken);
            }

            var previousDevices = user.AssociatedDevices.ToArray();
            var addAssociation = !previousDevices.Contains(
                createState.PhoneName,
                StringComparer.OrdinalIgnoreCase);
            if (addAssociation)
            {
                await cucm.UpdateUserAssociatedDevicesAsync(
                    createUserId,
                    previousDevices.Append(createState.PhoneName),
                    context.CancellationToken);
            }

            var effectivePartition = Normalize(createPartition);
            var existingDn = await cucm.GetDirectoryNumberAsync(
                did.Pattern,
                effectivePartition,
                context.CancellationToken);
            EnsureUserDidCanBeAssigned(did, existingDn);
            if (existingDn is null)
            {
                await cucm.AddDirectoryNumberAsync(
                    new CucmDirectoryNumberCreateRequest(
                        did.Pattern,
                        effectivePartition,
                        did.Description,
                        did.CallingSearchSpaceName,
                        did.VoiceMailProfileName),
                    context.CancellationToken);
            }
            try
            {
                await cucm.AssignPhoneLineDirectoryNumberToUserAsync(
                    createState.PhoneName,
                    1,
                    did.Pattern,
                    effectivePartition,
                    createUserId,
                    context.CancellationToken);
            }
            catch (Exception assignmentException)
            {
                if (addAssociation)
                {
                    try
                    {
                        await cucm.UpdateUserAssociatedDevicesAsync(
                            createUserId,
                            previousDevices,
                            context.CancellationToken);
                    }
                    catch (Exception rollbackException)
                    {
                        throw new InvalidOperationException(
                            $"Phone '{createState.PhoneName}' was {(createState.IsNewPhone ? "created" : "updated")} " +
                            $"and owned by '{createUserId}', but line 1 could not be assigned, and the " +
                            "user-device association could not be rolled back.",
                            new AggregateException(assignmentException, rollbackException));
                    }
                }
                throw new InvalidOperationException(
                    $"Phone '{createState.PhoneName}' was {(createState.IsNewPhone ? "created" : "updated")} and " +
                    $"owned by '{createUserId}', but line 1 could not be assigned: {assignmentException.Message} " +
                    $"Use 'phones select {createState.PhoneName}' to finish the line assignment.",
                    assignmentException);
            }
            await new UserDidStore(context.DataDirectory).MarkAssignedAsync(
                did.Pattern,
                did.RoutePartitionName,
                createState.PhoneName,
                1,
                createUserId,
                effectivePartition,
                context.CancellationToken);
            var createWarnings = new List<string>();
            if (replacingOwner)
            {
                try
                {
                    await RemovePhoneFromPreviousOwnerAsync(
                        cucm,
                        previousOwnerUserId!,
                        createState.PhoneName,
                        context.CancellationToken);
                }
                catch (Exception cleanupException)
                {
                    createWarnings.Add(
                        $"could not remove '{createState.PhoneName}' from previous owner " +
                        $"'{previousOwnerUserId}' associated devices: {cleanupException.Message}");
                }
            }
            try
            {
                await EnsureRoomLineAsync(cucm, createState.PhoneName, context.CancellationToken);
            }
            catch (Exception roomException)
            {
                createWarnings.Add($"could not ensure a room DN on line 3: {roomException.Message}");
            }
            if (createState.IsNewPhone)
            {
                try
                {
                    provisionDeviceCssNote = await ApplyDeviceCallingSearchSpaceForDevicePoolAsync(
                        context, cucm, createState.PhoneName, createState.DevicePoolName);
                }
                catch (Exception cssException) when (cssException is not OperationCanceledException)
                {
                    createWarnings.Add($"could not set the device calling search space: {cssException.Message}");
                }
            }
            var composedDescription = await ComposeAndApplyPhoneDescriptionAsync(
                context, cucm, createState.PhoneName, createState.Description, context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Provisioned phone '{createState.PhoneName}' for user '{createUserId}' with DN " +
                $"'{did.Pattern}'" + (string.IsNullOrWhiteSpace(phoneUuid) ? "." : $" ({phoneUuid}).") +
                (replacingOwner ? $" Replaced previous owner '{previousOwnerUserId}'." : string.Empty) +
                $" Description: '{composedDescription}'." +
                provisionDeviceCssNote +
                (createWarnings.Count == 0
                    ? string.Empty
                    : " WARNING: " + string.Join(" ", createWarnings)));
        }

        return ModuleCommandResult.Fail(
            "Usage: vt cucm provision\n" +
            "       vt cucm provision new\n" +
            "       vt cucm provision existing",
            exitCode: 2);
    }
    catch (Exception exception) when (IsExpected(exception))
    {
        return ModuleCommandResult.Fail(exception.Message);
    }
}

static async Task<ModuleResponse> CreateProvisionNamedSelectorResponseAsync(
    ModuleContext context,
    CucmService cucm,
    string title,
    string nextRoute,
    ProvisionWizardState state,
    string resourceType,
    bool allowNone)
{
    var rows = new List<ModuleTableRow>();
    if (allowNone)
    {
        rows.Add(new ModuleTableRow(
            $"none:{resourceType}",
            ["<None>", string.Empty],
            ProvisionWizardArguments(nextRoute, state)));
    }
    var resources = resourceType switch
    {
        "device-pool" => cucm.ListDevicePoolsAsync(cancellationToken: context.CancellationToken),
        "phone-template" => cucm.ListPhoneButtonTemplatesAsync(
            cancellationToken: context.CancellationToken),
        "security-profile" => cucm.ListPhoneSecurityProfilesAsync(
            cancellationToken: context.CancellationToken),
        _ => throw new InvalidOperationException(
            $"Unknown CUCM phone resource type '{resourceType}'."),
    };
    await foreach (var resource in resources)
    {
        if (string.IsNullOrWhiteSpace(resource.Name))
        {
            continue;
        }
        rows.Add(new ModuleTableRow(
            resource.Uuid ?? $"{resourceType}:{resource.Name}",
            [Clean(resource.Name), Clean(resource.Description)],
            ProvisionWizardArguments(nextRoute, SetProvisionWizardResource(state, resourceType, resource.Name))));
    }
    return new ModuleTableResponse(
        title,
        ["NAME", "DESCRIPTION"],
        rows,
        SubmitMode: ModuleTableSubmitMode.Save);
}

static async Task<ModuleResponse> CreateProvisionUserSelectorResponseAsync(
    ModuleContext context,
    CucmService cucm,
    ProvisionWizardState state)
{
    var dids = await new UserDidStore(context.DataDirectory).LoadAsync(context.CancellationToken);
    var rows = new List<ModuleTableRow>();
    await foreach (var user in cucm.ListUsersAsync(cancellationToken: context.CancellationToken))
    {
        if (string.IsNullOrWhiteSpace(user.UserId))
        {
            continue;
        }
        var extension = UserDidStore.NormalizeUserExtension(user.TelephoneNumber);
        var status = UserDnStatus(user.UserId, extension, dids);
        rows.Add(new ModuleTableRow(
            user.UserId,
            [Clean(user.UserId), Clean(user.DisplayName), Clean(extension), status],
            status == "Available"
                ? ProvisionWizardArguments("review", state with { UserId = user.UserId })
                : null));
    }
    return new ModuleTableResponse(
        $"Select a user for {state.PhoneName}",
        ["USER ID", "DISPLAY NAME", "USER DN", "STATUS"],
        rows);
}

static ProvisionWizardState SetProvisionWizardResource(
    ProvisionWizardState state,
    string resourceType,
    string value) => resourceType switch
{
    "device-pool" => state with { DevicePoolName = value },
    "phone-template" => state with { PhoneTemplateName = value },
    "security-profile" => state with { SecurityProfileName = value },
    _ => throw new InvalidOperationException($"Unknown CUCM phone resource type '{resourceType}'."),
};

static IReadOnlyList<string> ProvisionWizardArguments(string route, ProvisionWizardState state) =>
    [
        "provision",
        route,
        state.IsNewPhone.ToString(),
        state.PhoneName,
        state.Description ?? string.Empty,
        state.Product ?? string.Empty,
        state.DevicePoolName ?? string.Empty,
        state.PhoneTemplateName ?? string.Empty,
        state.SecurityProfileName ?? string.Empty,
        state.UserId ?? string.Empty,
        state.PreviousOwnerUserName ?? string.Empty,
    ];

static bool TryParseProvisionWizardState(
    IReadOnlyList<string> arguments,
    string route,
    out ProvisionWizardState state)
{
    state = new ProvisionWizardState(false, string.Empty);
    if (arguments.Count != 10 || arguments[0] != route)
    {
        return false;
    }
    state = new ProvisionWizardState(
        bool.TryParse(arguments[1], out var isNew) && isNew,
        arguments[2],
        Normalize(arguments[3]),
        Normalize(arguments[4]),
        Normalize(arguments[5]),
        Normalize(arguments[6]),
        Normalize(arguments[7]),
        Normalize(arguments[8]),
        Normalize(arguments[9]));
    return true;
}

// Sentinel used in place of a device pool name to mean "no filter, pull every phone."
static string AllDevicePoolsToken() => "*";

static bool IsAllDevicePools(string pool) => pool == AllDevicePoolsToken();

static string DevicePoolLabel(string pool) =>
    IsAllDevicePools(pool) ? "all device pools" : $"device pool '{pool}'";

// Query/export command: `vt cucm get phones` pulls CUCM phones (optionally filtered by
// device pool via the CucmService.CountPhonesByDevicePoolAsync/ListPhonesAsync(devicePoolName:)
// surface) and either displays them or writes a CSV for downstream routing-pattern analysis.
static async ValueTask<ModuleCommandOutcome> GetAsync(ModuleContext context)
{
    try
    {
        using var cucm = await CreateCucmAsync(context);
        if (context.Arguments.Count == 0)
        {
            return ModuleCommandResult.Render(new ModuleTableResponse(
                "Query CUCM data",
                ["RESOURCE", "DESCRIPTION"],
                [
                    new ModuleTableRow(
                        "phones",
                        ["Phones", "Pull phones, optionally filtered by device pool"],
                        ["get", "phones"]),
                ]));
        }
        if (context.Arguments is ["phones"])
        {
            var rows = new List<ModuleTableRow>
            {
                new(
                    "all",
                    ["<All device pools>", string.Empty],
                    ["get", "phones-output", AllDevicePoolsToken()]),
            };
            await foreach (var pool in cucm.ListDevicePoolsAsync(
                cancellationToken: context.CancellationToken))
            {
                if (string.IsNullOrWhiteSpace(pool.Name))
                {
                    continue;
                }
                rows.Add(new ModuleTableRow(
                    pool.Uuid ?? $"device-pool:{pool.Name}",
                    [Clean(pool.Name), Clean(pool.Description)],
                    ["get", "phones-output", pool.Name]));
            }
            return ModuleCommandResult.Render(new ModuleTableResponse(
                "Select device pool",
                ["NAME", "DESCRIPTION"],
                rows,
                SubmitMode: ModuleTableSubmitMode.Save));
        }
        if (context.Arguments is ["phones-output", var outputPool] &&
            !string.IsNullOrWhiteSpace(outputPool))
        {
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Export target for {DevicePoolLabel(outputPool)}",
                ["OPTION", "DETAIL"],
                [
                    new ModuleTableRow(
                        "console",
                        ["Console", "Display the results in this session"],
                        ["get", "phones-run", outputPool, "console"]),
                    new ModuleTableRow(
                        "file",
                        ["File", "Write a CSV file to a path you choose"],
                        ["get", "phones-file", outputPool]),
                ],
                SubmitMode: ModuleTableSubmitMode.Save));
        }
        if (context.Arguments is ["phones-file", var filePool] &&
            !string.IsNullOrWhiteSpace(filePool))
        {
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Export {DevicePoolLabel(filePool)} phones",
                "Output CSV file path",
                ["get", "phones-run", filePool, "file"]));
        }
        if (context.Arguments is ["phones-run", var runPool, "console"])
        {
            var records = await PullPhoneExportRecordsAsync(context, cucm, runPool);
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"CUCM phones: {DevicePoolLabel(runPool)}",
                PhoneExportColumns(),
                records.Select(ToPhoneExportRow).ToArray()));
        }
        if (context.Arguments is ["phones-run", var fileRunPool, "file", var filePath] &&
            !string.IsNullOrWhiteSpace(filePath))
        {
            var records = await PullPhoneExportRecordsAsync(context, cucm, fileRunPool);
            await WritePhoneExportCsvAsync(filePath, records, context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Wrote {records.Count} CUCM phone(s) for {DevicePoolLabel(fileRunPool)} to " +
                $"'{filePath}'.");
        }

        return ModuleCommandResult.Fail("Usage: vt cucm get phones", exitCode: 2);
    }
    catch (Exception exception) when (IsExpected(exception))
    {
        return ModuleCommandResult.Fail(exception.Message);
    }
}

static string[] PhoneExportColumns() =>
[
    "NAME", "DESCRIPTION", "PRODUCT", "MODEL", "PROTOCOL", "OWNER",
    "DEVICE POOL", "PHONE TEMPLATE", "SECURITY PROFILE", "LINES",
];

static PhoneExportRecord ToPhoneExportRecord(CucmPhone phone) =>
    new(
        phone.Name ?? string.Empty,
        phone.Description,
        phone.Product,
        phone.Model,
        phone.Protocol,
        phone.OwnerUserName,
        phone.DevicePoolName,
        phone.PhoneTemplateName,
        phone.SecurityProfileName,
        string.Join(
            "|",
            phone.Lines
                .OrderBy(line => line.Index)
                .Select(line => $"{line.Index}:{line.Pattern}@{line.RoutePartitionName}")));

static ModuleTableRow ToPhoneExportRow(PhoneExportRecord record) =>
    new(
        string.IsNullOrWhiteSpace(record.Name) ? Guid.NewGuid().ToString() : record.Name,
        [
            record.Name,
            Clean(record.Description),
            Clean(record.Product),
            Clean(record.Model),
            Clean(record.Protocol),
            Clean(record.Owner),
            Clean(record.DevicePool),
            Clean(record.PhoneTemplate),
            Clean(record.SecurityProfile),
            record.Lines,
        ]);

static async Task<List<PhoneExportRecord>> PullPhoneExportRecordsAsync(
    ModuleContext context,
    CucmService cucm,
    string pool)
{
    var poolFilter = IsAllDevicePools(pool) ? null : pool;
    await context.ReportActivityAsync(new("count-phones", "Counting CUCM phones"));
    var availablePhones = poolFilter is null
        ? await cucm.CountPhonesAsync(context.CancellationToken)
        : await cucm.CountPhonesByDevicePoolAsync(poolFilter, context.CancellationToken);
    if (availablePhones == 0)
    {
        await context.ReportActivityAsync(new("count-phones", "No CUCM phones found"));
    }
    else
    {
        await context.ReportActivityAsync(new(
            "load-phones",
            $"Loading 0 of {availablePhones} CUCM phones",
            0,
            availablePhones,
            "phones"));
    }
    var records = new List<PhoneExportRecord>();
    await foreach (var phone in cucm.ListPhonesAsync(
        cancellationToken: context.CancellationToken,
        devicePoolName: poolFilter))
    {
        records.Add(ToPhoneExportRecord(phone));
        if (records.Count <= availablePhones)
        {
            await context.ReportActivityAsync(new(
                "load-phones",
                $"Loading {records.Count} of {availablePhones} CUCM phones",
                records.Count,
                availablePhones,
                "phones"));
        }
    }
    if (records.Count != availablePhones)
    {
        await context.ReportActivityAsync(new("load-phones", $"Loaded {records.Count} CUCM phones"));
    }
    return records;
}

static async Task WritePhoneExportCsvAsync(
    string path,
    IReadOnlyList<PhoneExportRecord> records,
    CancellationToken cancellationToken)
{
    await using var writer = new StreamWriter(path, append: false);
    await writer.WriteLineAsync(string.Join(",", PhoneExportColumns()));
    foreach (var record in records)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await writer.WriteLineAsync(string.Join(
            ",",
            CsvField(record.Name),
            CsvField(record.Description),
            CsvField(record.Product),
            CsvField(record.Model),
            CsvField(record.Protocol),
            CsvField(record.Owner),
            CsvField(record.DevicePool),
            CsvField(record.PhoneTemplate),
            CsvField(record.SecurityProfile),
            CsvField(record.Lines)));
    }
}

static string CsvField(string? value)
{
    var text = value ?? string.Empty;
    return text.Length > 0 && text.IndexOfAny([',', '"', '\n', '\r']) >= 0
        ? $"\"{text.Replace("\"", "\"\"")}\""
        : text;
}

// CRUD menu for line templates stored locally under the module's data directory (see
// LineTemplateStore). Templates defined via the 'line-templates' configuration setting are listed
// for visibility but aren't editable/deletable here, since that setting is operator-controlled
// outside the running module.
static async ValueTask<ModuleCommandOutcome> TemplatesAsync(ModuleContext context)
{
    try
    {
        using var cucm = await CreateCucmAsync(context);
        var resourceQueries = new CucmResourceQueryService(cucm);
        var store = new LineTemplateStore(context.DataDirectory);
        if (context.Arguments.Count == 0)
        {
            var stored = await store.LoadAsync(context.CancellationToken);
            var configTemplates = PhoneConfigurationChecks.ParseLineTemplates(
                context.Configuration.GetValueOrDefault("line-templates") ?? "{}");
            var rows = new List<ModuleTableRow>();
            foreach (var (name, template) in stored.OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase))
            {
                rows.Add(new ModuleTableRow(
                    name,
                    [name, template.Kind == LineTemplateKind.Room ? "Room" : "User", "Local"],
                    ["templates", "select", name]));
            }
            foreach (var name in configTemplates.Keys
                .Where(name => !stored.ContainsKey(name))
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase))
            {
                rows.Add(new ModuleTableRow(
                    $"config:{name}",
                    [
                        name,
                        configTemplates[name].Kind == LineTemplateKind.Room ? "Room" : "User",
                        "Config (read-only here)",
                    ]));
            }
            rows.Add(new ModuleTableRow("add", ["<Add template>", string.Empty, string.Empty], ["templates", "add"]));
            return ModuleCommandResult.Render(new ModuleTableResponse(
                "Line templates",
                ["NAME", "KIND", "SOURCE"],
                rows));
        }
        if (context.Arguments is ["select", var selectName])
        {
            var stored = await store.LoadAsync(context.CancellationToken);
            var template = stored.TryGetValue(selectName, out var found)
                ? found
                : throw new InvalidOperationException($"Local line template '{selectName}' was not found.");
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Line template: {selectName}",
                ["FIELD", "VALUE"],
                [
                    new ModuleTableRow("kind", ["Kind", template.Kind == LineTemplateKind.Room ? "Room" : "User"]),
                    new ModuleTableRow(
                        "partition",
                        ["Route partition", DisplayPartition(template.RoutePartitionName)]),
                    new ModuleTableRow(
                        "dn",
                        ["Preset DN", template.Pattern is null ? "<from apply-time>" : Clean(template.Pattern)]),
                    new ModuleTableRow("alerting-name", ["Alerting name", Clean(template.AlertingName)]),
                    new ModuleTableRow("display", ["Caller ID (display)", Clean(template.Display)]),
                    new ModuleTableRow("label", ["Label", Clean(template.Label)]),
                    new ModuleTableRow(
                        "external-mask",
                        ["External phone number mask", Clean(template.ExternalPhoneNumberMask)]),
                    new ModuleTableRow("voicemail", ["Voicemail profile", Clean(template.VoiceMailProfileName)]),
                    new ModuleTableRow(
                        "associate-owner",
                        ["Associates owner", template.AssociateEndUser ? "Yes" : "No"]),
                    new ModuleTableRow(
                        "delete",
                        ["Delete", "Remove this local template"],
                        ["templates", "delete-review", selectName]),
                ]));
        }
        if (context.Arguments is ["delete-review", var deleteReviewName])
        {
            if (!(await store.LoadAsync(context.CancellationToken)).ContainsKey(deleteReviewName))
            {
                throw new InvalidOperationException($"Local line template '{deleteReviewName}' was not found.");
            }
            return ModuleCommandResult.Render(new ModuleTableResponse(
                "Confirm delete",
                ["TEMPLATE", "ACTION"],
                [
                    new ModuleTableRow(
                        "confirm",
                        [deleteReviewName, "Delete this local template"],
                        ["templates", "delete", deleteReviewName]),
                ],
                SubmitMode: ModuleTableSubmitMode.Save));
        }
        if (context.Arguments is ["delete", var deleteName])
        {
            var deleted = await store.DeleteAsync(deleteName, context.CancellationToken);
            return ModuleCommandResult.Ok(deleted
                ? $"Deleted local line template '{deleteName}'."
                : $"Local line template '{deleteName}' was not found.");
        }
        if (context.Arguments is ["add"])
        {
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                "Add line template",
                "Template name",
                ["templates", "add-kind"]));
        }
        if (context.Arguments is ["add-kind", var addName] && !string.IsNullOrWhiteSpace(addName))
        {
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Kind for template '{addName}'",
                ["KIND", "DETAIL"],
                [
                    new ModuleTableRow(
                        "room",
                        ["Room", "Shared room line (no owner); no DN partition (derived from building)"],
                        ["templates", "add-dn", addName, "room", string.Empty]),
                    new ModuleTableRow(
                        "user",
                        ["User", "Owner-associated line"],
                        ["templates", "add-partition", addName, "user"]),
                ]));
        }
        if (context.Arguments is ["add-partition", var partitionTemplateName, var partitionKind])
        {
            var rows = new List<ModuleTableRow>
            {
                new(
                    "none",
                    ["<None>", string.Empty],
                    ["templates", "add-dn", partitionTemplateName, partitionKind, string.Empty]),
            };
            foreach (var partition in await resourceQueries.ListRoutePartitionsAsync(context.CancellationToken))
            {
                rows.Add(new ModuleTableRow(
                    partition.Uuid ?? $"partition:{partition.Name}",
                    [Clean(partition.Name), Clean(partition.Description)],
                    ["templates", "add-dn", partitionTemplateName, partitionKind, partition.Name]));
            }
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Route partition for '{partitionTemplateName}'",
                ["NAME", "DESCRIPTION"],
                rows,
                SubmitMode: ModuleTableSubmitMode.Save));
        }
        if (context.Arguments is ["add-dn", var dnTemplateName, var dnKind, var dnPartitionRaw])
        {
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Directory number for '{dnTemplateName}'",
                "Preset 4-digit DN (leave blank to use whatever DN is assigned/created at apply time)",
                ["templates", "add-alerting-name", dnTemplateName, dnKind, dnPartitionRaw],
                AllowEmpty: true));
        }
        if (context.Arguments is
            [
                "add-alerting-name", var alertingNameTemplateName, var alertingNameKind,
                var alertingNamePartitionRaw, var alertingNameDnRaw,
            ])
        {
            if (!string.IsNullOrWhiteSpace(alertingNameDnRaw) &&
                !(alertingNameDnRaw.Length == 4 && alertingNameDnRaw.All(char.IsAsciiDigit)))
            {
                throw new InvalidOperationException($"'{alertingNameDnRaw}' is not a valid 4-digit DN.");
            }
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Alerting name for '{alertingNameTemplateName}'",
                "Alerting name (tokens: {room} {building} {pattern} {phoneName} {lineIndex} " +
                    "{devicePoolName} {userDisplayName} {userId})",
                [
                    "templates", "add-display", alertingNameTemplateName, alertingNameKind,
                    alertingNamePartitionRaw, alertingNameDnRaw,
                ],
                AllowEmpty: true));
        }
        if (context.Arguments is
            [
                "add-display", var displayTemplateName, var displayKind, var displayPartitionRaw,
                var displayDnRaw, var displayAlertingNameRaw,
            ])
        {
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Caller ID (display) for '{displayTemplateName}'",
                "Caller ID display",
                [
                    "templates", "add-label", displayTemplateName, displayKind, displayPartitionRaw, displayDnRaw,
                    displayAlertingNameRaw,
                ],
                AllowEmpty: true));
        }
        if (context.Arguments is
            [
                "add-label", var labelTemplateName, var labelKind, var labelPartitionRaw, var labelDnRaw,
                var labelAlertingNameRaw, var labelDisplayRaw,
            ])
        {
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Label for '{labelTemplateName}'",
                "Line text label",
                [
                    "templates", "add-external-mask", labelTemplateName, labelKind, labelPartitionRaw, labelDnRaw,
                    labelAlertingNameRaw, labelDisplayRaw,
                ],
                AllowEmpty: true));
        }
        if (context.Arguments is
            [
                "add-external-mask", var maskTemplateName, var maskKind, var maskPartitionRaw, var maskDnRaw,
                var maskAlertingNameRaw, var maskDisplayRaw, var maskLabelRaw,
            ])
        {
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"External phone number mask for '{maskTemplateName}'",
                "External phone number mask (e.g. 555XXXX)",
                [
                    "templates", "add-voicemail", maskTemplateName, maskKind, maskPartitionRaw, maskDnRaw,
                    maskAlertingNameRaw, maskDisplayRaw, maskLabelRaw,
                ],
                AllowEmpty: true));
        }
        if (context.Arguments is
            [
                "add-voicemail", var voicemailTemplateName, var voicemailKind, var voicemailPartitionRaw,
                var voicemailDnRaw, var voicemailAlertingNameRaw, var voicemailDisplayRaw,
                var voicemailLabelRaw, var voicemailMaskRaw,
            ])
        {
            var voicemailRows = new List<ModuleTableRow>
            {
                new(
                    "none",
                    ["<None>", string.Empty],
                    [
                        "templates", "add-associate", voicemailTemplateName, voicemailKind, voicemailPartitionRaw,
                        voicemailDnRaw, voicemailAlertingNameRaw, voicemailDisplayRaw, voicemailLabelRaw,
                        voicemailMaskRaw, string.Empty,
                    ]),
            };
            foreach (var profile in await resourceQueries.ListVoiceMailProfilesAsync(context.CancellationToken))
            {
                voicemailRows.Add(new ModuleTableRow(
                    profile.Uuid ?? $"voicemail-profile:{profile.Name}",
                    [Clean(profile.Name), Clean(profile.Description)],
                    [
                        "templates", "add-associate", voicemailTemplateName, voicemailKind, voicemailPartitionRaw,
                        voicemailDnRaw, voicemailAlertingNameRaw, voicemailDisplayRaw, voicemailLabelRaw,
                        voicemailMaskRaw, profile.Name,
                    ]));
            }
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Voicemail profile for '{voicemailTemplateName}'",
                ["NAME", "DESCRIPTION"],
                voicemailRows,
                SubmitMode: ModuleTableSubmitMode.Save));
        }
        if (context.Arguments is
            [
                "add-associate", var associateTemplateName, var associateKind, var associatePartitionRaw,
                var associateDnRaw, var associateAlertingNameRaw, var associateDisplayRaw, var associateLabelRaw,
                var associateMaskRaw, var associateVoicemailRaw,
            ])
        {
            if (associateKind != "user")
            {
                return ModuleCommandResult.Render(CreateTemplateReviewResponse(
                    associateTemplateName, associateKind, associatePartitionRaw, associateDnRaw,
                    associateAlertingNameRaw, associateDisplayRaw, associateLabelRaw,
                    associateMaskRaw, associateVoicemailRaw, associateEndUserRaw: "false"));
            }
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Associate owner for '{associateTemplateName}'",
                ["OPTION", "DETAIL"],
                [
                    new ModuleTableRow(
                        "yes",
                        ["Yes", "Prompt for and set an owner when this template is applied"],
                        [
                            "templates", "add-review", associateTemplateName, associateKind, associatePartitionRaw,
                            associateDnRaw, associateAlertingNameRaw, associateDisplayRaw, associateLabelRaw,
                            associateMaskRaw, associateVoicemailRaw, "true",
                        ]),
                    new ModuleTableRow(
                        "no",
                        ["No", "Do not change the owner"],
                        [
                            "templates", "add-review", associateTemplateName, associateKind, associatePartitionRaw,
                            associateDnRaw, associateAlertingNameRaw, associateDisplayRaw, associateLabelRaw,
                            associateMaskRaw, associateVoicemailRaw, "false",
                        ]),
                ]));
        }
        if (context.Arguments is
            [
                "add-review", var reviewTemplateName, var reviewKind, var reviewPartitionRaw, var reviewDnRaw,
                var reviewAlertingNameRaw, var reviewDisplayRaw, var reviewLabelRaw, var reviewMaskRaw,
                var reviewVoicemailRaw, var reviewAssociateRaw,
            ])
        {
            return ModuleCommandResult.Render(CreateTemplateReviewResponse(
                reviewTemplateName, reviewKind, reviewPartitionRaw, reviewDnRaw, reviewAlertingNameRaw,
                reviewDisplayRaw, reviewLabelRaw, reviewMaskRaw, reviewVoicemailRaw, reviewAssociateRaw));
        }
        if (context.Arguments is
            [
                "add-save", var saveTemplateName, var saveKind, var savePartitionRaw, var saveDnRaw,
                var saveAlertingNameRaw, var saveDisplayRaw, var saveLabelRaw, var saveMaskRaw,
                var saveVoicemailRaw, var saveAssociateRaw,
            ])
        {
            var template = new LineTemplate(
                saveKind == "room" ? LineTemplateKind.Room : LineTemplateKind.User,
                Normalize(savePartitionRaw),
                Normalize(saveAlertingNameRaw),
                Normalize(saveDisplayRaw),
                Normalize(saveLabelRaw),
                Normalize(saveMaskRaw),
                bool.TryParse(saveAssociateRaw, out var associate) && associate,
                Normalize(saveVoicemailRaw),
                Normalize(saveDnRaw));
            await store.SaveAsync(saveTemplateName, template, context.CancellationToken);
            return ModuleCommandResult.Ok($"Saved local line template '{saveTemplateName}'.");
        }

        return ModuleCommandResult.Fail(
            "Usage: vt cucm templates [add|select <name>|delete <name>]",
            exitCode: 2);
    }
    catch (Exception exception) when (IsExpected(exception))
    {
        return ModuleCommandResult.Fail(exception.Message);
    }
}

static ModuleResponse CreateTemplateReviewResponse(
    string templateName,
    string kind,
    string partitionRaw,
    string dnRaw,
    string alertingNameRaw,
    string displayRaw,
    string labelRaw,
    string maskRaw,
    string voicemailRaw,
    string associateEndUserRaw) =>
    new ModuleTableResponse(
        $"Review template '{templateName}'",
        [
            "NAME", "KIND", "PARTITION", "DN", "ALERTING NAME", "CALLER ID", "LABEL", "EXTERNAL MASK",
            "VOICEMAIL", "ASSOCIATES OWNER",
        ],
        [
            new ModuleTableRow(
                "submit",
                [
                    templateName,
                    kind == "room" ? "Room" : "User",
                    DisplayPartition(Normalize(partitionRaw)),
                    string.IsNullOrWhiteSpace(dnRaw) ? "<from apply-time>" : dnRaw,
                    string.IsNullOrWhiteSpace(alertingNameRaw) ? "<none>" : alertingNameRaw,
                    string.IsNullOrWhiteSpace(displayRaw) ? "<none>" : displayRaw,
                    string.IsNullOrWhiteSpace(labelRaw) ? "<none>" : labelRaw,
                    string.IsNullOrWhiteSpace(maskRaw) ? "<none>" : maskRaw,
                    string.IsNullOrWhiteSpace(voicemailRaw) ? "<none>" : voicemailRaw,
                    kind == "user" && associateEndUserRaw == "true" ? "Yes" : "No",
                ],
                [
                    "templates", "add-save", templateName, kind, partitionRaw, dnRaw, alertingNameRaw, displayRaw,
                    labelRaw, maskRaw, voicemailRaw, associateEndUserRaw,
                ]),
        ],
            SubmitMode: ModuleTableSubmitMode.Save);

static async ValueTask<ModuleCommandOutcome> UsersAsync(ModuleContext context)
{
    try
    {
        using var cucm = await CreateCucmAsync(context);
        if (TryParseListArguments(context.Arguments, out var maxRecords, out var pageSize))
        {
            var dids = await new UserDidStore(context.DataDirectory)
                .LoadAsync(context.CancellationToken);
            var rows = new List<ModuleTableRow>();
            await foreach (var user in cucm.ListUsersAsync(
                maxRecords,
                pageSize,
                context.CancellationToken))
            {
                var id = user.UserId ?? user.Uuid ?? $"user-{rows.Count + 1}";
                var userExtension = UserDidStore.NormalizeUserExtension(user.TelephoneNumber);
                rows.Add(new ModuleTableRow(
                    id,
                    [
                        Clean(user.UserId),
                        Clean(user.DisplayName),
                        Clean(user.Email),
                        Clean(user.TelephoneNumber),
                        Clean(userExtension),
                        UserDnStatus(user.UserId, userExtension, dids),
                        Clean(string.Join(",", user.AssociatedDevices)),
                    ],
                    string.IsNullOrWhiteSpace(user.UserId)
                        ? null
                        : ["users", "select", user.UserId]));
            }
            return ModuleCommandResult.Render(new ModuleTableResponse(
                "CUCM users",
                ["USER ID", "DISPLAY NAME", "EMAIL", "LDAP PHONE", "USER DN", "DN STATUS", "DEVICES"],
                rows));
        }
        if (context.Arguments is ["select", var userId])
        {
            var user = await cucm.GetUserAsync(userId, context.CancellationToken) ??
                throw new InvalidOperationException($"CUCM user '{userId}' was not found.");
            var userExtension = UserDidStore.NormalizeUserExtension(user.TelephoneNumber);
            var did = await FindUserDidAsync(context, userExtension);
            var rows = user.AssociatedDevices
                .Select(device => new ModuleTableRow(
                    device,
                    ["Phone", device],
                    ["phones", "select", device]))
                .Prepend(new ModuleTableRow(
                    "assign-phone",
                    [
                        "Assign phone and DN",
                        UserDnStatus(user.UserId, userExtension, did is null ? [] : [did]),
                    ],
                    did is { Assignment: null }
                        ? ["users", "phones", userId]
                        : null))
                .Prepend(new ModuleTableRow(
                    "user-dn",
                    ["LDAP user DN", Clean(userExtension)]))
                .Prepend(new ModuleTableRow(
                    "all-phones",
                    ["Browse", "All CUCM phones"],
                    ["phones", "list"]))
                .ToArray();
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"CUCM user: {user.UserId ?? userId}",
                ["ACTION", "DETAIL"],
                rows));
        }
        if (context.Arguments is ["phones", var phoneUserId])
        {
            var user = await RequireUserAsync(cucm, phoneUserId, context.CancellationToken);
            var did = await RequireAvailableUserDidForUserAsync(context, user);
            var rows = new List<ModuleTableRow>();
            await foreach (var phone in cucm.ListPhonesAsync(
                cancellationToken: context.CancellationToken))
            {
                var phoneName = phone.Name;
                if (string.IsNullOrWhiteSpace(phoneName))
                {
                    continue;
                }
                var ownedByAnother = !string.IsNullOrWhiteSpace(phone.OwnerUserName) &&
                    !phone.OwnerUserName.Equals(phoneUserId, StringComparison.OrdinalIgnoreCase);
                rows.Add(new ModuleTableRow(
                    phoneName,
                    [
                        phoneName,
                        Clean(phone.Description),
                        Clean(phone.OwnerUserName),
                        ownedByAnother
                            ? $"Reassign from {phone.OwnerUserName} to {did.Pattern}"
                            : $"Assign {did.Pattern}",
                    ],
                    ["users", "phone", phoneUserId, phoneName]));
            }
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Select a phone for {user.DisplayName ?? phoneUserId} ({did.Pattern})",
                ["PHONE", "DESCRIPTION", "OWNER", "STATUS"],
                rows));
        }
        if (context.Arguments is ["phone", var slotUserId, var slotPhoneName])
        {
            var user = await RequireUserAsync(cucm, slotUserId, context.CancellationToken);
            _ = await RequireAvailableUserDidForUserAsync(context, user);
            _ = await RequirePhoneAsync(cucm, slotPhoneName, context.CancellationToken);
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Assign {UserDidStore.NormalizeUserExtension(user.TelephoneNumber)} to {slotPhoneName}",
                "Line slot index",
                ["users", "review", slotUserId, slotPhoneName],
                "1"));
        }
        if (context.Arguments is
            ["review", var reviewUserId, var reviewPhoneName, var reviewSlotText] &&
            int.TryParse(reviewSlotText, out var reviewSlot) && reviewSlot > 0)
        {
            var user = await RequireUserAsync(cucm, reviewUserId, context.CancellationToken);
            var did = await RequireAvailableUserDidForUserAsync(context, user);
            var phone = await RequirePhoneAsync(cucm, reviewPhoneName, context.CancellationToken);
            var existing = await cucm.GetDirectoryNumberAsync(
                did.Pattern,
                did.RoutePartitionName,
                context.CancellationToken);
            EnsureUserDidCanBeAssigned(did, existing);
            var reviewUserResolvedPartition = existing?.RoutePartitionName ?? did.RoutePartitionName;
            var currentLine = phone.Lines.FirstOrDefault(line => line.Index == reviewSlot);
            var alreadyAssociated = user.AssociatedDevices.Contains(
                reviewPhoneName,
                StringComparer.OrdinalIgnoreCase);
            return ModuleCommandResult.Render(new ModuleTableResponse(
                PhoneOwnershipPolicy.ReviewTitle(
                    "Review user phone assignment",
                    phone.OwnerUserName,
                    reviewUserId),
                ["USER", "USER DN", "PARTITION", "PHONE", "SLOT", "CURRENT", "ASSOCIATION", "DN ACTION", "OWNER ACTION"],
                [
                    new ModuleTableRow(
                        "assign",
                        [
                            user.DisplayName ?? reviewUserId,
                            did.Pattern,
                            DisplayPartition(reviewUserResolvedPartition),
                            reviewPhoneName,
                            reviewSlot.ToString(),
                            Clean(currentLine?.Pattern),
                            alreadyAssociated ? "Keep existing" : "Add to user",
                            existing is null ? "Create in CUCM" : "Use existing CUCM DN",
                            OwnerActionLabel(phone.OwnerUserName, reviewUserId),
                        ],
                        [
                            "users", "assign", reviewUserId, reviewPhoneName, reviewSlot.ToString(),
                            did.Pattern, did.RoutePartitionName ?? string.Empty,
                            reviewUserResolvedPartition ?? string.Empty,
                        ]),
                ],
                SubmitMode: ModuleTableSubmitMode.Save));
        }
        if (context.Arguments is
            ["assign", var assignmentUserId, var assignmentPhoneName, var assignmentSlotText,
                var assignmentPattern, var inventoryPartition, var assignmentUserResolvedPartition] &&
            int.TryParse(assignmentSlotText, out var assignmentSlot) && assignmentSlot > 0)
        {
            var user = await RequireUserAsync(cucm, assignmentUserId, context.CancellationToken);
            var did = await RequireAvailableUserDidAsync(
                context,
                cucm,
                assignmentPattern,
                inventoryPartition);
            if (!string.Equals(
                UserDidStore.NormalizeUserExtension(user.TelephoneNumber),
                did.Pattern,
                StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"CUCM user '{assignmentUserId}' no longer maps to DN '{did.Pattern}'.");
            }
            var phone = await RequirePhoneAsync(
                cucm,
                assignmentPhoneName,
                context.CancellationToken);
            var previousOwnerUserId = Normalize(phone.OwnerUserName);
            var replacingOwner = previousOwnerUserId is not null &&
                !previousOwnerUserId.Equals(assignmentUserId, StringComparison.OrdinalIgnoreCase);
            var effectivePartition = Normalize(assignmentUserResolvedPartition);
            var existing = await cucm.GetDirectoryNumberAsync(
                did.Pattern,
                effectivePartition,
                context.CancellationToken);
            EnsureUserDidCanBeAssigned(did, existing);
            if (existing is null)
            {
                await cucm.AddDirectoryNumberAsync(
                    new CucmDirectoryNumberCreateRequest(
                        did.Pattern,
                        effectivePartition,
                        did.Description,
                        did.CallingSearchSpaceName,
                        did.VoiceMailProfileName),
                    context.CancellationToken);
            }

            var previousDevices = user.AssociatedDevices.ToArray();
            var addAssociation = !previousDevices.Contains(
                assignmentPhoneName,
                StringComparer.OrdinalIgnoreCase);
            if (addAssociation)
            {
                await cucm.UpdateUserAssociatedDevicesAsync(
                    assignmentUserId,
                    previousDevices.Append(assignmentPhoneName),
                    context.CancellationToken);
            }
            try
            {
                await cucm.AssignPhoneLineDirectoryNumberToUserAsync(
                    assignmentPhoneName,
                    assignmentSlot,
                    did.Pattern,
                    effectivePartition,
                    assignmentUserId,
                    context.CancellationToken);
            }
            catch (Exception assignmentException)
            {
                if (addAssociation)
                {
                    try
                    {
                        await cucm.UpdateUserAssociatedDevicesAsync(
                            assignmentUserId,
                            previousDevices,
                            context.CancellationToken);
                    }
                    catch (Exception rollbackException)
                    {
                        throw new InvalidOperationException(
                            "The phone update failed, and the user-device association could not " +
                            "be rolled back.",
                            new AggregateException(assignmentException, rollbackException));
                    }
                }
                throw;
            }
            await new UserDidStore(context.DataDirectory).MarkAssignedAsync(
                did.Pattern,
                did.RoutePartitionName,
                assignmentPhoneName,
                assignmentSlot,
                assignmentUserId,
                effectivePartition,
                context.CancellationToken);
            var assignmentWarnings = new List<string>();
            if (replacingOwner)
            {
                try
                {
                    await RemovePhoneFromPreviousOwnerAsync(
                        cucm,
                        previousOwnerUserId!,
                        assignmentPhoneName,
                        context.CancellationToken);
                }
                catch (Exception cleanupException)
                {
                    assignmentWarnings.Add(
                        $"could not remove '{assignmentPhoneName}' from previous owner " +
                        $"'{previousOwnerUserId}' associated devices: {cleanupException.Message}");
                }
            }
            try
            {
                await EnsureRoomLineAsync(cucm, assignmentPhoneName, context.CancellationToken);
            }
            catch (Exception roomException)
            {
                assignmentWarnings.Add($"could not ensure a room DN on line 3: {roomException.Message}");
            }
            var assignmentComposedDescription = await ComposeAndApplyPhoneDescriptionAsync(
                context, cucm, assignmentPhoneName, null, context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Assigned phone '{assignmentPhoneName}' and DN '{did.Pattern}' " +
                $"to CUCM user '{assignmentUserId}'." +
                (replacingOwner ? $" Replaced previous owner '{previousOwnerUserId}'." : string.Empty) +
                $" Description: '{assignmentComposedDescription}'." +
                (assignmentWarnings.Count == 0
                    ? string.Empty
                    : " WARNING: " + string.Join(" ", assignmentWarnings)));
        }

        return ModuleCommandResult.Fail(
            "Usage: vt cucm users list [--max <count>] [--page-size <count>]",
            exitCode: 2);
    }
    catch (Exception exception) when (IsExpected(exception))
    {
        return ModuleCommandResult.Fail(exception.Message);
    }
}

static string UserDnStatus(
    string? userId,
    string? extension,
    IReadOnlyList<UserDid> dids)
{
    if (extension is null)
    {
        return "No four-digit LDAP DN";
    }
    var did = dids.FirstOrDefault(candidate =>
        candidate.Pattern.Equals(extension, StringComparison.Ordinal));
    if (did is null)
    {
        return "Not in local pool";
    }
    if (did.Assignment is null)
    {
        return "Available";
    }
    return string.Equals(did.Assignment.UserId, userId, StringComparison.OrdinalIgnoreCase)
        ? $"Assigned to {did.Assignment.PhoneName}"
        : $"Assigned to {did.Assignment.UserId ?? did.Assignment.PhoneName}";
}

static async Task<UserDid?> FindUserDidAsync(ModuleContext context, string? extension)
{
    if (extension is null)
    {
        return null;
    }
    var matches = (await new UserDidStore(context.DataDirectory)
        .LoadAsync(context.CancellationToken))
        .Where(did => did.Pattern.Equals(extension, StringComparison.Ordinal))
        .ToArray();
    return matches.Length switch
    {
        0 => null,
        1 => matches[0],
        _ => throw new InvalidOperationException(
            $"User DN '{extension}' appears more than once in the local inventory."),
    };
}

static async Task<UserDid> RequireAvailableUserDidForUserAsync(
    ModuleContext context,
    CucmUser user,
    string? phoneName = null,
    int? lineIndex = null)
{
    var extension = UserDidStore.NormalizeUserExtension(user.TelephoneNumber) ??
        throw new InvalidOperationException(
            $"CUCM user '{user.UserId}' does not have a usable four-digit LDAP telephone number.");
    var did = await FindUserDidAsync(context, extension) ??
        throw new InvalidOperationException(
            $"CUCM user '{user.UserId}' maps to DN '{extension}', which is not in the local pool.");
    if (did.Assignment is { } assignment &&
        !(phoneName is not null &&
          lineIndex is not null &&
          assignment.PhoneName.Equals(phoneName, StringComparison.OrdinalIgnoreCase) &&
          assignment.LineIndex == lineIndex &&
          string.Equals(assignment.UserId, user.UserId, StringComparison.OrdinalIgnoreCase)))
    {
        throw new InvalidOperationException(
            $"User DN '{extension}' is already assigned to '{did.Assignment.PhoneName}'.");
    }
    return did;
}

static async Task<CucmUser> RequireUserAsync(
    CucmService cucm,
    string userId,
    CancellationToken cancellationToken) =>
    await cucm.GetUserAsync(userId, cancellationToken) ??
        throw new InvalidOperationException($"CUCM user '{userId}' was not found.");

// Describes what will happen to a phone's current owner when it's (re)assigned to userId,
// for display on review screens before the user confirms with Ctrl+Enter/Cmd+Enter.
static string OwnerActionLabel(string? currentOwner, string userId)
    => PhoneOwnershipPolicy.ActionLabel(currentOwner, userId);

// Removes a phone from a previous owner's associated devices after it has been reassigned to
// a new owner in CUCM, so the old owner doesn't retain a stale device association.
static async Task RemovePhoneFromPreviousOwnerAsync(
    CucmService cucm,
    string previousOwnerUserId,
    string phoneName,
    CancellationToken cancellationToken)
{
    var previousOwner = await cucm.GetUserAsync(previousOwnerUserId, cancellationToken);
    if (previousOwner is null)
    {
        return;
    }
    var remainingDevices = previousOwner.AssociatedDevices
        .Where(device => !device.Equals(phoneName, StringComparison.OrdinalIgnoreCase))
        .ToArray();
    if (remainingDevices.Length != previousOwner.AssociatedDevices.Count)
    {
        await cucm.UpdateUserAssociatedDevicesAsync(
            previousOwnerUserId,
            remainingDevices,
            cancellationToken);
    }
}

// School convention: line 1 carries the assigned user's DN, line 3 carries a shared room DN.
// Existing line 3 assignments are left untouched. There is no per-phone/location room-DID
// source yet, so a missing line 3 gets a placeholder room DN rather than blocking the
// phone/user assignment on unknown room data.
static async Task EnsureRoomLineAsync(
    CucmService cucm,
    string phoneName,
    CancellationToken cancellationToken)
{
    var phone = await RequirePhoneAsync(cucm, phoneName, cancellationToken);
    var lineThree = phone.Lines.FirstOrDefault(line => line.Index == 3);
    if (!string.IsNullOrWhiteSpace(lineThree?.Pattern))
    {
        return;
    }
    var roomPattern = RoomDidPlaceholderPattern();
    var existingRoomDn = await cucm.GetDirectoryNumberAsync(roomPattern, null, cancellationToken);
    if (existingRoomDn is null)
    {
        await cucm.AddDirectoryNumberAsync(
            new CucmDirectoryNumberCreateRequest(roomPattern),
            cancellationToken);
    }
    await cucm.AssignPhoneLineDirectoryNumberAsync(
        phoneName,
        3,
        roomPattern,
        null,
        cancellationToken);
}

// Placeholder room DN used to populate an empty line 3 until a real per-phone/location room
// DID source exists.
static string RoomDidPlaceholderPattern() => "89898989";

static async ValueTask<ModuleCommandOutcome> PhonesAsync(ModuleContext context)
{
    try
    {
        using var cucm = await CreateCucmAsync(context);
        if (TryParseListArguments(context.Arguments, out var maxRecords, out var pageSize))
        {
            await context.ReportActivityAsync(new("count-phones", "Counting CUCM phones"));
            var availablePhones = await cucm.CountPhonesAsync(context.CancellationToken);
            var totalPhones = Math.Min(availablePhones, maxRecords ?? availablePhones);
            if (totalPhones == 0)
            {
                await context.ReportActivityAsync(new("count-phones", "No CUCM phones found"));
            }
            else
            {
                await context.ReportActivityAsync(new(
                    "load-phones",
                    $"Loading 0 of {totalPhones} CUCM phones",
                    0,
                    totalPhones,
                    "phones"));
            }
            var rows = new List<ModuleTableRow>();
            await foreach (var phone in cucm.ListPhonesAsync(
                maxRecords,
                pageSize,
                context.CancellationToken))
            {
                var id = phone.Name ?? phone.Uuid ?? $"phone-{rows.Count + 1}";
                rows.Add(new ModuleTableRow(
                    id,
                    [
                        Clean(phone.Name),
                        Clean(phone.Description),
                        Clean(phone.Model ?? phone.Product),
                        Clean(phone.Protocol),
                        Clean(phone.OwnerUserName),
                    ],
                    string.IsNullOrWhiteSpace(phone.Name)
                        ? null
                        : ["phones", "select", phone.Name]));
                if (rows.Count <= totalPhones)
                {
                    await context.ReportActivityAsync(new(
                        "load-phones",
                        $"Loading {rows.Count} of {totalPhones} CUCM phones",
                        rows.Count,
                        totalPhones,
                        "phones"));
                }
            }
            if (rows.Count != totalPhones)
            {
                await context.ReportActivityAsync(new("load-phones", $"Loaded {rows.Count} CUCM phones"));
            }
            rows.Add(new ModuleTableRow(
                "add",
                ["<Add phone>", "Create a new, unregistered CUCM phone shell from scratch", "", "", ""],
                ["phones", "add"]));
            return ModuleCommandResult.Render(new ModuleTableResponse(
                "CUCM phones",
                ["NAME", "DESCRIPTION", "MODEL", "PROTOCOL", "OWNER"],
                rows));
        }
        if (context.Arguments is ["select", var phoneName])
        {
            var phone = await RequirePhoneAsync(cucm, phoneName, context.CancellationToken);
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"CUCM phone: {phone.Name ?? phoneName}",
                ["ACTION", "DETAIL"],
                [
                    new ModuleTableRow(
                        "numbers",
                        ["Numbers", $"{phone.Lines.Count} line appearance(s)"],
                        ["phones", "lines", phoneName]),
                    new ModuleTableRow(
                        "assign-user-did",
                        ["Assign user DN to slot", "Select an available user DN for a line index"],
                        ["phones", "assign-slot", phoneName]),
                    new ModuleTableRow(
                        "checks",
                        ["Check configuration", "Validate this phone against a named profile"],
                        ["phones", "check", phoneName]),
                    new ModuleTableRow(
                        "apply-template",
                        [
                            "Apply template",
                            "Select a phone template and provide its required values",
                        ],
                        ClassroomWorkflowNavigation.SelectTemplate(phoneName)),
                    new ModuleTableRow(
                        "edit",
                        ["Edit", "Update description, device pool, and owner"],
                        ["phones", "edit", phoneName]),
                    new ModuleTableRow(
                        "apply-configuration",
                        ["Apply configuration", "Soft refresh pending CUCM configuration on the phone"],
                        ["phones", "apply-configuration", phoneName]),
                    new ModuleTableRow(
                        "reset",
                        ["Reset phone", "Hard reset the phone and reload its CUCM configuration"],
                        ["phones", "reset-review", phoneName]),
                ]));
        }
        if (context.Arguments is ["apply-configuration", var phoneNameToRefresh])
        {
            _ = await RequirePhoneAsync(cucm, phoneNameToRefresh, context.CancellationToken);
            await cucm.ApplyPhoneConfigurationAsync(phoneNameToRefresh, context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Requested a configuration refresh for '{phoneNameToRefresh}'.");
        }
        if (context.Arguments is ["reset-review", var phoneNameToReset])
        {
            _ = await RequirePhoneAsync(cucm, phoneNameToReset, context.CancellationToken);
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Reset CUCM phone: {phoneNameToReset}",
                ["PHONE", "ACTION"],
                [
                    new ModuleTableRow(
                        "reset",
                        [phoneNameToReset, "Hard reset and reload configuration"],
                        ["phones", "reset", phoneNameToReset]),
                ],
                SubmitMode: ModuleTableSubmitMode.Save));
        }
        if (context.Arguments is ["reset", var phoneNameForHardReset])
        {
            _ = await RequirePhoneAsync(cucm, phoneNameForHardReset, context.CancellationToken);
            await cucm.HardResetPhoneAsync(phoneNameForHardReset, context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Requested a hard reset for '{phoneNameForHardReset}'.");
        }
        if (context.Arguments is ["template", var templatePhoneName])
        {
            _ = await RequirePhoneAsync(cucm, templatePhoneName, context.CancellationToken);
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Select a template for {templatePhoneName}",
                ["TEMPLATE", "REQUIRED VALUES", "RESULT"],
                [
                    new ModuleTableRow(
                        "classroom",
                        [
                            "Classroom",
                            "User, location, room number",
                            "Applies the location profile, user DN, and room DN",
                        ],
                        ClassroomWorkflowNavigation.Apply(templatePhoneName)),
                    new ModuleTableRow(
                        "shared-room",
                        [
                            "Shared Room",
                            "Location, room number",
                            "Applies the room configuration without selecting a user DN",
                        ],
                        ClassroomWorkflowNavigation.SharedRoom(templatePhoneName)),
                ]));
        }
        if (context.Arguments is ["assign-slot", var phoneNameForSlot])
        {
            var phoneForSlotList = await RequirePhoneAsync(cucm, phoneNameForSlot, context.CancellationToken);
            var nextSlotIndex = phoneForSlotList.Lines.Count == 0
                ? 1
                : phoneForSlotList.Lines.Max(line => line.Index) + 1;
            var slotRows = phoneForSlotList.Lines
                .OrderBy(line => line.Index)
                .Select(line => new ModuleTableRow(
                    $"slot-{line.Index}",
                    [
                        line.Index.ToString(),
                        string.IsNullOrWhiteSpace(line.Pattern) ? "<Empty>" : Clean(line.Pattern),
                        Clean(line.RoutePartitionName),
                        Clean(line.Label),
                    ],
                    ["phones", "slot", phoneNameForSlot, line.Index.ToString()]))
                .ToList();
            slotRows.Add(new ModuleTableRow(
                "slot-next",
                [nextSlotIndex.ToString(), "<Add new line>", string.Empty, string.Empty],
                ["phones", "slot", phoneNameForSlot, nextSlotIndex.ToString()]));
            slotRows.Add(new ModuleTableRow(
                "slot-custom",
                ["Custom", "Enter a specific line index", string.Empty, string.Empty],
                ["phones", "assign-slot-custom", phoneNameForSlot]));
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Assign user DN on {phoneForSlotList.Name ?? phoneNameForSlot}",
                ["INDEX", "CURRENT NUMBER", "PARTITION", "LABEL"],
                slotRows));
        }
        if (context.Arguments is ["assign-slot-custom", var phoneNameForSlotCustom])
        {
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Assign user DID on {phoneNameForSlotCustom}",
                "Line slot index",
                ["phones", "slot", phoneNameForSlotCustom]));
        }
        if (context.Arguments is ["slot", var phoneNameForSlotSelection, var slotIndexText] &&
            int.TryParse(slotIndexText, out var slotIndex) && slotIndex > 0)
        {
            var phoneForSlotSelection = await RequirePhoneAsync(
                cucm,
                phoneNameForSlotSelection,
                context.CancellationToken);
            var note = phoneForSlotSelection.Lines.Any(line => line.Index == slotIndex)
                ? null
                :
                    $"Note: line {slotIndex} doesn't exist yet on {phoneNameForSlotSelection}. CUCM " +
                    "only accepts a new line at a position defined as a Line-type button in the " +
                    $"phone's button template ('{Clean(phoneForSlotSelection.PhoneTemplateName)}'). " +
                    "If the assignment below fails, change the phone's button template via " +
                    "'phones edit' to one with more line positions, then retry.";
            return ModuleCommandResult.Render(await CreateAvailableUserDidsResponseAsync(
                context,
                cucm,
                phoneNameForSlotSelection,
                slotIndex,
                note));
        }
        if (context.Arguments is ["check", var phoneNameForChecks])
        {
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Configuration checks for {phoneNameForChecks}",
                ["PROFILE", "DETAIL"],
                [
                    new ModuleTableRow(
                        "basic-room",
                        ["Basic room", "No checks configured yet"],
                        ["phones", "check", phoneNameForChecks, "basic-room"]),
                    new ModuleTableRow(
                        "classroom",
                        ["Classroom", "Validate the owner's DN and building-derived room routing"],
                        ["phones", "check", phoneNameForChecks, "classroom"]),
                    new ModuleTableRow(
                        "room-routing",
                        ["Room routing", "Validate the room line's partition against its building"],
                        ["phones", "check", phoneNameForChecks, "room-routing"]),
                ]));
        }
        if (context.Arguments is ["check", var phoneNameToCheck, var profileName] &&
            PhoneConfigurationChecks.TryParseProfile(profileName, out var profile))
        {
            await context.ReportActivityAsync(new("check-phone", "Loading CUCM phone", 0, 3));
            var phone = await RequirePhoneAsync(cucm, phoneNameToCheck, context.CancellationToken);
            IReadOnlyList<PhoneCheckResult> results;
            if (profile == PhoneConfigurationProfile.RoomRouting)
            {
                await context.ReportActivityAsync(new("check-phone", "Resolving building patterns", 1, 3));
                var buildingPatterns = await LoadBuildingPatternsAsync(context);
                await context.ReportActivityAsync(new("check-phone", "Evaluating room routing", 2, 3));
                results = PhoneConfigurationChecks.EvaluateRoomRouting(phone, buildingPatterns);
            }
            else if (profile == PhoneConfigurationProfile.Classroom)
            {
                await context.ReportActivityAsync(new("check-phone", "Resolving classroom policy and owner", 1, 3));
                var buildingPatterns = await LoadBuildingPatternsAsync(context);
                var compliancePolicies = PhoneConfigurationChecks.ParseTemplateCompliancePolicies(
                    context.Configuration.GetValueOrDefault("template-compliance-policies") ?? "{}");
                var owner = string.IsNullOrWhiteSpace(phone.OwnerUserName)
                    ? null
                    : await cucm.GetUserAsync(phone.OwnerUserName, context.CancellationToken);
                var userLineIndexForCheck = PhoneConfigurationChecks.TryResolveClassroomUserLineIndex(
                    phone, compliancePolicies);
                var userLineForCheck = userLineIndexForCheck is { } userLineIndex
                    ? phone.Lines.FirstOrDefault(line => line.Index == userLineIndex)
                    : null;
                var userDirectoryNumber = string.IsNullOrWhiteSpace(userLineForCheck?.Pattern)
                    ? null
                    : await cucm.GetDirectoryNumberAsync(
                        userLineForCheck.Pattern,
                        userLineForCheck.RoutePartitionName,
                        context.CancellationToken);
                var userDidDefaults = await LoadModuleDefaultsAsync(context);
                var expectedForwardCss = Normalize(userDidDefaults.ForwardCallingSearchSpace);
                var expectedActivationPolicy = Normalize(userDidDefaults.CallingSearchSpaceActivationPolicy);
                var expectedRingDuration = userDidDefaults.NoAnswerRingDurationSeconds;
                var voiceMailProfiles = new List<string>();
                await foreach (var resource in cucm.ListVoiceMailProfilesAsync(
                    cancellationToken: context.CancellationToken))
                {
                    voiceMailProfiles.Add(resource.Name);
                }
                await context.ReportActivityAsync(new("check-phone", "Evaluating classroom configuration", 2, 3));
                results = PhoneConfigurationChecks.EvaluateClassroom(
                    phone,
                    owner,
                    compliancePolicies,
                    buildingPatterns,
                    userDirectoryNumber,
                    expectedForwardCss,
                    expectedActivationPolicy,
                    expectedRingDuration,
                    voiceMailProfiles);
                var checkBuildingCodes = PhoneConfigurationChecks.FindBuildingCodesForDevicePool(
                    buildingPatterns, phone.DevicePoolName);
                var checkBuildingCode = checkBuildingCodes.Count == 1 ? checkBuildingCodes[0] : null;
                var actualDeviceCss = await PhoneDeviceCallingSearchSpace.GetAsync(
                    cucm, phone.Name ?? phoneNameToCheck, context.CancellationToken);
                results =
                [
                    .. results,
                    PhoneDeviceCallingSearchSpace.Evaluate(
                        checkBuildingCode,
                        checkBuildingCode is null
                            ? null
                            : PhoneDeviceCallingSearchSpace.Resolve(
                                buildingPatterns[checkBuildingCode], userDidDefaults),
                        actualDeviceCss),
                ];
            }
            else
            {
                await context.ReportActivityAsync(new("check-phone", "Resolving phone assignment", 1, 3));
                var assignment = PhoneConfigurationChecks.ResolvePlaceholderAssignment(
                    phone,
                    context.Configuration.GetValueOrDefault("phone-check-placeholder") ?? "{}");
                var roomPartitions = PhoneConfigurationChecks.ParseRoomPartitions(
                    context.Configuration.GetValueOrDefault("room-partitions") ?? "{}");
                await context.ReportActivityAsync(new("check-phone", "Evaluating classroom configuration", 2, 3));
                results = PhoneConfigurationChecks.Evaluate(
                    profile,
                    phone,
                    assignment,
                    roomPartitions);
            }
            await context.ReportActivityAsync(new("check-phone", "Phone configuration check complete", 3, 3));
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"{FormatProfile(profile)} check: {phone.Name ?? phoneNameToCheck}",
                ["CHECK", "EXPECTED", "ACTUAL", "RESULT", "DETAIL"],
                results.Select((result, index) => new ModuleTableRow(
                    $"check-{index + 1}",
                    [
                        result.Name,
                        result.Expected,
                        result.Actual,
                        PhoneConfigurationChecks.DisplayStatus(result.Status),
                        result.Detail,
                    ])).ToArray(),
                Selectable: false,
                Searchable: false));
        }
        if (context.Arguments is ["lines", var phoneNameForLines])
        {
            var phone = await RequirePhoneAsync(
                cucm,
                phoneNameForLines,
                context.CancellationToken);
            var rows = phone.Lines.Select(line => new ModuleTableRow(
                $"{phoneNameForLines}:{line.Index}",
                [
                    line.Index.ToString(),
                    Clean(line.Pattern),
                    Clean(line.RoutePartitionName),
                    Clean(line.Label),
                    Clean(line.Display),
                ],
                ["phones", "line", phoneNameForLines, line.Index.ToString()])).ToList();
            var nextLineIndex = phone.Lines.Count == 0 ? 1 : phone.Lines.Max(line => line.Index) + 1;
            rows.Add(new ModuleTableRow(
                $"{phoneNameForLines}:add",
                [nextLineIndex.ToString(), "<Add new line>", string.Empty, string.Empty, string.Empty],
                ["phones", "line", phoneNameForLines, nextLineIndex.ToString()]));
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Numbers on {phone.Name ?? phoneNameForLines}",
                ["INDEX", "NUMBER", "PARTITION", "LABEL", "DISPLAY"],
                rows));
        }
        if (context.Arguments is ["line", var phoneNameForLine, var indexText] &&
            int.TryParse(indexText, out var lineIndex) && lineIndex > 0)
        {
            var linePhone = await RequirePhoneAsync(cucm, phoneNameForLine, context.CancellationToken);
            var line = linePhone.Lines.FirstOrDefault(candidate => candidate.Index == lineIndex);
            var lineRows = new List<ModuleTableRow>
            {
                new(
                    "set-dn",
                    ["Set directory number", Clean(line?.Pattern)],
                    ["phones", "dn", phoneNameForLine, lineIndex.ToString()]),
                new(
                    "assign-user-did",
                    ["Assign available user DN", "Select from the local approved inventory"],
                    ["phones", "dids", phoneNameForLine, lineIndex.ToString()]),
                new(
                    "assign-room-did",
                    ["Assign room DN", "Create or reuse a room DN by building + room number"],
                    ["phones", "room-building", phoneNameForLine, lineIndex.ToString()]),
                new(
                    "dn-options",
                    ["Set DN options", "Per-field editor: partition, alerting name, caller ID, " +
                        "label, external mask, owner (F1 to apply a template)"],
                    ["phones", "dn-options", phoneNameForLine, lineIndex.ToString()]),
            };
            // Label/caller ID/removal require an existing line appearance with a DN in CUCM; a
            // brand-new (not-yet-assigned) index has nothing there yet to update or remove.
            if (line is not null && !string.IsNullOrWhiteSpace(line.Pattern))
            {
                lineRows.Add(new ModuleTableRow(
                    "set-label",
                    ["Set label", Clean(line.Label)],
                    ["phones", "label", phoneNameForLine, lineIndex.ToString()]));
                lineRows.Add(new ModuleTableRow(
                    "set-caller-id",
                    ["Set caller ID", Clean(line.Display)],
                    ["phones", "caller-id", phoneNameForLine, lineIndex.ToString()]));
                lineRows.Add(new ModuleTableRow(
                    "remove-dn",
                    ["Remove directory number", $"Clear {line.Pattern}"],
                    ["phones", "remove-line-review", phoneNameForLine, lineIndex.ToString()]));
            }
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"{line?.Pattern ?? $"Line {lineIndex} (new)"} on {phoneNameForLine}",
                ["ACTION", "CURRENT VALUE"],
                lineRows));
        }
        if (context.Arguments is ["dn-options", var phoneNameForDnOptions, var dnOptionsIndexText] &&
            int.TryParse(dnOptionsIndexText, out var dnOptionsIndex) && dnOptionsIndex > 0)
        {
            var dnOptionsPhone = await RequirePhoneAsync(cucm, phoneNameForDnOptions, context.CancellationToken);
            var dnOptionsLine = dnOptionsPhone.Lines.FirstOrDefault(candidate => candidate.Index == dnOptionsIndex);
            var dnOptionsRows = new List<ModuleTableRow>
            {
                new(
                    "dn",
                    ["Directory number & partition", $"{Clean(dnOptionsLine?.Pattern)} " +
                        $"({DisplayPartition(dnOptionsLine?.RoutePartitionName)})"],
                    ["phones", "dn", phoneNameForDnOptions, dnOptionsIndex.ToString()]),
            };
            // Alerting name/caller ID/label/external mask/owner only make sense once a DN is
            // assigned; Apply Template (F1) is how a brand-new line gets one of those from scratch.
            if (dnOptionsLine is not null && !string.IsNullOrWhiteSpace(dnOptionsLine.Pattern))
            {
                var dnOptionsDn = await cucm.GetDirectoryNumberAsync(
                    dnOptionsLine.Pattern,
                    dnOptionsLine.RoutePartitionName,
                    context.CancellationToken);
                dnOptionsRows.Add(new ModuleTableRow(
                    "alerting-name",
                    ["Alerting name", Clean(dnOptionsDn?.AlertingName)],
                    ["phones", "alerting-name", phoneNameForDnOptions, dnOptionsIndex.ToString()]));
                dnOptionsRows.Add(new ModuleTableRow(
                    "caller-id",
                    ["Caller ID (display)", Clean(dnOptionsLine.Display)],
                    ["phones", "caller-id", phoneNameForDnOptions, dnOptionsIndex.ToString()]));
                dnOptionsRows.Add(new ModuleTableRow(
                    "label",
                    ["Line text label", Clean(dnOptionsLine.Label)],
                    ["phones", "label", phoneNameForDnOptions, dnOptionsIndex.ToString()]));
                dnOptionsRows.Add(new ModuleTableRow(
                    "external-mask",
                    ["External phone number mask", Clean(dnOptionsLine.ExternalPhoneNumberMask)],
                    ["phones", "external-mask", phoneNameForDnOptions, dnOptionsIndex.ToString()]));
                dnOptionsRows.Add(new ModuleTableRow(
                    "owner",
                    ["Owner (associated end user)", Clean(dnOptionsPhone.OwnerUserName)],
                    ["phones", "dn-owner", phoneNameForDnOptions, dnOptionsIndex.ToString()]));
            }
                    return ModuleCommandResult.Render(new ModuleTableResponse(
                $"DN options: {dnOptionsLine?.Pattern ?? $"line {dnOptionsIndex} (new)"} on " +
                    $"{phoneNameForDnOptions}",
                ["FIELD", "CURRENT VALUE"],
                dnOptionsRows,
                QuickActions:
                [
                    new ModuleQuickAction(
                        "F1",
                        "Apply template",
                        ["phones", "apply-template", phoneNameForDnOptions, dnOptionsIndex.ToString()]),
                ]));
        }
        if (context.Arguments is ["dn", var phoneNameForDnPrompt, var dnIndexText] &&
            int.TryParse(dnIndexText, out var dnIndex) && dnIndex > 0)
        {
            var dnPhone = await RequirePhoneAsync(cucm, phoneNameForDnPrompt, context.CancellationToken);
            var line = dnPhone.Lines.FirstOrDefault(candidate => candidate.Index == dnIndex);
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Set directory number for line {dnIndex} on {phoneNameForDnPrompt}",
                "Directory number",
                ["phones", "set-dn-partition", phoneNameForDnPrompt, dnIndex.ToString()],
                line?.Pattern));
        }
        if (context.Arguments is
            ["set-dn-partition", var dnPartitionPhoneName, var dnPartitionIndexText, var dnPartitionPattern] &&
            int.TryParse(dnPartitionIndexText, out var dnPartitionIndex) && dnPartitionIndex > 0 &&
            !string.IsNullOrWhiteSpace(dnPartitionPattern))
        {
            var dnPartitionPhone = await RequirePhoneAsync(
                cucm, dnPartitionPhoneName, context.CancellationToken);
            var dnPartitionLine = dnPartitionPhone.Lines.FirstOrDefault(
                candidate => candidate.Index == dnPartitionIndex);
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Route partition for {dnPartitionPattern} on line {dnPartitionIndex}",
                "Route partition (leave blank for none)",
                ["phones", "set-dn", dnPartitionPhoneName, dnPartitionIndex.ToString(), dnPartitionPattern],
                dnPartitionLine?.RoutePartitionName,
                AllowEmpty: true));
        }
        if (context.Arguments is ["dids", var phoneNameForDids, var didIndexText] &&
            int.TryParse(didIndexText, out var didIndex) && didIndex > 0)
        {
            return ModuleCommandResult.Render(
                await CreateAvailableUserDidsResponseAsync(context, cucm, phoneNameForDids, didIndex));
        }
        if (context.Arguments is
            ["did-review", var phoneNameForDidReview, var reviewIndexText, var reviewPattern, var reviewPartition] &&
            int.TryParse(reviewIndexText, out var reviewIndex) && reviewIndex > 0)
        {
            var phone = await RequirePhoneAsync(
                cucm,
                phoneNameForDidReview,
                context.CancellationToken);
            var line = phone.Lines.FirstOrDefault(candidate => candidate.Index == reviewIndex);
            var did = await RequireAvailableUserDidAsync(
                context,
                cucm,
                reviewPattern,
                reviewPartition);
            var existing = await cucm.GetDirectoryNumberAsync(
                did.Pattern,
                did.RoutePartitionName,
                context.CancellationToken);
            EnsureUserDidCanBeAssigned(did, existing);
            var reviewResolvedPartition = existing?.RoutePartitionName ?? did.RoutePartitionName;
            return ModuleCommandResult.Render(new ModuleTableResponse(
                "Review user DN assignment",
                ["PHONE", "SLOT", "CURRENT", "USER DN", "PARTITION", "DN ACTION", "OWNER"],
                [
                    new ModuleTableRow(
                        "assign",
                        [
                            phone.Name ?? phoneNameForDidReview,
                            reviewIndex.ToString(),
                            string.IsNullOrWhiteSpace(line?.Pattern) ? "<Empty>" : Clean(line.Pattern),
                            did.Pattern,
                            DisplayPartition(reviewResolvedPartition),
                            existing is null ? "Create in CUCM" : "Use existing CUCM DN",
                            Clean(phone.OwnerUserName),
                        ],
                        [
                            "phones", "assign-did", phoneNameForDidReview, reviewIndex.ToString(),
                            did.Pattern, did.RoutePartitionName ?? string.Empty,
                            reviewResolvedPartition ?? string.Empty,
                        ]),
                ],
                SubmitMode: ModuleTableSubmitMode.Save));
        }
        if (context.Arguments is
            ["assign-did", var phoneNameForDidAssignment, var assignmentIndexText,
                var assignmentPattern, var inventoryPartition, var assignmentResolvedPartition] &&
            int.TryParse(assignmentIndexText, out var assignmentIndex) && assignmentIndex > 0)
        {
            var phone = await RequirePhoneAsync(
                cucm,
                phoneNameForDidAssignment,
                context.CancellationToken);
            var did = await RequireAvailableUserDidAsync(
                context,
                cucm,
                assignmentPattern,
                inventoryPartition);
            var existing = await cucm.GetDirectoryNumberAsync(
                did.Pattern,
                Normalize(assignmentResolvedPartition),
                context.CancellationToken);
            EnsureUserDidCanBeAssigned(did, existing);
            if (existing is null)
            {
                await cucm.AddDirectoryNumberAsync(
                    new CucmDirectoryNumberCreateRequest(
                        did.Pattern,
                        Normalize(assignmentResolvedPartition),
                        did.Description,
                        did.CallingSearchSpaceName,
                        did.VoiceMailProfileName),
                    context.CancellationToken);
            }
            var lineExistedBeforeAssignment = phone.Lines.Any(line => line.Index == assignmentIndex);
            try
            {
                await cucm.AssignPhoneLineDirectoryNumberAsync(
                    phoneNameForDidAssignment,
                    assignmentIndex,
                    did.Pattern,
                    Normalize(assignmentResolvedPartition),
                    context.CancellationToken);
            }
            catch (Exception assignException) when (!lineExistedBeforeAssignment)
            {
                throw new InvalidOperationException(
                    $"Could not add a new line at index {assignmentIndex} on '{phoneNameForDidAssignment}'. " +
                    $"This phone's button template ('{Clean(phone.PhoneTemplateName)}') may not define a " +
                    "Line-type button at that position. Change the phone's button template via " +
                    $"'phones edit' to one with more line positions, then retry. CUCM error: " +
                    $"{assignException.Message}",
                    assignException);
            }
            await new UserDidStore(context.DataDirectory).MarkAssignedAsync(
                did.Pattern,
                did.RoutePartitionName,
                phoneNameForDidAssignment,
                assignmentIndex,
                phone.OwnerUserName,
                Normalize(assignmentResolvedPartition),
                context.CancellationToken);
            var didComposedDescription = await ComposeAndApplyPhoneDescriptionAsync(
                context, cucm, phoneNameForDidAssignment, null, context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Assigned user DN '{did.Pattern}' to line {assignmentIndex} on {phoneNameForDidAssignment}" +
                (existing is null ? " after creating the DN in CUCM." : ".") +
                $" Description: '{didComposedDescription}'.");
        }
        if (context.Arguments is
            ["set-dn", var phoneNameForDnUpdate, var dnUpdateIndexText, var newDn, var newDnPartitionRaw] &&
            int.TryParse(dnUpdateIndexText, out var dnUpdateIndex) && dnUpdateIndex > 0)
        {
            var dnUpdatePhone = await RequirePhoneAsync(
                cucm, phoneNameForDnUpdate, context.CancellationToken);
            var lineExistedBeforeDnUpdate = dnUpdatePhone.Lines.Any(line => line.Index == dnUpdateIndex);
            var newDnPartition = Normalize(newDnPartitionRaw);
            try
            {
                await cucm.AssignPhoneLineDirectoryNumberAsync(
                    phoneNameForDnUpdate,
                    dnUpdateIndex,
                    newDn,
                    newDnPartition,
                    context.CancellationToken);
            }
            catch (Exception assignException) when (!lineExistedBeforeDnUpdate)
            {
                throw new InvalidOperationException(
                    $"Could not add a new line at index {dnUpdateIndex} on '{phoneNameForDnUpdate}'. " +
                    $"This phone's button template ('{Clean(dnUpdatePhone.PhoneTemplateName)}') may not " +
                    "define a Line-type button at that position. Change the phone's button template via " +
                    $"'phones edit' to one with more line positions, then retry. CUCM error: " +
                    $"{assignException.Message}",
                    assignException);
            }
            var dnUpdateComposedDescription = await ComposeAndApplyPhoneDescriptionAsync(
                context, cucm, phoneNameForDnUpdate, null, context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Updated line {dnUpdateIndex} on {phoneNameForDnUpdate} to directory number '{newDn}'. " +
                $"Description: '{dnUpdateComposedDescription}'.");
        }
        if (context.Arguments is ["room-building", var phoneNameForRoomBuilding, var roomLineIndexText] &&
            int.TryParse(roomLineIndexText, out var roomBuildingLineIndex) && roomBuildingLineIndex > 0)
        {
            _ = await RequirePhoneAsync(cucm, phoneNameForRoomBuilding, context.CancellationToken);
            var buildingPatterns = await RequireBuildingPatternsAsync(context);
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Select a building for line {roomBuildingLineIndex} on {phoneNameForRoomBuilding}",
                ["BUILDING", "PARTITION", "DEVICE POOLS"],
                buildingPatterns
                    .OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
                    .Select(pair => new ModuleTableRow(
                        pair.Key,
                        [
                            pair.Key,
                            pair.Value.RoutePartitionName,
                            pair.Value.DevicePoolNames.Count == 0
                                ? "<none>"
                                : string.Join(", ", pair.Value.DevicePoolNames),
                        ],
                        [
                            "phones", "room-number", phoneNameForRoomBuilding,
                            roomBuildingLineIndex.ToString(), pair.Key,
                        ]))
                    .ToArray()));
        }
        if (context.Arguments is
            ["room-number", var phoneNameForRoomNumber, var roomNumberLineIndexText, var roomBuildingCode] &&
            int.TryParse(roomNumberLineIndexText, out var roomNumberLineIndex) && roomNumberLineIndex > 0)
        {
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Room number for building {roomBuildingCode}",
                "Room number (3 digits)",
                [
                    "phones", "room-review", phoneNameForRoomNumber,
                    roomNumberLineIndex.ToString(), roomBuildingCode,
                ]));
        }
        if (context.Arguments is
            ["room-review", var phoneNameForRoomReview, var roomReviewLineIndexText,
                var roomReviewBuildingCode, var roomNumber] &&
            int.TryParse(roomReviewLineIndexText, out var roomReviewLineIndex) && roomReviewLineIndex > 0)
        {
            if (!PhoneConfigurationChecks.IsRoomNumber(roomNumber))
            {
                throw new InvalidOperationException(
                    $"'{roomNumber}' is not a valid three-digit room number.");
            }
            var phone = await RequirePhoneAsync(cucm, phoneNameForRoomReview, context.CancellationToken);
            var line = phone.Lines.FirstOrDefault(candidate => candidate.Index == roomReviewLineIndex);
            var buildingPatterns = await RequireBuildingPatternsAsync(context);
            var buildingPattern = RequireBuildingPattern(buildingPatterns, roomReviewBuildingCode);
            var existing = await cucm.GetDirectoryNumberAsync(
                roomNumber,
                buildingPattern.RoutePartitionName,
                context.CancellationToken);
            EnsureRoomDidCanBeAssigned(roomNumber, buildingPattern.RoutePartitionName, existing);
            return ModuleCommandResult.Render(new ModuleTableResponse(
                "Review room DN assignment",
                ["PHONE", "SLOT", "CURRENT", "ROOM DN", "BUILDING", "PARTITION", "DN ACTION"],
                [
                    new ModuleTableRow(
                        "assign",
                        [
                            phone.Name ?? phoneNameForRoomReview,
                            roomReviewLineIndex.ToString(),
                            string.IsNullOrWhiteSpace(line?.Pattern) ? "<Empty>" : Clean(line.Pattern),
                            roomNumber,
                            roomReviewBuildingCode,
                            DisplayPartition(buildingPattern.RoutePartitionName),
                            existing is null ? "Create in CUCM" : "Use existing CUCM DN",
                        ],
                        [
                            "phones", "assign-room", phoneNameForRoomReview,
                            roomReviewLineIndex.ToString(), roomReviewBuildingCode, roomNumber,
                        ]),
                ],
                SubmitMode: ModuleTableSubmitMode.Save));
        }
        if (context.Arguments is
            ["assign-room", var phoneNameForRoomAssignment, var roomAssignLineIndexText,
                var roomAssignBuildingCode, var roomAssignNumber] &&
            int.TryParse(roomAssignLineIndexText, out var roomAssignLineIndex) && roomAssignLineIndex > 0)
        {
            if (!PhoneConfigurationChecks.IsRoomNumber(roomAssignNumber))
            {
                throw new InvalidOperationException(
                    $"'{roomAssignNumber}' is not a valid three-digit room number.");
            }
            var buildingPatterns = await RequireBuildingPatternsAsync(context);
            var buildingPattern = RequireBuildingPattern(buildingPatterns, roomAssignBuildingCode);
            var existing = await cucm.GetDirectoryNumberAsync(
                roomAssignNumber,
                buildingPattern.RoutePartitionName,
                context.CancellationToken);
            EnsureRoomDidCanBeAssigned(roomAssignNumber, buildingPattern.RoutePartitionName, existing);
            if (existing is null)
            {
                await cucm.AddDirectoryNumberAsync(
                    new CucmDirectoryNumberCreateRequest(
                        roomAssignNumber,
                        buildingPattern.RoutePartitionName,
                        $"Room {roomAssignNumber} ({roomAssignBuildingCode})"),
                    context.CancellationToken);
            }
            await cucm.AssignPhoneLineDirectoryNumberAsync(
                phoneNameForRoomAssignment,
                roomAssignLineIndex,
                roomAssignNumber,
                buildingPattern.RoutePartitionName,
                context.CancellationToken);
            var roomAssignComposedDescription = await ComposeAndApplyPhoneDescriptionAsync(
                context, cucm, phoneNameForRoomAssignment, null, context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Assigned room DN '{roomAssignNumber}' (building {roomAssignBuildingCode}) to line " +
                $"{roomAssignLineIndex} on {phoneNameForRoomAssignment}" +
                (existing is null ? " after creating the DN in CUCM." : ".") +
                $" Description: '{roomAssignComposedDescription}'.");
        }
        if (context.Arguments is ["shared-room", var sharedPhoneName])
        {
            _ = await RequirePhoneAsync(cucm, sharedPhoneName, context.CancellationToken);
            var patterns = await RequireBuildingPatternsAsync(context);
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Select a room location for {sharedPhoneName}",
                ["LOCATION", "ROOM PARTITION", "TARGET DEVICE POOL"],
                patterns.OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
                    .Select(pair => new ModuleTableRow(
                        pair.Key,
                        [pair.Key, pair.Value.RoutePartitionName, pair.Value.DevicePoolName ?? "<not configured>"],
                        ClassroomWorkflowNavigation.SharedRoomBuilding(sharedPhoneName, pair.Key)))
                    .ToArray()));
        }
        if (context.Arguments is ["shared-room-number", var sharedNumberPhone, var sharedBuilding])
        {
            _ = RequireBuildingPattern(await RequireBuildingPatternsAsync(context), sharedBuilding);
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Room number for location {sharedBuilding}",
                "Room number (3 digits)",
                ["phones", "shared-room-scope", sharedNumberPhone, sharedBuilding]));
        }
        if (context.Arguments is
            ["shared-room-scope", var sharedScopePhone, var sharedScopeBuilding, var sharedRoomNumber])
        {
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Choose what to apply for {sharedScopePhone}",
                ["SCOPE", "DETAIL"],
                [
                    new ModuleTableRow(
                        "room",
                        ["Room only", "No user DN or user association"],
                        ClassroomWorkflowNavigation.SharedRoomReview(
                            sharedScopePhone, sharedScopeBuilding, sharedRoomNumber)),
                ]));
        }
        if (context.Arguments is ["classroom", var classroomPhoneName])
        {
            var classroomPhone = await RequirePhoneAsync(
                cucm,
                classroomPhoneName,
                context.CancellationToken);
            var classroomDids = await new UserDidStore(context.DataDirectory).LoadAsync(context.CancellationToken);
            var classroomUserRows = new List<ModuleTableRow>();
            await foreach (var user in cucm.ListUsersAsync(cancellationToken: context.CancellationToken))
            {
                if (string.IsNullOrWhiteSpace(user.UserId))
                {
                    continue;
                }
                UserDidSelection? selection = null;
                string status;
                try
                {
                    var assignedExtension = UserDidStore.NormalizeUserExtension(
                        user.PrimaryExtension?.Pattern) ??
                        UserDidStore.NormalizeUserExtension(user.TelephoneNumber);
                    var currentUserLine = classroomPhone.Lines.FirstOrDefault(line =>
                        string.Equals(
                            UserDidStore.NormalizeUserExtension(line.Pattern),
                            assignedExtension,
                            StringComparison.Ordinal));
                    selection = UserDidSelector.Select(
                        classroomDids,
                        user.TelephoneNumber,
                        user.UserId,
                        classroomPhoneName,
                        primaryExtensionPattern: user.PrimaryExtension?.Pattern,
                        primaryExtensionRoutePartitionName: user.PrimaryExtension?.RoutePartitionName,
                        currentOwnerUserId: classroomPhone.OwnerUserName,
                        currentLinePattern: currentUserLine?.Pattern,
                        currentLineRoutePartitionName: currentUserLine?.RoutePartitionName);
                    status = selection.UsesInventoryFallback
                        ? "Ready (unused DN fallback)"
                        : "Ready (assigned user DN)";
                }
                catch (InvalidOperationException exception)
                {
                    status = exception.Message;
                }
                classroomUserRows.Add(new ModuleTableRow(
                    user.UserId,
                    [Clean(user.UserId), Clean(user.DisplayName), Clean(selection?.Did.Pattern), status],
                    selection is not null
                        ? ClassroomWorkflowNavigation.SelectUser(classroomPhoneName, user.UserId)
                        : null));
            }
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Select a user for {classroomPhoneName}",
                ["USER ID", "DISPLAY NAME", "USER DN", "STATUS"],
                classroomUserRows));
        }
        if (context.Arguments is
            ["classroom-user", var classroomUserPhoneName, var classroomUserId])
        {
            var phone = await RequirePhoneAsync(
                cucm,
                classroomUserPhoneName,
                context.CancellationToken);
            var user = await RequireUserAsync(cucm, classroomUserId, context.CancellationToken);
            _ = await SelectUserDidForPhoneAsync(
                context,
                user,
                phone);
            var buildingPatterns = await RequireBuildingPatternsAsync(context);
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Select a room location for {classroomUserPhoneName}",
                ["LOCATION", "ROOM PARTITION", "TARGET DEVICE POOL"],
                buildingPatterns
                    .OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
                    .Select(pair => new ModuleTableRow(
                        pair.Key,
                        [
                            pair.Key,
                            pair.Value.RoutePartitionName,
                            pair.Value.DevicePoolName ?? "<not configured>",
                        ],
                        ClassroomWorkflowNavigation.SelectBuilding(
                            classroomUserPhoneName,
                            classroomUserId,
                            pair.Key)))
                    .ToArray()));
        }
        if (context.Arguments is
            [
                "classroom-room", var classroomRoomPhoneName, var classroomRoomUserId,
                var classroomBuildingCode,
            ])
        {
            var phone = await RequirePhoneAsync(
                cucm,
                classroomRoomPhoneName,
                context.CancellationToken);
            var user = await RequireUserAsync(cucm, classroomRoomUserId, context.CancellationToken);
            _ = await SelectUserDidForPhoneAsync(
                context,
                user,
                phone);
            _ = RequireBuildingPattern(
                await RequireBuildingPatternsAsync(context),
                classroomBuildingCode);
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Room number for location {classroomBuildingCode}",
                "Room number (3 digits)",
                ClassroomWorkflowNavigation.SelectScope(
                    classroomRoomPhoneName,
                    classroomRoomUserId,
                    classroomBuildingCode)));
        }
        if (context.Arguments is
            [
                "classroom-scope", var classroomScopePhoneName, var classroomScopeUserId,
                var classroomScopeBuildingCode, var classroomScopeRoomNumber,
            ])
        {
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Choose what to apply for {classroomScopePhoneName}",
                ["SCOPE", "DETAIL"],
                [
                    new ModuleTableRow(
                        "both",
                        ["Apply both", ClassroomApplyScopes.Describe(ClassroomApplyScope.Both)],
                        ClassroomWorkflowNavigation.ReviewRoom(
                            classroomScopePhoneName, classroomScopeUserId, classroomScopeBuildingCode,
                            classroomScopeRoomNumber, ClassroomApplyScope.Both)),
                    new ModuleTableRow(
                        "room",
                        [
                            "Room number only",
                            "Assign only the classroom room DN; leave the user line unchanged",
                        ],
                        ClassroomWorkflowNavigation.ReviewRoom(
                            classroomScopePhoneName, classroomScopeUserId, classroomScopeBuildingCode,
                            classroomScopeRoomNumber, ClassroomApplyScope.RoomOnly)),
                    new ModuleTableRow(
                        "user",
                        [
                            "User/DN only",
                            "Assign only the user's DN and owner; leave the room line unchanged",
                        ],
                        ClassroomWorkflowNavigation.ReviewRoom(
                            classroomScopePhoneName, classroomScopeUserId, classroomScopeBuildingCode,
                            classroomScopeRoomNumber, ClassroomApplyScope.UserOnly)),
                ]));
        }
        if (context.Arguments is
            [
                "classroom-device-css-choice", var cssChoicePhoneName, var cssChoiceUserId,
                var cssChoiceBuildingCode, var cssChoiceRoomNumber, var cssChoiceScopeToken, var cssChoiceName,
            ] && !string.IsNullOrWhiteSpace(cssChoiceName))
        {
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Use device calling search space '{cssChoiceName}' for {cssChoicePhoneName}",
                ["ACTION", "DETAIL"],
                [
                    new ModuleTableRow(
                        "save-building",
                        [
                            $"Save to building {cssChoiceBuildingCode} and continue",
                            "Every phone applied in this building will use this device CSS",
                        ],
                        ClassroomWorkflowNavigation.SaveDeviceCallingSearchSpace(
                            cssChoicePhoneName, cssChoiceUserId, cssChoiceBuildingCode, cssChoiceRoomNumber,
                            cssChoiceScopeToken, cssChoiceName)),
                    new ModuleTableRow(
                        "use-once",
                        ["Use once (do not save)", "Apply to this phone only; the building stays unconfigured"],
                        ClassroomWorkflowNavigation.ReviewWithDeviceCallingSearchSpace(
                            cssChoicePhoneName, cssChoiceUserId, cssChoiceBuildingCode, cssChoiceRoomNumber,
                            cssChoiceScopeToken, cssChoiceName)),
                ]));
        }
        if (context.Arguments is
            [
                "classroom-device-css-save", var cssSavePhoneName, var cssSaveUserId,
                var cssSaveBuildingCode, var cssSaveRoomNumber, var cssSaveScopeToken, var cssSaveName,
            ] && !string.IsNullOrWhiteSpace(cssSaveName))
        {
            await SaveBuildingDeviceCallingSearchSpaceAsync(context, cssSaveBuildingCode, cssSaveName);
            return ModuleCommandResult.Render(await CreateClassroomReviewResponseAsync(
                context, cucm, cssSavePhoneName, cssSaveUserId, cssSaveBuildingCode, cssSaveRoomNumber,
                cssSaveScopeToken, selectedDeviceCallingSearchSpace: null));
        }
        if (context.Arguments is
            [
                "classroom-review", var classroomReviewPhoneName, var classroomReviewUserId,
                var classroomReviewBuildingCode, var classroomReviewRoomNumber, var classroomReviewScopeToken,
                ..
            ] && context.Arguments.Count is 6 or 7)
        {
            return ModuleCommandResult.Render(await CreateClassroomReviewResponseAsync(
                context, cucm, classroomReviewPhoneName, classroomReviewUserId, classroomReviewBuildingCode,
                classroomReviewRoomNumber, classroomReviewScopeToken,
                context.Arguments.Count == 7 ? Normalize(context.Arguments[6]) : null));
        }
        if (context.Arguments is
            [
                "classroom-unmanaged-lines", var unmanagedPhoneName, var unmanagedUserIndexText,
                var unmanagedRoomIndexText,
            ] &&
            int.TryParse(unmanagedUserIndexText, out var unmanagedUserIndex) &&
            int.TryParse(unmanagedRoomIndexText, out var unmanagedRoomIndex))
        {
            var unmanagedPhone = await RequirePhoneAsync(cucm, unmanagedPhoneName, context.CancellationToken);
            var unmanagedLines = unmanagedPhone.Lines
                .Where(line => line.Index != unmanagedUserIndex && line.Index != unmanagedRoomIndex &&
                    !string.IsNullOrWhiteSpace(line.Pattern))
                .OrderBy(line => line.Index)
                .ToArray();
            if (unmanagedLines.Length == 0)
            {
                return ModuleCommandResult.Ok(
                    $"No unspecified lines were found on {unmanagedPhoneName} (only the classroom " +
                    "user/room slots are in use).");
            }
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Unspecified lines on {unmanagedPhoneName}",
                ["SLOT", "NUMBER", "PARTITION"],
                unmanagedLines
                    .Select(line => new ModuleTableRow(
                        line.Index.ToString(),
                        [line.Index.ToString(), Clean(line.Pattern), DisplayPartition(line.RoutePartitionName)]))
                    .Append(new ModuleTableRow(
                        "remove-all",
                        [
                            "Remove all listed above",
                            $"{unmanagedLines.Length} line(s)",
                            "Unassign from this phone (the DN itself is not deleted)",
                        ],
                        [
                            "phones", "classroom-unmanaged-lines-apply", unmanagedPhoneName,
                            string.Join(",", unmanagedLines.Select(line => line.Index)),
                        ]))
                    .ToArray(),
                SubmitMode: ModuleTableSubmitMode.Save));
        }
        if (context.Arguments is ["classroom-unmanaged-lines-apply", var unmanagedApplyPhoneName, var unmanagedIndexesRaw])
        {
            var didStore = new UserDidStore(context.DataDirectory);
            var removedCount = 0;
            foreach (var unmanagedIndexPart in unmanagedIndexesRaw.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                if (!int.TryParse(unmanagedIndexPart, out var index))
                {
                    continue;
                }
                await cucm.RemovePhoneLineAsync(unmanagedApplyPhoneName, index, context.CancellationToken);
                await didStore.ClearAssignmentAsync(unmanagedApplyPhoneName, index, context.CancellationToken);
                removedCount++;
            }
            return ModuleCommandResult.Ok(
                $"Removed {removedCount} unspecified line(s) from {unmanagedApplyPhoneName}.");
        }
        if (context.Arguments is
            [
                "classroom-apply", var classroomApplyPhoneName, var classroomApplyUserId,
                var classroomApplyBuildingCode, var classroomApplyRoomNumber, var classroomApplyScopeToken,
                var reviewedFingerprint, ..
            ] && context.Arguments.Count is 7 or 8)
        {
            // Direct (non-interactive) apply never prompts: CreateClassroomPhonePlanAsync fails with an
            // actionable error naming the building when no device CSS resolves.
            var plan = await CreateClassroomPhonePlanAsync(
                context,
                cucm,
                classroomApplyPhoneName,
                classroomApplyUserId,
                classroomApplyBuildingCode,
                classroomApplyRoomNumber,
                ClassroomApplyScopes.Parse(classroomApplyScopeToken),
                sharedRoom: classroomApplyScopeToken == "shared",
                selectedDeviceCallingSearchSpace:
                    context.Arguments.Count == 8 ? Normalize(context.Arguments[7]) : null);
            if (!plan.Fingerprint.Equals(reviewedFingerprint, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "The phone, user, room, or configured classroom policy changed after review. " +
                    "Open the classroom workflow again and review the refreshed plan before saving.");
            }
            var result = await ClassroomPhoneExecutor.ExecuteAsync(
                plan,
                new CucmClassroomPhoneWriter(
                    cucm,
                    new UserDidStore(context.DataDirectory)),
                context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Saved the reviewed classroom configuration. Applied {result.CompletedOperations.Count} " +
                "required operation(s); unchanged values were skipped.");
        }
        if (context.Arguments is
            ["remove-line-review", var phoneNameForRemoveReview, var removeReviewIndexText] &&
            int.TryParse(removeReviewIndexText, out var removeReviewIndex) && removeReviewIndex > 0)
        {
            var line = await RequireLineAsync(
                cucm, phoneNameForRemoveReview, removeReviewIndex, context.CancellationToken);
            if (string.IsNullOrWhiteSpace(line.Pattern))
            {
                throw new InvalidOperationException(
                    $"Line {removeReviewIndex} on {phoneNameForRemoveReview} has no directory number to remove.");
            }
            return ModuleCommandResult.Render(new ModuleTableResponse(
                "Review directory number removal",
                ["PHONE", "SLOT", "NUMBER", "PARTITION", "ACTION"],
                [
                    new ModuleTableRow(
                        "remove",
                        [
                            phoneNameForRemoveReview,
                            removeReviewIndex.ToString(),
                            line.Pattern,
                            DisplayPartition(line.RoutePartitionName),
                            "Remove from phone",
                        ],
                        ["phones", "remove-line", phoneNameForRemoveReview, removeReviewIndex.ToString()]),
                ],
                SubmitMode: ModuleTableSubmitMode.Save));
        }
        if (context.Arguments is ["remove-line", var phoneNameForRemove, var removeIndexText] &&
            int.TryParse(removeIndexText, out var removeIndex) && removeIndex > 0)
        {
            var line = await RequireLineAsync(
                cucm, phoneNameForRemove, removeIndex, context.CancellationToken);
            var removedPattern = line.Pattern;
            await cucm.RemovePhoneLineAsync(phoneNameForRemove, removeIndex, context.CancellationToken);
            var clearedLocalRecord = await new UserDidStore(context.DataDirectory).ClearAssignmentAsync(
                phoneNameForRemove,
                removeIndex,
                context.CancellationToken);
            var removeComposedDescription = await ComposeAndApplyPhoneDescriptionAsync(
                context, cucm, phoneNameForRemove, null, context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Removed directory number '{removedPattern}' from line {removeIndex} on {phoneNameForRemove}." +
                (clearedLocalRecord
                    ? " Cleared the matching local user DN inventory assignment."
                    : string.Empty) +
                $" Description: '{removeComposedDescription}'.");
        }
        if (context.Arguments is ["apply-template", var phoneNameForTemplateList, var templateListIndexText] &&
            int.TryParse(templateListIndexText, out var templateListIndex) && templateListIndex > 0)
        {
            _ = await RequirePhoneAsync(cucm, phoneNameForTemplateList, context.CancellationToken);
            var templates = await LoadLineTemplatesAsync(context);
            if (templates.Count == 0)
            {
                throw new InvalidOperationException(
                    "No line templates are defined. Create one via 'vt cucm templates add' before " +
                    "applying one.");
            }
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Apply template to line {templateListIndex} on {phoneNameForTemplateList}",
                ["TEMPLATE", "KIND", "ASSOCIATES OWNER"],
                templates
                    .OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
                    .Select(pair => new ModuleTableRow(
                        pair.Key,
                        [
                            pair.Key,
                            pair.Value.Kind == LineTemplateKind.Room ? "Room" : "User",
                            pair.Value.Kind == LineTemplateKind.Room
                                ? "No (room lines never associate an owner)"
                                : (pair.Value.AssociateEndUser ? "Yes" : "No"),
                        ],
                        [
                            "phones", "apply-template-context", phoneNameForTemplateList,
                            templateListIndex.ToString(), pair.Key,
                        ]))
                    .ToArray()));
        }
        if (context.Arguments is
            ["apply-template-context", var contextPhoneName, var contextIndexText, var contextTemplateName] &&
            int.TryParse(contextIndexText, out var contextIndex) && contextIndex > 0)
        {
            var phone = await RequirePhoneAsync(cucm, contextPhoneName, context.CancellationToken);
            var template = await RequireLineTemplateAsync(context, contextTemplateName);
            if (template.Kind == LineTemplateKind.Room)
            {
                var buildingPatterns = await RequireBuildingPatternsAsync(context);
                var resolvedBuilding = PhoneConfigurationChecks.FindBuildingCodeForPhoneButtonTemplate(
                    buildingPatterns, phone.PhoneTemplateName);
                if (resolvedBuilding is not null)
                {
                    return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                        $"Room number for building {resolvedBuilding} (from button template " +
                            $"'{phone.PhoneTemplateName}')",
                        "Room number (3 digits)",
                        [
                            "phones", "apply-template-room-review", contextPhoneName,
                            contextIndex.ToString(), contextTemplateName, resolvedBuilding,
                        ]));
                }
                return ModuleCommandResult.Render(new ModuleTableResponse(
                    $"Could not determine a building from button template " +
                        $"'{Clean(phone.PhoneTemplateName)}' — select one",
                    ["BUILDING", "PARTITION", "DEVICE POOLS"],
                    buildingPatterns
                        .OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
                        .Select(pair => new ModuleTableRow(
                            pair.Key,
                            [
                                pair.Key,
                                pair.Value.RoutePartitionName,
                                pair.Value.DevicePoolNames.Count == 0
                                    ? "<none>"
                                    : string.Join(", ", pair.Value.DevicePoolNames),
                            ],
                            [
                                "phones", "apply-template-room-number", contextPhoneName,
                                contextIndex.ToString(), contextTemplateName, pair.Key,
                            ]))
                        .ToArray()));
            }
            if (!string.IsNullOrWhiteSpace(template.Pattern))
            {
                if (!string.IsNullOrWhiteSpace(template.RoutePartitionName))
                {
                    return ModuleCommandResult.Render(await CreateLineTemplateOwnerOrReviewResponseAsync(
                        context, cucm, template, contextTemplateName, contextPhoneName, contextIndex,
                        template.Pattern, template.RoutePartitionName));
                }
                return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                    $"Route partition for {template.Pattern}",
                    "Route partition (leave blank for none)",
                    [
                        "phones", "apply-template-user-partition-review", contextPhoneName,
                        contextIndex.ToString(), contextTemplateName, template.Pattern,
                    ],
                    AllowEmpty: true));
            }
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Apply template '{contextTemplateName}' to line {contextIndex} on {contextPhoneName}",
                "Directory number pattern",
                ["phones", "apply-template-user-partition", contextPhoneName, contextIndex.ToString(),
                    contextTemplateName]));
        }
        if (context.Arguments is
            [
                "apply-template-room-number", var roomNumberPhoneName, var roomNumberIndexText,
                var roomNumberTemplateName, var roomNumberBuildingCode,
            ] &&
            int.TryParse(roomNumberIndexText, out var roomNumberTemplateIndex) && roomNumberTemplateIndex > 0)
        {
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Room number for building {roomNumberBuildingCode}",
                "Room number (3 digits)",
                [
                    "phones", "apply-template-room-review", roomNumberPhoneName,
                    roomNumberTemplateIndex.ToString(), roomNumberTemplateName, roomNumberBuildingCode,
                ]));
        }
        if (context.Arguments is
            [
                "apply-template-room-review", var roomReviewTemplatePhoneName, var roomReviewTemplateIndexText,
                var roomReviewTemplateName, var roomReviewTemplateBuildingCode, var roomReviewTemplateNumber,
            ] &&
            int.TryParse(roomReviewTemplateIndexText, out var roomReviewTemplateIndex) &&
            roomReviewTemplateIndex > 0)
        {
            if (!PhoneConfigurationChecks.IsRoomNumber(roomReviewTemplateNumber))
            {
                throw new InvalidOperationException(
                    $"'{roomReviewTemplateNumber}' is not a valid three-digit room number.");
            }
            var phone = await RequirePhoneAsync(cucm, roomReviewTemplatePhoneName, context.CancellationToken);
            var template = await RequireLineTemplateAsync(context, roomReviewTemplateName);
            var buildingPatterns = await RequireBuildingPatternsAsync(context);
            var buildingPattern = RequireBuildingPattern(buildingPatterns, roomReviewTemplateBuildingCode);
            return ModuleCommandResult.Render(await CreateLineTemplateReviewResponseAsync(
                context,
                cucm,
                template,
                roomReviewTemplateName,
                phone,
                roomReviewTemplatePhoneName,
                roomReviewTemplateIndex,
                roomReviewTemplateNumber,
                buildingPattern.RoutePartitionName,
                ownerUserId: null,
                room: roomReviewTemplateNumber,
                building: roomReviewTemplateBuildingCode));
        }
        if (context.Arguments is
            [
                "apply-template-user-partition", var userPartitionPhoneName, var userPartitionIndexText,
                var userPartitionTemplateName, var userPartitionPattern,
            ] &&
            int.TryParse(userPartitionIndexText, out var userPartitionIndex) && userPartitionIndex > 0 &&
            !string.IsNullOrWhiteSpace(userPartitionPattern))
        {
            var template = await RequireLineTemplateAsync(context, userPartitionTemplateName);
            if (!string.IsNullOrWhiteSpace(template.RoutePartitionName))
            {
                return ModuleCommandResult.Render(await CreateLineTemplateOwnerOrReviewResponseAsync(
                    context,
                    cucm,
                    template,
                    userPartitionTemplateName,
                    userPartitionPhoneName,
                    userPartitionIndex,
                    userPartitionPattern,
                    template.RoutePartitionName));
            }
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Route partition for {userPartitionPattern}",
                "Route partition (leave blank for none)",
                [
                    "phones", "apply-template-user-partition-review", userPartitionPhoneName,
                    userPartitionIndex.ToString(), userPartitionTemplateName, userPartitionPattern,
                ],
                AllowEmpty: true));
        }
        if (context.Arguments is
            [
                "apply-template-user-partition-review", var userPartitionReviewPhoneName,
                var userPartitionReviewIndexText, var userPartitionReviewTemplateName,
                var userPartitionReviewPattern, var userPartitionReviewPartitionRaw,
            ] &&
            int.TryParse(userPartitionReviewIndexText, out var userPartitionReviewIndex) &&
            userPartitionReviewIndex > 0)
        {
            var template = await RequireLineTemplateAsync(context, userPartitionReviewTemplateName);
            return ModuleCommandResult.Render(await CreateLineTemplateOwnerOrReviewResponseAsync(
                context,
                cucm,
                template,
                userPartitionReviewTemplateName,
                userPartitionReviewPhoneName,
                userPartitionReviewIndex,
                userPartitionReviewPattern,
                Normalize(userPartitionReviewPartitionRaw)));
        }
        if (context.Arguments is
            [
                "apply-template-user-owner-review", var userOwnerReviewPhoneName, var userOwnerReviewIndexText,
                var userOwnerReviewTemplateName, var userOwnerReviewPattern, var userOwnerReviewPartitionRaw,
                var userOwnerReviewOwnerRaw,
            ] &&
            int.TryParse(userOwnerReviewIndexText, out var userOwnerReviewIndex) && userOwnerReviewIndex > 0)
        {
            var phone = await RequirePhoneAsync(cucm, userOwnerReviewPhoneName, context.CancellationToken);
            var template = await RequireLineTemplateAsync(context, userOwnerReviewTemplateName);
            return ModuleCommandResult.Render(await CreateLineTemplateReviewResponseAsync(
                context,
                cucm,
                template,
                userOwnerReviewTemplateName,
                phone,
                userOwnerReviewPhoneName,
                userOwnerReviewIndex,
                userOwnerReviewPattern,
                Normalize(userOwnerReviewPartitionRaw),
                ownerUserId: Normalize(userOwnerReviewOwnerRaw),
                room: null,
                building: null));
        }
        if (context.Arguments is
            [
                "apply-template-apply", var applyPhoneName, var applyIndexText, var applyPattern,
                var applyPartitionRaw, var applyAlertingNameRaw, var applyDisplayRaw, var applyLabelRaw,
                var applyExternalMaskRaw, var applyVoiceMailProfileRaw, var applyOwnerUserIdRaw,
            ] &&
            int.TryParse(applyIndexText, out var applyIndex) && applyIndex > 0)
        {
            var phone = await RequirePhoneAsync(cucm, applyPhoneName, context.CancellationToken);
            var applyPartition = Normalize(applyPartitionRaw);
            var applyAlertingName = Normalize(applyAlertingNameRaw);
            var applyDisplay = Normalize(applyDisplayRaw);
            var applyLabel = Normalize(applyLabelRaw);
            var applyExternalMask = Normalize(applyExternalMaskRaw);
            var applyVoiceMailProfile = Normalize(applyVoiceMailProfileRaw);
            var applyOwnerUserId = Normalize(applyOwnerUserIdRaw);

            var existing = await cucm.GetDirectoryNumberAsync(
                applyPattern, applyPartition, context.CancellationToken);
            if (existing is not null &&
                !string.Equals(
                    Normalize(existing.RoutePartitionName),
                    applyPartition,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"DN '{applyPattern}' already exists in partition " +
                    $"'{DisplayPartition(existing.RoutePartitionName)}', not the expected " +
                    $"'{DisplayPartition(applyPartition)}'. Resolve the conflict in CUCM before applying " +
                    "this template.");
            }
            if (existing is null)
            {
                await cucm.AddDirectoryNumberAsync(
                    new CucmDirectoryNumberCreateRequest(
                        applyPattern,
                        applyPartition,
                        applyAlertingName ?? applyLabel ?? $"{applyPattern} ({DisplayPartition(applyPartition)})",
                        VoiceMailProfileName: applyVoiceMailProfile),
                    context.CancellationToken);
            }

            var lineExistedBeforeApply = phone.Lines.Any(line => line.Index == applyIndex);
            try
            {
                await cucm.AssignPhoneLineDirectoryNumberAsync(
                    applyPhoneName, applyIndex, applyPattern, applyPartition, context.CancellationToken);
            }
            catch (Exception assignException) when (!lineExistedBeforeApply)
            {
                throw new InvalidOperationException(
                    $"Could not add a new line at index {applyIndex} on '{applyPhoneName}'. This " +
                    $"phone's button template ('{Clean(phone.PhoneTemplateName)}') may not define a " +
                    "Line-type button at that position. Change the phone's button template via " +
                    $"'phones edit' to one with more line positions, then retry. CUCM error: " +
                    $"{assignException.Message}",
                    assignException);
            }
            if (applyAlertingName is not null || applyVoiceMailProfile is not null)
            {
                await cucm.UpdateDirectoryNumberAsync(
                    new CucmDirectoryNumberUpdateRequest(
                        applyPattern,
                        applyPartition,
                        AlertingName: applyAlertingName,
                        VoiceMailProfileName: applyVoiceMailProfile),
                    context.CancellationToken);
            }
            if (applyDisplay is not null)
            {
                await cucm.UpdatePhoneLineDisplayAsync(
                    applyPhoneName, applyIndex, applyDisplay, applyDisplay, context.CancellationToken);
            }
            if (applyLabel is not null)
            {
                await cucm.UpdatePhoneLineLabelAsync(
                    applyPhoneName, applyIndex, applyLabel, context.CancellationToken);
            }
            if (applyExternalMask is not null)
            {
                await cucm.UpdatePhoneLineExternalMaskAsync(
                    applyPhoneName, applyIndex, applyExternalMask, context.CancellationToken);
            }
            if (applyOwnerUserId is not null)
            {
                await cucm.UpdatePhoneAsync(
                    applyPhoneName, null, null, applyOwnerUserId, context.CancellationToken);
                if (!string.IsNullOrWhiteSpace(phone.OwnerUserName) &&
                    !phone.OwnerUserName.Equals(applyOwnerUserId, StringComparison.OrdinalIgnoreCase))
                {
                    await RemovePhoneFromPreviousOwnerAsync(
                        cucm, phone.OwnerUserName, applyPhoneName, context.CancellationToken);
                }
            }
            var applyComposedDescription = await ComposeAndApplyPhoneDescriptionAsync(
                context, cucm, applyPhoneName, null, context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Applied template to line {applyIndex} on {applyPhoneName}: DN '{applyPattern}' " +
                $"({DisplayPartition(applyPartition)})" +
                (existing is null ? " (created in CUCM)" : string.Empty) +
                (applyOwnerUserId is null ? string.Empty : $", owner '{applyOwnerUserId}'") +
                $". Description: '{applyComposedDescription}'.");
        }
        if (context.Arguments is ["label", var phoneNameForPrompt, var labelIndexText] &&
            int.TryParse(labelIndexText, out var labelIndex) && labelIndex > 0)
        {
            var line = await RequireLineAsync(
                cucm,
                phoneNameForPrompt,
                labelIndex,
                context.CancellationToken);
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Set label for {line.Pattern ?? $"line {labelIndex}"}",
                "Label",
                ["phones", "set-label", phoneNameForPrompt, labelIndex.ToString()],
                line.Label,
                AllowEmpty: true));
        }
        if (context.Arguments is ["set-label", var phoneNameToUpdate, var updateIndexText, var newLabel] &&
            int.TryParse(updateIndexText, out var updateIndex) && updateIndex > 0)
        {
            await cucm.UpdatePhoneLineLabelAsync(
                phoneNameToUpdate,
                updateIndex,
                newLabel,
                context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Updated line {updateIndex} on {phoneNameToUpdate} with label '{newLabel}'.");
        }
        if (context.Arguments is ["caller-id", var phoneNameForCallerIdPrompt, var callerIdIndexText] &&
            int.TryParse(callerIdIndexText, out var callerIdIndex) && callerIdIndex > 0)
        {
            var line = await RequireLineAsync(
                cucm,
                phoneNameForCallerIdPrompt,
                callerIdIndex,
                context.CancellationToken);
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Set caller ID for {line.Pattern ?? $"line {callerIdIndex}"}",
                "Caller ID (displayed on outbound calls)",
                ["phones", "set-caller-id", phoneNameForCallerIdPrompt, callerIdIndex.ToString()],
                line.Display,
                AllowEmpty: true));
        }
        if (context.Arguments is
            ["set-caller-id", var phoneNameForCallerIdUpdate, var callerIdUpdateIndexText, var newCallerId] &&
            int.TryParse(callerIdUpdateIndexText, out var callerIdUpdateIndex) && callerIdUpdateIndex > 0)
        {
            await cucm.UpdatePhoneLineDisplayAsync(
                phoneNameForCallerIdUpdate,
                callerIdUpdateIndex,
                newCallerId,
                newCallerId,
                context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Updated line {callerIdUpdateIndex} on {phoneNameForCallerIdUpdate} with caller ID " +
                $"'{newCallerId}'.");
        }
        if (context.Arguments is
            ["alerting-name", var phoneNameForAlertingPrompt, var alertingIndexText] &&
            int.TryParse(alertingIndexText, out var alertingIndex) && alertingIndex > 0)
        {
            var line = await RequireLineAsync(
                cucm, phoneNameForAlertingPrompt, alertingIndex, context.CancellationToken);
            var dn = await cucm.GetDirectoryNumberAsync(
                line.Pattern!, line.RoutePartitionName, context.CancellationToken);
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Set alerting name for {line.Pattern ?? $"line {alertingIndex}"}",
                "Alerting name (shown on the called party's phone)",
                ["phones", "set-alerting-name", phoneNameForAlertingPrompt, alertingIndex.ToString()],
                dn?.AlertingName,
                AllowEmpty: true));
        }
        if (context.Arguments is
            ["set-alerting-name", var phoneNameForAlertingUpdate, var alertingUpdateIndexText,
                var newAlertingName] &&
            int.TryParse(alertingUpdateIndexText, out var alertingUpdateIndex) && alertingUpdateIndex > 0)
        {
            var line = await RequireLineAsync(
                cucm, phoneNameForAlertingUpdate, alertingUpdateIndex, context.CancellationToken);
            await cucm.UpdateDirectoryNumberAsync(
                new CucmDirectoryNumberUpdateRequest(
                    line.Pattern!,
                    line.RoutePartitionName,
                    AlertingName: newAlertingName),
                context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Updated {line.Pattern} with alerting name '{newAlertingName}'.");
        }
        if (context.Arguments is
            ["external-mask", var phoneNameForMaskPrompt, var maskIndexText] &&
            int.TryParse(maskIndexText, out var maskIndex) && maskIndex > 0)
        {
            var line = await RequireLineAsync(
                cucm, phoneNameForMaskPrompt, maskIndex, context.CancellationToken);
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Set external phone number mask for {line.Pattern ?? $"line {maskIndex}"}",
                "External phone number mask (e.g. 555XXXX)",
                ["phones", "set-external-mask", phoneNameForMaskPrompt, maskIndex.ToString()],
                line.ExternalPhoneNumberMask,
                AllowEmpty: true));
        }
        if (context.Arguments is
            ["set-external-mask", var phoneNameForMaskUpdate, var maskUpdateIndexText, var newMask] &&
            int.TryParse(maskUpdateIndexText, out var maskUpdateIndex) && maskUpdateIndex > 0)
        {
            await cucm.UpdatePhoneLineExternalMaskAsync(
                phoneNameForMaskUpdate,
                maskUpdateIndex,
                newMask,
                context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Updated line {maskUpdateIndex} on {phoneNameForMaskUpdate} with external phone " +
                $"number mask '{newMask}'.");
        }
        if (context.Arguments is
            ["dn-owner", var phoneNameForOwnerPrompt, var ownerIndexText] &&
            int.TryParse(ownerIndexText, out var ownerIndex) && ownerIndex > 0)
        {
            var phone = await RequirePhoneAsync(cucm, phoneNameForOwnerPrompt, context.CancellationToken);
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Set owner for line {ownerIndex} on {phoneNameForOwnerPrompt}",
                "Owner user ID (leave blank to clear... " +
                    "note: CUCM currently leaves an existing owner unchanged if left blank)",
                ["phones", "dn-owner-review", phoneNameForOwnerPrompt, ownerIndex.ToString()],
                phone.OwnerUserName,
                AllowEmpty: true));
        }
        if (context.Arguments is
            ["dn-owner-review", var phoneNameForOwnerReview, var ownerReviewIndexText, var ownerReviewUserId] &&
            int.TryParse(ownerReviewIndexText, out var ownerReviewIndex) && ownerReviewIndex > 0)
        {
            var phone = await RequirePhoneAsync(cucm, phoneNameForOwnerReview, context.CancellationToken);
            var newOwnerId = Normalize(ownerReviewUserId);
            if (newOwnerId is not null)
            {
                // Validate early so a typo doesn't silently no-op the phone update below.
                await RequireUserAsync(cucm, newOwnerId, context.CancellationToken);
            }
            return ModuleCommandResult.Render(new ModuleTableResponse(
                "Review owner change",
                ["PHONE", "LINE", "CURRENT OWNER", "NEW OWNER", "ACTION"],
                [
                    new ModuleTableRow(
                        "submit",
                        [
                            phoneNameForOwnerReview,
                            ownerReviewIndex.ToString(),
                            Clean(phone.OwnerUserName),
                            newOwnerId ?? "<none>",
                            newOwnerId is null
                                ? "Leave unchanged (CUCM cannot clear an owner via this API)"
                                : OwnerActionLabel(phone.OwnerUserName, newOwnerId),
                        ],
                        [
                            "phones", "set-dn-owner", phoneNameForOwnerReview, ownerReviewIndex.ToString(),
                            ownerReviewUserId,
                        ]),
                ],
                SubmitMode: ModuleTableSubmitMode.Save));
        }
        if (context.Arguments is
            ["set-dn-owner", var phoneNameForOwnerUpdate, var ownerUpdateIndexText, var ownerUpdateUserIdRaw] &&
            int.TryParse(ownerUpdateIndexText, out var ownerUpdateIndex) && ownerUpdateIndex > 0)
        {
            var phone = await RequirePhoneAsync(cucm, phoneNameForOwnerUpdate, context.CancellationToken);
            var newOwnerId = Normalize(ownerUpdateUserIdRaw);
            if (newOwnerId is not null)
            {
                await cucm.UpdatePhoneAsync(
                    phoneNameForOwnerUpdate, null, null, newOwnerId, context.CancellationToken);
                if (!string.IsNullOrWhiteSpace(phone.OwnerUserName) &&
                    !phone.OwnerUserName.Equals(newOwnerId, StringComparison.OrdinalIgnoreCase))
                {
                    await RemovePhoneFromPreviousOwnerAsync(
                        cucm, phone.OwnerUserName, phoneNameForOwnerUpdate, context.CancellationToken);
                }
            }
            var ownerComposedDescription = await ComposeAndApplyPhoneDescriptionAsync(
                context, cucm, phoneNameForOwnerUpdate, null, context.CancellationToken);
            return ModuleCommandResult.Ok(
                (newOwnerId is null
                    ? $"Left the owner of {phoneNameForOwnerUpdate} unchanged."
                    : $"Set the owner of {phoneNameForOwnerUpdate} to '{newOwnerId}'.") +
                $" Description: '{ownerComposedDescription}'.");
        }
        if (context.Arguments is ["add"])
        {
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                "Add CUCM Phone", 
                "MAC address", 
                ["phones", "add-mac"])); 
        }
        if (context.Arguments is ["add-mac", var macRaw] && MACAddress.TryParse(macRaw, out var mac))
        {
            var macPhoneName = $"SEP{mac!.Value}";
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Add phone {macPhoneName}",
                "Description",
                ["phones", "add-product", macPhoneName],
                AllowEmpty: true));
        }
        if (context.Arguments is ["add-description", var addName] &&
            !string.IsNullOrWhiteSpace(addName))
        {
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Add phone {addName}",
                "Description",
                ["phones", "add-product", addName],
                AllowEmpty: true));
        }
        if (context.Arguments is ["add-product", var productPhoneName, var productDescription])
        {
            // See the same note in ProvisionAsync's 'new-product' handler: no AXL fetcher exists
            // for phone models, so this stays free text.
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Add phone {productPhoneName}",
                "Product (e.g. \"Cisco 8841\")",
                ["phones", "add-device-pool", productPhoneName, productDescription]));
        }
        if (context.Arguments is
            ["add-device-pool", var devicePoolPhoneName, var devicePoolDescription, var devicePoolProduct] &&
            !string.IsNullOrWhiteSpace(devicePoolProduct))
        {
            return ModuleCommandResult.Render(await CreatePhoneNamedSelectorResponseAsync(
                context,
                cucm,
                "Select device pool",
                "add-template",
                new PhoneWizardState(
                    devicePoolPhoneName,
                    Normalize(devicePoolDescription),
                    devicePoolProduct),
                "device-pool",
                allowNone: false));
        }
        if (TryParsePhoneWizardState(context.Arguments, "add-template", out var templateState))
        {
            return ModuleCommandResult.Render(await CreatePhoneNamedSelectorResponseAsync(
                context,
                cucm,
                "Select phone button template",
                "add-security-profile",
                templateState,
                "phone-template",
                allowNone: true));
        }
        if (TryParsePhoneWizardState(
            context.Arguments,
            "add-security-profile",
            out var securityProfileState))
        {
            return ModuleCommandResult.Render(await CreatePhoneNamedSelectorResponseAsync(
                context,
                cucm,
                "Select security profile",
                "add-owner",
                securityProfileState,
                "security-profile",
                allowNone: true));
        }
        if (TryParsePhoneWizardState(context.Arguments, "add-owner", out var ownerState))
        {
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Add phone {ownerState.Name}",
                "Owner user ID",
                PhoneWizardArguments("add-review-value", ownerState),
                AllowEmpty: true));
        }
        if (TryParsePhoneWizardStateWithValue(
            context.Arguments,
            "add-review-value",
            out var reviewValueState,
            out var ownerValue))
        {
            return ModuleCommandResult.Render(CreatePhoneReviewResponse(
                reviewValueState with { OwnerUserName = Normalize(ownerValue) }));
        }
        if (TryParsePhoneWizardState(context.Arguments, "add-create", out var createState))
        {
            var uuid = await cucm.AddPhoneAsync(
                createState.ToCreateRequest(),
                context.CancellationToken);
            string addDeviceCssNote;
            try
            {
                addDeviceCssNote = await ApplyDeviceCallingSearchSpaceForDevicePoolAsync(
                    context, cucm, createState.Name, createState.ToCreateRequest().DevicePoolName);
            }
            catch (Exception cssException) when (cssException is not OperationCanceledException)
            {
                addDeviceCssNote = $" WARNING: could not set the device calling search space: {cssException.Message}";
            }
            var addComposedDescription = await ComposeAndApplyPhoneDescriptionAsync(
                context, cucm, createState.Name, createState.Description, context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Created phone '{createState.Name}'" +
                (string.IsNullOrWhiteSpace(uuid) ? "." : $" ({uuid}).") +
                $" Description: '{addComposedDescription}'." +
                addDeviceCssNote +
                $" Use 'phones select {createState.Name}' -> Numbers to assign its lines/DNs.");
        }
        if (context.Arguments is ["edit", var editPhoneName])
        {
            var phone = await RequirePhoneAsync(cucm, editPhoneName, context.CancellationToken);
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Edit phone {editPhoneName}",
                "Description (fallback name/text; used verbatim when compliance can't be evaluated, " +
                    "or in place of the owner's name when no owner is assigned)",
                ["phones", "edit-device-pool", editPhoneName],
                PhoneConfigurationChecks.ExtractRawDescription(phone.Description),
                AllowEmpty: true));
        }
        if (context.Arguments is
            ["edit-device-pool", var devicePoolEditPhoneName, var editDescriptionRaw])
        {
            var editDescription = Normalize(editDescriptionRaw);
            var rows = new List<ModuleTableRow>
            {
                new(
                    "keep",
                    ["<Keep current>", string.Empty],
                    [
                        "phones", "edit-owner", devicePoolEditPhoneName,
                        editDescription ?? string.Empty, string.Empty,
                    ]),
            };
            await foreach (var pool in cucm.ListDevicePoolsAsync(
                cancellationToken: context.CancellationToken))
            {
                if (string.IsNullOrWhiteSpace(pool.Name))
                {
                    continue;
                }
                rows.Add(new ModuleTableRow(
                    pool.Uuid ?? $"device-pool:{pool.Name}",
                    [Clean(pool.Name), Clean(pool.Description)],
                    [
                        "phones", "edit-owner", devicePoolEditPhoneName,
                        editDescription ?? string.Empty, pool.Name,
                    ]));
            }
            return ModuleCommandResult.Render(new ModuleTableResponse(
                "Select device pool",
                ["NAME", "DESCRIPTION"],
                rows,
                SubmitMode: ModuleTableSubmitMode.Save));
        }
        if (context.Arguments is
            ["edit-owner", var ownerEditPhoneName, var ownerEditDescriptionRaw, var ownerEditDevicePoolRaw])
        {
            var phone = await RequirePhoneAsync(
                cucm,
                ownerEditPhoneName,
                context.CancellationToken);
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Edit phone {ownerEditPhoneName}",
                "Owner user ID",
                [
                    "phones", "edit-template", ownerEditPhoneName,
                    ownerEditDescriptionRaw, ownerEditDevicePoolRaw,
                ],
                phone.OwnerUserName,
                AllowEmpty: true));
        }
        if (context.Arguments is
            [
                "edit-template", var templateEditPhoneName, var templateEditDescriptionRaw,
                var templateEditDevicePoolRaw, var templateEditOwnerRaw,
            ])
        {
            var rows = new List<ModuleTableRow>
            {
                new(
                    "keep",
                    ["<Keep current>", string.Empty],
                    [
                        "phones", "edit-review", templateEditPhoneName,
                        templateEditDescriptionRaw, templateEditDevicePoolRaw, templateEditOwnerRaw,
                        string.Empty,
                    ]),
            };
            await foreach (var template in cucm.ListPhoneButtonTemplatesAsync(
                cancellationToken: context.CancellationToken))
            {
                if (string.IsNullOrWhiteSpace(template.Name))
                {
                    continue;
                }
                rows.Add(new ModuleTableRow(
                    template.Uuid ?? $"phone-button-template:{template.Name}",
                    [Clean(template.Name), Clean(template.Description)],
                    [
                        "phones", "edit-review", templateEditPhoneName,
                        templateEditDescriptionRaw, templateEditDevicePoolRaw, templateEditOwnerRaw,
                        template.Name,
                    ]));
            }
            return ModuleCommandResult.Render(new ModuleTableResponse(
                "Select phone button template",
                ["NAME", "DESCRIPTION"],
                rows,
                SubmitMode: ModuleTableSubmitMode.Save));
        }
        if (context.Arguments is
            [
                "edit-review", var reviewPhoneName, var reviewDescriptionRaw, var reviewDevicePoolRaw,
                var reviewOwnerRaw, var reviewTemplateRaw,
            ])
        {
            // Empty values mean "leave unchanged" (UpdatePhoneAsync omits null fields), so
            // reviewing an intentional blank-out isn't distinguishable from "no change" here.
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Review changes to {reviewPhoneName}",
                ["PHONE", "DESCRIPTION", "DEVICE POOL", "OWNER", "BUTTON TEMPLATE"],
                [
                    new ModuleTableRow(
                        "submit",
                        [
                            reviewPhoneName,
                            string.IsNullOrWhiteSpace(reviewDescriptionRaw)
                                ? "<Unchanged>"
                                : Clean(reviewDescriptionRaw),
                            string.IsNullOrWhiteSpace(reviewDevicePoolRaw)
                                ? "<Unchanged>"
                                : Clean(reviewDevicePoolRaw),
                            string.IsNullOrWhiteSpace(reviewOwnerRaw)
                                ? "<Unchanged>"
                                : Clean(reviewOwnerRaw),
                            string.IsNullOrWhiteSpace(reviewTemplateRaw)
                                ? "<Unchanged>"
                                : Clean(reviewTemplateRaw),
                        ],
                        [
                            "phones", "edit-update", reviewPhoneName,
                            reviewDescriptionRaw, reviewDevicePoolRaw, reviewOwnerRaw, reviewTemplateRaw,
                        ]),
                ],
                SubmitMode: ModuleTableSubmitMode.Save));
        }
        if (context.Arguments is
            [
                "edit-update", var updatePhoneName, var updateDescriptionRaw, var updateDevicePoolRaw,
                var updateOwnerRaw, var updateTemplateRaw,
            ])
        {
            // Description is intentionally omitted here: it's recomposed and saved below by
            // ComposeAndApplyPhoneDescriptionAsync, after the device pool/owner/template changes
            // above have already landed in CUCM (so compliance evaluates against the new values).
            await cucm.UpdatePhoneAsync(
                updatePhoneName,
                null,
                Normalize(updateDevicePoolRaw),
                Normalize(updateOwnerRaw),
                context.CancellationToken,
                Normalize(updateTemplateRaw));
            // A device pool change moves the phone to another building, so re-resolve its device CSS.
            var updateDeviceCssNote = Normalize(updateDevicePoolRaw) is { } updatedDevicePool
                ? await ApplyDeviceCallingSearchSpaceForDevicePoolAsync(
                    context, cucm, updatePhoneName, updatedDevicePool)
                : string.Empty;
            var updateComposedDescription = await ComposeAndApplyPhoneDescriptionAsync(
                context, cucm, updatePhoneName, Normalize(updateDescriptionRaw), context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Updated phone '{updatePhoneName}'. Description: '{updateComposedDescription}'." +
                updateDeviceCssNote);
        }

        return ModuleCommandResult.Fail(
            "Usage: vt cucm phones list [--max <count>] [--page-size <count>]\n" +
            "       vt cucm phones add\n" +
            "       vt cucm phones check <phone> [basic-room|classroom|room-routing]",
            exitCode: 2);
    }
    catch (Exception exception) when (IsExpected(exception))
    {
        return ModuleCommandResult.Fail(exception.Message);
    }
}

static async Task<ModuleResponse> CreateAvailableUserDidsResponseAsync(
    ModuleContext context,
    CucmService cucm,
    string phoneName,
    int lineIndex,
    string? note = null)
{
    var available = await LoadAvailableUserDidsAsync(context, cucm);
    var rows = available.Select(did => new ModuleTableRow(
        $"{did.Pattern}:{did.RoutePartitionName}",
        [
            did.Pattern,
            DisplayPartition(did.RoutePartitionName),
            Clean(did.Description),
            string.IsNullOrWhiteSpace(did.RoutePartitionName)
                ? "Resolve from CUCM"
                : "Ready",
        ],
        [
            "phones", "did-review", phoneName, lineIndex.ToString(),
            did.Pattern, did.RoutePartitionName ?? string.Empty,
        ])).ToList();
    if (note is not null)
    {
        rows.Insert(0, new ModuleTableRow("note", [string.Empty, string.Empty, note, string.Empty]));
    }
    return new ModuleTableResponse(
        $"Available user DNs for line {lineIndex} on {phoneName}",
        ["DID", "PARTITION", "DESCRIPTION", "STATUS"],
        rows);
}

// Live-reconciles against CUCM's configured DID scan partition(s) when 'user-did-scan-partitions'
// is set, so a DID already in use or reserved by function is never offered; otherwise falls back
// to the local inventory's recorded assignments only.
static async Task<IReadOnlyList<UserDid>> LoadAvailableUserDidsAsync(
    ModuleContext context,
    CucmService cucm)
{
    var dids = await new UserDidStore(context.DataDirectory).LoadAsync(context.CancellationToken);
    var scanPartitions = (await LoadModuleDefaultsAsync(context)).ScanPartitions;
    if (scanPartitions.Count == 0)
    {
        return dids.Where(did => did.Assignment is null).ToArray();
    }
    var reconciliation = await UserDidReconciler.ResolveFromCucmAsync(
        cucm, dids, scanPartitions, context.CancellationToken);
    return reconciliation.Available.ToArray();
}

static string DisplayLiveStatus(UserDidLiveStatus status) => status switch
{
    UserDidLiveStatus.Available => "AVAILABLE",
    UserDidLiveStatus.Reserved => "RESERVED",
    UserDidLiveStatus.Anomaly => "ANOMALY",
    _ => status.ToString().ToUpperInvariant(),
};

static async ValueTask<ModuleCommandOutcome> UserDidsAsync(ModuleContext context)
{
    try
    {
        var store = new UserDidStore(context.DataDirectory);
        var reservedStore = new ReservedExtensionStore(context.DataDirectory);
        var userDidDefaults = await LoadModuleDefaultsAsync(context);
        var scanPartitions = userDidDefaults.ScanPartitions;
        if (context.Arguments.Count == 0)
        {
            return ModuleCommandResult.Render(new ModuleTableResponse(
                "User DN inventory",
                ["ACTION", "DETAIL"],
                [
                    new ModuleTableRow(
                        "list",
                        ["List", "Browse the tracked inventory reconciled against live CUCM usage"],
                        ["dids", "list"]),
                    new ModuleTableRow(
                        "available",
                        ["Available", "List tracked DNs not currently used anywhere in CUCM"],
                        ["dids", "available"]),
                    new ModuleTableRow(
                        "add",
                        ["Add", "Import comma-separated four-digit DNs or a numeric start..end range"],
                        ["dids", "add"]),
                    new ModuleTableRow(
                        "replace",
                        ["Replace", "Replace the unassigned inventory after Save confirmation"],
                        ["dids", "replace"]),
                    new ModuleTableRow(
                        "reserve",
                        [
                            "Reserve current anomalies",
                            "Acknowledge numbers found in CUCM's scanned partition(s) that aren't " +
                                "tracked DIDs, so they stop being reported",
                        ],
                        ["dids", "reserve"]),
                    new ModuleTableRow(
                        "reserved",
                        ["Reserved", "Browse acknowledged non-DID numbers"],
                        ["dids", "reserved"]),
                    new ModuleTableRow(
                        "clear",
                        [
                            "Clear stale assignment",
                            "Free a DID stuck with a stale local phone/user assignment",
                        ],
                        ["dids", "clear-prompt"]),
                ]));
        }
        if (context.Arguments is ["list"])
        {
            var dids = await store.LoadAsync(context.CancellationToken);
            if (scanPartitions.Count == 0)
            {
                return ModuleCommandResult.Render(new ModuleTableResponse(
                    "Local user DN inventory (configure 'user-did-scan-partitions' to reconcile " +
                        "against live CUCM usage)",
                    ["DID", "PARTITION", "STATUS", "USER", "PHONE", "SLOT"],
                    dids.Select(did => new ModuleTableRow(
                        $"{did.Pattern}:{did.RoutePartitionName}",
                        [
                            did.Pattern,
                            DisplayPartition(
                                did.Assignment?.RoutePartitionName ?? did.RoutePartitionName),
                            did.Assignment is null ? "AVAILABLE" : "ASSIGNED",
                            Clean(did.Assignment?.UserId),
                            Clean(did.Assignment?.PhoneName),
                            did.Assignment?.LineIndex.ToString() ?? string.Empty,
                        ],
                        ["dids", "detail", did.Pattern, did.RoutePartitionName ?? string.Empty]))
                        .ToArray(),
                    Selectable: true));
            }

            using var cucm = await CreateCucmAsync(context);
            var reservedExtensions = await reservedStore.LoadAsync(context.CancellationToken);
            var reconciliation = await UserDidReconciler.ResolveFromCucmAsync(
                cucm, dids, scanPartitions, context.CancellationToken, reservedExtensions);
            var rows = reconciliation.Tracked
                .Select(entry => new ModuleTableRow(
                    $"{entry.Did.Pattern}:{entry.Did.RoutePartitionName}",
                    [
                        entry.Did.Pattern,
                        DisplayPartition(entry.Did.RoutePartitionName),
                        DisplayLiveStatus(entry.Status),
                        entry.Reason,
                    ],
                    ["dids", "detail", entry.Did.Pattern, entry.Did.RoutePartitionName ?? string.Empty]))
                .Concat(reconciliation.Untracked.Select(anomaly => new ModuleTableRow(
                    $"untracked:{anomaly.Pattern}:{anomaly.RoutePartitionName}",
                    [
                        anomaly.Pattern,
                        DisplayPartition(anomaly.RoutePartitionName),
                        DisplayLiveStatus(UserDidLiveStatus.Anomaly),
                        anomaly.Reason,
                    ],
                    ["dids", "reserve-one-review", anomaly.Pattern, anomaly.RoutePartitionName])))
                .ToArray();
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Local user DN inventory, reconciled against CUCM partition(s) " +
                    $"{string.Join(", ", scanPartitions)}",
                ["DID", "PARTITION", "STATUS", "REASON"],
                rows,
                Selectable: true));
        }
        if (context.Arguments is ["available"])
        {
            using var cucm = await CreateCucmAsync(context);
            var available = await LoadAvailableUserDidsAsync(context, cucm);
            return ModuleCommandResult.Render(new ModuleTableResponse(
                "User DNs available for assignment (not currently used anywhere in CUCM)",
                ["DID", "PARTITION", "DESCRIPTION"],
                available.Select(did => new ModuleTableRow(
                    $"{did.Pattern}:{did.RoutePartitionName}",
                    [did.Pattern, DisplayPartition(did.RoutePartitionName), Clean(did.Description)]))
                    .ToArray(),
                Selectable: false));
        }
        if (context.Arguments is ["reserved"])
        {
            var reservedExtensions = await reservedStore.LoadAsync(context.CancellationToken);
            return ModuleCommandResult.Render(new ModuleTableResponse(
                "Reserved (acknowledged non-DID) numbers",
                ["PATTERN", "PARTITION", "NOTE", "RECORDED"],
                reservedExtensions.Select(extension => new ModuleTableRow(
                    $"{extension.Pattern}:{extension.RoutePartitionName}",
                    [
                        extension.Pattern,
                        extension.RoutePartitionName,
                        Clean(extension.Note),
                        extension.RecordedAt.ToString("u"),
                    ])).ToArray(),
                Selectable: false));
        }
        if (context.Arguments is ["detail", var detailPattern, var detailPartitionRaw])
        {
            var detailPartition = Normalize(detailPartitionRaw);
            var did = (await store.LoadAsync(context.CancellationToken)).FirstOrDefault(candidate =>
                candidate.Pattern.Equals(detailPattern, StringComparison.Ordinal) &&
                string.Equals(candidate.RoutePartitionName, detailPartition, StringComparison.Ordinal));
            if (did is null)
            {
                throw new InvalidOperationException(
                    $"User DID '{detailPattern}' is not present in the local inventory.");
            }
            var detailRows = new List<ModuleTableRow>
            {
                new("pattern", ["Pattern", did.Pattern]),
                new("partition", ["Partition", DisplayPartition(did.RoutePartitionName)]),
                new(
                    "assignment",
                    [
                        "Local assignment",
                        did.Assignment is null
                            ? "None"
                            : $"{did.Assignment.PhoneName} line {did.Assignment.LineIndex}" +
                                (did.Assignment.UserId is null
                                    ? string.Empty
                                    : $" (user '{did.Assignment.UserId}')") +
                                $", recorded {did.Assignment.AssignedAt:u}",
                    ]),
            };
            if (did.Assignment is not null)
            {
                detailRows.Add(new ModuleTableRow(
                    "clear",
                    [
                        "Clear local assignment",
                        "Use when the recorded phone/user is stale (fixes a DID stuck as assigned)",
                    ],
                    ["dids", "clear-review", did.Pattern, did.RoutePartitionName ?? string.Empty]));
            }
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"User DN {did.Pattern} ({DisplayPartition(did.RoutePartitionName)})",
                ["FIELD", "VALUE"],
                detailRows));
        }
        if (context.Arguments is ["clear-prompt"])
        {
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                "Clear a stale DID assignment",
                "Four-digit DN pattern",
                ["dids", "clear-partition-prompt"]));
        }
        if (context.Arguments is ["clear-partition-prompt", var clearPromptPattern])
        {
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Clear stale assignment for {clearPromptPattern}",
                "Route partition (leave blank if none)",
                ["dids", "clear-review", clearPromptPattern],
                AllowEmpty: true));
        }
        if (context.Arguments is ["clear-review", var clearPattern, var clearPartitionRaw])
        {
            var clearPartition = Normalize(clearPartitionRaw);
            var did = (await store.LoadAsync(context.CancellationToken)).FirstOrDefault(candidate =>
                candidate.Pattern.Equals(clearPattern, StringComparison.Ordinal) &&
                string.Equals(candidate.RoutePartitionName, clearPartition, StringComparison.Ordinal));
            if (did?.Assignment is not { } assignment)
            {
                throw new InvalidOperationException(
                    $"User DID '{clearPattern}' has no local assignment to clear.");
            }
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Clear local assignment for {clearPattern}",
                ["ACTION", "PHONE", "USER", "SLOT"],
                [
                    new ModuleTableRow(
                        "clear",
                        [
                            "Clear (frees this DN for reassignment)",
                            assignment.PhoneName,
                            assignment.UserId ?? "<none>",
                            assignment.LineIndex.ToString(),
                        ],
                        ["dids", "clear-apply", clearPattern, clearPartitionRaw]),
                ],
                SubmitMode: ModuleTableSubmitMode.Save));
        }
        if (context.Arguments is ["clear-apply", var clearApplyPattern, var clearApplyPartitionRaw])
        {
            var previous = await store.ClearAssignmentByPatternAsync(
                clearApplyPattern, Normalize(clearApplyPartitionRaw), context.CancellationToken);
            return previous is null
                ? ModuleCommandResult.Ok($"User DID '{clearApplyPattern}' had no local assignment to clear.")
                : ModuleCommandResult.Ok(
                    $"Cleared the stale local assignment on '{clearApplyPattern}' (was phone " +
                    $"'{previous.PhoneName}' line {previous.LineIndex}" +
                    (previous.UserId is null ? string.Empty : $", user '{previous.UserId}'") +
                    "). It is now available for reassignment.");
        }
        if (context.Arguments is ["reserve-one-review", var reserveOnePattern, var reserveOnePartition])
        {            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Reserve {reserveOnePattern} ({DisplayPartition(reserveOnePartition)})",
                ["ACTION", "DETAIL"],
                [
                    new ModuleTableRow(
                        "reserve",
                        [
                            "Acknowledge as a known non-DID number",
                            "Stops it from being reported as an anomaly in 'dids list'",
                        ],
                        ["dids", "reserve-one-apply", reserveOnePattern, reserveOnePartition]),
                ],
                SubmitMode: ModuleTableSubmitMode.Save));
        }
        if (context.Arguments is ["reserve-one-apply", var reserveOneApplyPattern, var reserveOneApplyPartition])
        {
            var added = await reservedStore.AddAsync(
                [(reserveOneApplyPattern, reserveOneApplyPartition)],
                "Acknowledged individually via 'dids list'.",
                context.CancellationToken);
            return ModuleCommandResult.Ok(added == 1
                ? $"Reserved '{reserveOneApplyPattern}' ({reserveOneApplyPartition}); it will no " +
                    "longer be reported as an anomaly."
                : $"'{reserveOneApplyPattern}' ({reserveOneApplyPartition}) was already reserved.");
        }
        if (context.Arguments is ["reserve"])
        {
            if (scanPartitions.Count == 0)
            {
                throw new InvalidOperationException(
                    "Configure 'user-did-scan-partitions' before reserving numbers found in CUCM.");
            }
            using var cucm = await CreateCucmAsync(context);
            var dids = await store.LoadAsync(context.CancellationToken);
            var reservedExtensions = await reservedStore.LoadAsync(context.CancellationToken);
            var reconciliation = await UserDidReconciler.ResolveFromCucmAsync(
                cucm, dids, scanPartitions, context.CancellationToken, reservedExtensions);
            if (reconciliation.Untracked.Count == 0)
            {
                return ModuleCommandResult.Ok(
                    "No untracked numbers are currently configured in the scanned partition(s); " +
                    "nothing to reserve.");
            }
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"Reserve {reconciliation.Untracked.Count} number(s) currently in CUCM but not " +
                    "tracked as DIDs",
                ["PATTERN", "PARTITION", "USAGE"],
                reconciliation.Untracked
                    .Select(anomaly => new ModuleTableRow(
                        $"{anomaly.Pattern}:{anomaly.RoutePartitionName}",
                        [anomaly.Pattern, anomaly.RoutePartitionName, Clean(anomaly.Usage)]))
                    .Append(new ModuleTableRow(
                        "reserve-all",
                        [
                            "Reserve all listed above",
                            $"{reconciliation.Untracked.Count} number(s)",
                            "Acknowledge and stop reporting them",
                        ],
                        ["dids", "reserve-apply"]))
                    .ToArray(),
                SubmitMode: ModuleTableSubmitMode.Save));
        }
        if (context.Arguments is ["reserve-apply"])
        {
            if (scanPartitions.Count == 0)
            {
                throw new InvalidOperationException(
                    "Configure 'user-did-scan-partitions' before reserving numbers found in CUCM.");
            }
            using var cucm = await CreateCucmAsync(context);
            var dids = await store.LoadAsync(context.CancellationToken);
            var reservedExtensions = await reservedStore.LoadAsync(context.CancellationToken);
            var reconciliation = await UserDidReconciler.ResolveFromCucmAsync(
                cucm, dids, scanPartitions, context.CancellationToken, reservedExtensions);
            var added = await reservedStore.AddAsync(
                reconciliation.Untracked.Select(anomaly => (anomaly.Pattern, anomaly.RoutePartitionName)),
                $"Bulk-reserved from a live CUCM scan on {DateTimeOffset.UtcNow:u}.",
                context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Reserved {added} number(s) found in CUCM's scanned partition(s) that aren't " +
                "tracked DIDs; they will no longer be reported as anomalies.");
        }
        if (context.Arguments is ["add"])
        {
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                "Add user DNs",
                "Comma-separated four-digit DNs or numeric start..end range",
                ["dids", "add-values"]));
        }
        if (context.Arguments is ["replace"])
        {
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                "Replace user DNs",
                "Comma-separated four-digit extensions or numeric start..end range",
                ["dids", "replace-review"]));
        }
        if (context.Arguments is ["replace-review", var replacementValues])
        {
            var replacementPatterns = UserDidStore.ParsePatterns(replacementValues);
            return ModuleCommandResult.Render(new ModuleTableResponse(
                "Review user DN inventory replacement",
                ["ACTION", "NEW COUNT", "FIRST", "LAST"],
                [
                    new ModuleTableRow(
                        "replace",
                        [
                            "Replace inventory",
                            replacementPatterns.Count.ToString(),
                            replacementPatterns.Order(StringComparer.Ordinal).First(),
                            replacementPatterns.Order(StringComparer.Ordinal).Last(),
                        ],
                        ["dids", "replace-values", replacementValues]),
                ],
                SubmitMode: ModuleTableSubmitMode.Save));
        }
        if (context.Arguments is ["replace-values", var confirmedReplacementValues])
        {
            var replacementPatterns = UserDidStore.ParsePatterns(confirmedReplacementValues);
            await store.ReplaceAsync(
                replacementPatterns,
                userDidDefaults.Partition,
                userDidDefaults.DescriptionPrefix,
                userDidDefaults.CallingSearchSpace,
                userDidDefaults.VoiceMailProfile,
                context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Replaced the local inventory with {replacementPatterns.Count} user DNs.");
        }
        if (context.Arguments.Count == 2 &&
            context.Arguments[0] is "add-values" or "add")
        {
            var values = context.Arguments[1];
            var patterns = UserDidStore.ParsePatterns(values);
            var added = await store.AddAsync(
                patterns,
                userDidDefaults.Partition,
                userDidDefaults.DescriptionPrefix,
                userDidDefaults.CallingSearchSpace,
                userDidDefaults.VoiceMailProfile,
                context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Added {added} user DN{(added == 1 ? string.Empty : "s")}; " +
                $"{patterns.Count - added} already existed in the local inventory.");
        }

        return ModuleCommandResult.Fail(
            "Usage: vt cucm dids [list|available|add [<dn,dn|start..end>]|replace|reserve|reserved|" +
                "detail <pattern> <partition>|clear-prompt]",
            exitCode: 2);
    }
    catch (Exception exception) when (IsExpected(exception))
    {
        return ModuleCommandResult.Fail(exception.Message);
    }
}

static async Task<UserDid> RequireAvailableUserDidAsync(
    ModuleContext context,
    CucmService cucm,
    string pattern,
    string routePartitionName)
{
    var partition = Normalize(routePartitionName);
    var did = (await new UserDidStore(context.DataDirectory).LoadAsync(context.CancellationToken))
        .FirstOrDefault(candidate =>
            candidate.Pattern.Equals(pattern, StringComparison.Ordinal) &&
            string.Equals(candidate.RoutePartitionName, partition, StringComparison.Ordinal));
    if (did is null)
    {
        throw new InvalidOperationException($"User DN '{pattern}' is not present in the local inventory.");
    }
    if (did.Assignment is not null)
    {
        throw new InvalidOperationException($"User DN '{pattern}' is no longer available.");
    }

    // Guard against handing out a DID that CUCM shows is already in use or reserved by function,
    // even though nothing in this tool's own bookkeeping recorded that assignment.
    var scanPartitions = (await LoadModuleDefaultsAsync(context)).ScanPartitions;
    if (scanPartitions.Count > 0)
    {
        IReadOnlyList<string> candidatePartitions = did.RoutePartitionName is { } didPartition
            ? [didPartition]
            : scanPartitions;
        CucmDirectoryNumber? existing = null;
        foreach (var candidatePartition in candidatePartitions)
        {
            existing = await cucm.GetDirectoryNumberAsync(
                did.Pattern, candidatePartition, context.CancellationToken);
            if (existing is not null)
            {
                break;
            }
        }
        if (existing is not null)
        {
            var reason = !string.IsNullOrWhiteSpace(existing.Usage) &&
                !existing.Usage.Equals("Device", StringComparison.OrdinalIgnoreCase)
                ? $"it is reserved by function in CUCM (usage: {existing.Usage})"
                : "it is already configured in CUCM and in use";
            throw new InvalidOperationException($"User DN '{pattern}' is no longer available: {reason}.");
        }
    }

    return did;
}

static void EnsureUserDidCanBeAssigned(UserDid did, CucmDirectoryNumber? existing)
{
    if (existing is null && string.IsNullOrWhiteSpace(did.RoutePartitionName))
    {
        throw new InvalidOperationException(
            $"User DN '{did.Pattern}' does not exist in CUCM and has no route partition. " +
            "Configure its location-specific defaults before creating it.");
    }
}

static async Task<IReadOnlyDictionary<string, BuildingPattern>> RequireBuildingPatternsAsync(
    ModuleContext context)
{
    var buildingPatterns = await LoadBuildingPatternsAsync(context);
    if (buildingPatterns.Count == 0)
    {
        throw new InvalidOperationException(
            "No CUCM building profiles are configured. Run 'vt cucm configure' and add or import " +
            "at least one building before creating room DNs.");
    }
    return buildingPatterns;
}

static Task<IReadOnlyDictionary<string, BuildingPattern>> LoadBuildingPatternsAsync(
    ModuleContext context) =>
    new BuildingProfileStore(context.DataDirectory).LoadEffectiveAsync(
        context.Configuration.GetValueOrDefault("building-patterns"),
        context.CancellationToken);

static Task<ModuleDefaults> LoadModuleDefaultsAsync(ModuleContext context) =>
    new ModuleDefaultsStore(context.DataDirectory).LoadEffectiveAsync(
        context.Configuration,
        context.CancellationToken);

// Recomputes and (if changed) saves a phone's CUCM Description as a compliance summary, derived from
// its assigned phone button template's compliance policy (see 'template-compliance-policies'):
//   Compliant/non-compliant: "{check|cross} | {RoomNumber} | {owner display name or fallback text}"
//   Cannot be evaluated:     "? | {fallback text}"
// manualDescriptionRaw, when provided, is an explicit override for the fallback text (e.g. freshly
// typed into an edit/provision "Description" prompt) rather than re-extracting it from the phone's
// current CUCM description. Call this after any change that could affect the formula's inputs
// (owner, device pool, phone button template, or a line matching a policy slot).
static async Task<string> ComposeAndApplyPhoneDescriptionAsync(
    ModuleContext context,
    CucmService cucm,
    string phoneName,
    string? manualDescriptionRaw,
    CancellationToken cancellationToken)
{
    var phone = await RequirePhoneAsync(cucm, phoneName, cancellationToken);
    var rawText = manualDescriptionRaw ?? PhoneConfigurationChecks.ExtractRawDescription(phone.Description);
    var buildingPatterns = await LoadBuildingPatternsAsync(context);
    var policies = PhoneConfigurationChecks.ParseTemplateCompliancePolicies(
        context.Configuration.GetValueOrDefault("template-compliance-policies") ?? "{}");
    var compliance = PhoneConfigurationChecks.EvaluateTemplateCompliance(phone, policies, buildingPatterns);

    var userOrDescription = rawText;
    if (!string.IsNullOrWhiteSpace(phone.OwnerUserName))
    {
        var owner = await cucm.GetUserAsync(phone.OwnerUserName, cancellationToken);
        var ownerName = Normalize(owner?.DisplayName) ??
            Normalize(string.Join(" ", new[] { owner?.FirstName, owner?.LastName }
                .Where(part => !string.IsNullOrWhiteSpace(part))));
        if (ownerName is not null)
        {
            userOrDescription = ownerName;
        }
    }

    var composed = PhoneConfigurationChecks.ComposeDescription(compliance, rawText, userOrDescription);
    if (!string.Equals(composed, phone.Description, StringComparison.Ordinal))
    {
        await cucm.UpdatePhoneAsync(phoneName, composed, null, null, cancellationToken);
    }
    return composed;
}

static BuildingPattern RequireBuildingPattern(
    IReadOnlyDictionary<string, BuildingPattern> buildingPatterns,
    string buildingCode) =>
    buildingPatterns.TryGetValue(buildingCode, out var pattern)
        ? pattern
        : throw new InvalidOperationException(
            $"Building '{buildingCode}' is not present in the 'building-patterns' setting.");

static void EnsureRoomDidCanBeAssigned(
    string roomNumber,
    string expectedRoutePartitionName,
    CucmDirectoryNumber? existing)
{
    if (existing is not null &&
        !string.Equals(
            existing.RoutePartitionName,
            expectedRoutePartitionName,
            StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidOperationException(
            $"Room DN '{roomNumber}' already exists in partition '{DisplayPartition(existing.RoutePartitionName)}', " +
            $"not the expected '{expectedRoutePartitionName}'. Resolve the conflict in CUCM before assigning it.");
    }
}

static async Task<LineTemplate> RequireLineTemplateAsync(ModuleContext context, string templateName)
{
    var templates = await LoadLineTemplatesAsync(context);
    return templates.TryGetValue(templateName, out var template)
        ? template
        : throw new InvalidOperationException(
            $"Line template '{templateName}' is not present (checked the local template store and " +
            "the 'line-templates' setting).");
}

// Merges the configuration-defined templates ('line-templates' setting) with locally-managed ones
// (created via 'vt cucm templates'); the configuration setting wins on a name clash since it's
// operator-controlled outside the running module.
static async Task<IReadOnlyDictionary<string, LineTemplate>> LoadLineTemplatesAsync(ModuleContext context)
{
    var configTemplates = PhoneConfigurationChecks.ParseLineTemplates(
        context.Configuration.GetValueOrDefault("line-templates") ?? "{}");
    var storedTemplates = await new LineTemplateStore(context.DataDirectory).LoadAsync(context.CancellationToken);
    var merged = new Dictionary<string, LineTemplate>(storedTemplates, StringComparer.OrdinalIgnoreCase);
    foreach (var (name, template) in configTemplates)
    {
        merged[name] = template;
    }
    return merged;
}

static async Task<ClassroomPhonePlan> CreateClassroomPhonePlanAsync(
    ModuleContext context,
    CucmService cucm,
    string phoneName,
    string userId,
    string buildingCode,
    string roomNumber,
    ClassroomApplyScope scope = ClassroomApplyScope.Both,
    bool sharedRoom = false,
    string? selectedDeviceCallingSearchSpace = null)
{
    var buildingPatterns = await RequireBuildingPatternsAsync(context);
    var buildingPattern = await ClassroomAllCallResolver.ResolveAsync(
        cucm,
        RequireBuildingPattern(buildingPatterns, buildingCode),
        context.CancellationToken);
    var effectiveBuildingPatterns = new Dictionary<string, BuildingPattern>(
        buildingPatterns,
        StringComparer.OrdinalIgnoreCase)
    {
        [buildingCode] = buildingPattern,
    };
    buildingPatterns = effectiveBuildingPatterns;
    var compliancePolicies = PhoneConfigurationChecks.ParseTemplateCompliancePolicies(
        context.Configuration.GetValueOrDefault("template-compliance-policies") ?? "{}");
    var phone = await RequirePhoneAsync(cucm, phoneName, context.CancellationToken);
    var deviceCallingSearchSpace = PhoneDeviceCallingSearchSpace.Resolve(
        buildingPattern,
        await LoadModuleDefaultsAsync(context),
        selectedDeviceCallingSearchSpace) ??
        throw new InvalidOperationException(PhoneDeviceCallingSearchSpace.MissingMessage(buildingCode));
    var currentDeviceCallingSearchSpace = await PhoneDeviceCallingSearchSpace.GetAsync(
        cucm, phoneName, context.CancellationToken);
    if (sharedRoom)
    {
        if (userId != ClassroomWorkflowNavigation.SharedRoomIdentity)
        {
            throw new InvalidOperationException("Invalid Shared Room workflow identity.");
        }
        if (scope != ClassroomApplyScope.RoomOnly)
        {
            throw new InvalidOperationException("Shared Room requires room-only scope.");
        }
        _ = ClassroomPhonePlanner.ResolveTemplateLayout(
            buildingPattern.PhoneTemplateName ?? phone.PhoneTemplateName, compliancePolicies);
        var defaults = await LoadModuleDefaultsAsync(context);
        var sharedRoomTemplateName = RequireModuleDefault(
            defaults.ClassroomRoomLineTemplate, "classroom-room-line-template");
        var sharedRoomLineTemplate = await RequireLineTemplateAsync(context, sharedRoomTemplateName);
        var sharedRoomDirectoryNumber = await cucm.GetDirectoryNumberAsync(
            roomNumber, buildingPattern.RoutePartitionName, context.CancellationToken);
        return ClassroomPhonePlanner.Create(new ClassroomPhonePlanInput(
            phone, null, null, false, null, sharedRoomDirectoryNumber, null,
            buildingPatterns, compliancePolicies, buildingCode, roomNumber,
            sharedRoomLineTemplate, null, scope, SharedRoom: true,
            DeviceCallingSearchSpace: deviceCallingSearchSpace,
            CurrentDeviceCallingSearchSpaceName: currentDeviceCallingSearchSpace));
    }
    var layout = ClassroomPhonePlanner.ResolveTemplateLayout(
        buildingPattern.PhoneTemplateName ?? phone.PhoneTemplateName,
        compliancePolicies);
    var user = await RequireUserAsync(cucm, userId, context.CancellationToken);
    var userDidSelection = await SelectUserDidForPhoneAsync(
        context,
        user,
        phone,
        layout.UserLineIndex);
    var userDidDefaults = await LoadModuleDefaultsAsync(context);
    var selectedUserPartition = DirectoryNumberLookup.ResolveRoutePartition(
        userDidSelection.Did.RoutePartitionName,
        userDidDefaults.Partition);
    var userDirectoryNumber = await DirectoryNumberLookup.GetForPhoneLineAsync(
        cucm,
        userDidSelection.Did.Pattern,
        selectedUserPartition,
        phone,
        layout.UserLineIndex,
        context.CancellationToken);
    var userDid = userDidSelection.Did with
    {
        RoutePartitionName = userDirectoryNumber?.RoutePartitionName ??
            selectedUserPartition,
        Description = userDidSelection.Did.Description ??
            $"{userDidDefaults.DescriptionPrefix ?? "User DID"} " +
            userDidSelection.Did.Pattern,
        // The building CSS is applied to the phone device (see deviceCallingSearchSpace), never
        // to the user DN; the DN keeps its existing/inventory/global-default CSS.
        CallingSearchSpaceName = userDirectoryNumber?.CallingSearchSpaceName ??
            userDidSelection.Did.CallingSearchSpaceName ??
            Normalize(userDidDefaults.CallingSearchSpace),
        VoiceMailProfileName = userDirectoryNumber?.VoiceMailProfileName ??
            userDidSelection.Did.VoiceMailProfileName ??
            Normalize(userDidDefaults.VoiceMailProfile),
    };
    var roomDirectoryNumber = await cucm.GetDirectoryNumberAsync(
        roomNumber,
        buildingPattern.RoutePartitionName,
        context.CancellationToken);
    var previousOwnerUserId = Normalize(phone.OwnerUserName);
    var previousOwner = previousOwnerUserId is not null &&
        !previousOwnerUserId.Equals(userId, StringComparison.OrdinalIgnoreCase)
        ? await cucm.GetUserAsync(previousOwnerUserId, context.CancellationToken)
        : null;
    var roomTemplateName = RequireModuleDefault(userDidDefaults.ClassroomRoomLineTemplate, "classroom-room-line-template");
    var userTemplateName = RequireModuleDefault(userDidDefaults.ClassroomUserLineTemplate, "classroom-user-line-template");
    var roomTemplate = await RequireLineTemplateAsync(context, roomTemplateName);
    var userTemplate = await RequireLineTemplateAsync(context, userTemplateName);
    var userForwardCss = Normalize(userDidDefaults.ForwardCallingSearchSpace);
    var userCssActivationPolicy = Normalize(userDidDefaults.CallingSearchSpaceActivationPolicy);
    var userNoAnswerRingDuration = userDidDefaults.NoAnswerRingDurationSeconds;

    return ClassroomPhonePlanner.Create(new ClassroomPhonePlanInput(
        phone,
        user,
        userDid,
        userDidSelection.UsesInventoryFallback,
        userDirectoryNumber,
        roomDirectoryNumber,
        previousOwner,
        buildingPatterns,
        compliancePolicies,
        buildingCode,
        roomNumber,
        roomTemplate,
        userTemplate,
        scope,
        userForwardCss,
        userCssActivationPolicy,
        userNoAnswerRingDuration,
        DeviceCallingSearchSpace: deviceCallingSearchSpace,
        CurrentDeviceCallingSearchSpaceName: currentDeviceCallingSearchSpace));
}

static async Task<ModuleResponse> CreateClassroomReviewResponseAsync(
    ModuleContext context,
    CucmService cucm,
    string phoneName,
    string userId,
    string buildingCode,
    string roomNumber,
    string scopeToken,
    string? selectedDeviceCallingSearchSpace)
{
    var scope = ClassroomApplyScopes.Parse(scopeToken);
    var building = RequireBuildingPattern(await RequireBuildingPatternsAsync(context), buildingCode);
    if (PhoneDeviceCallingSearchSpace.Resolve(
        building,
        await LoadModuleDefaultsAsync(context),
        selectedDeviceCallingSearchSpace) is null)
    {
        // Interactive review: prompt with the live CSS selector instead of applying no device CSS.
        var rows = new List<ModuleTableRow>();
        foreach (var css in await new CucmResourceQueryService(cucm).ListCallingSearchSpacesAsync(
            context.CancellationToken))
        {
            rows.Add(new ModuleTableRow(
                css.Uuid ?? $"calling-search-space:{css.Name}",
                [css.Name, Clean(css.Description)],
                ClassroomWorkflowNavigation.DeviceCallingSearchSpaceChoice(
                    phoneName, userId, buildingCode, roomNumber, scopeToken, css.Name)));
        }
        return new ModuleTableResponse(
            $"Building {buildingCode} has no device calling search space - select one for {phoneName}",
            ["CALLING SEARCH SPACE", "DESCRIPTION"],
            rows);
    }
    var plan = await CreateClassroomPhonePlanAsync(
        context,
        cucm,
        phoneName,
        userId,
        buildingCode,
        roomNumber,
        scope,
        sharedRoom: scopeToken == "shared",
        selectedDeviceCallingSearchSpace: selectedDeviceCallingSearchSpace);
    var reviewRows = plan.Changes
        .Select(change => new ModuleTableRow(
            change.Key,
            [change.Field, change.Current, change.Target, ClassroomReview.FormatAction(change)]))
        .Append(new ModuleTableRow(
            "save",
            ["Save all changes", "Reviewed state", "Apply required operations", "Save"],
            ClassroomWorkflowNavigation.Save(plan)))
        .ToArray();
    return new ModuleTableResponse(
        $"Review classroom template for {phoneName} " +
            $"({ClassroomApplyScopes.Describe(scope)})",
        ["FIELD", "CURRENT", "TARGET", "ACTION"],
        reviewRows,
        SubmitMode: ModuleTableSubmitMode.Save,
        QuickActions: plan.UserLine is null ? [] :
        [
            new ModuleQuickAction(
                "F1",
                "Remove unspecified lines",
                [
                    "phones", "classroom-unmanaged-lines", phoneName,
                    plan.UserLine.Index.ToString(), plan.RoomLine.Index.ToString(),
                ]),
        ]);
}

static async Task SaveBuildingDeviceCallingSearchSpaceAsync(
    ModuleContext context,
    string buildingCode,
    string callingSearchSpaceName)
{
    var store = new BuildingProfileStore(context.DataDirectory);
    var profiles = (await store.LoadEffectiveAsync(
        context.Configuration.GetValueOrDefault("building-patterns"),
        context.CancellationToken)).ToDictionary(
            pair => pair.Key,
            pair => pair.Value,
            StringComparer.OrdinalIgnoreCase);
    var profile = RequireBuildingPattern(profiles, buildingCode);
    profiles[buildingCode] = profile with { DeviceCallingSearchSpaceName = callingSearchSpaceName.Trim() };
    await store.ReplaceAsync(profiles, context.CancellationToken);
}

// Non-template phone writes (provision/add/edit with a device pool): when the phone's device pool maps
// to exactly one building, set the resolved building/default device CSS on the device. Returns a
// sentence for the command output; never silent when nothing could be applied.
static async Task<string> ApplyDeviceCallingSearchSpaceForDevicePoolAsync(
    ModuleContext context,
    CucmService cucm,
    string phoneName,
    string? devicePoolName)
{
    var buildingPatterns = await LoadBuildingPatternsAsync(context);
    var buildingCodes = PhoneConfigurationChecks.FindBuildingCodesForDevicePool(buildingPatterns, devicePoolName);
    if (buildingCodes.Count != 1)
    {
        return $" Device calling search space not set: device pool '{Clean(devicePoolName)}' does not map " +
            "to exactly one building profile ('vt cucm configure' > Buildings); apply the classroom " +
            "template to set it.";
    }
    var buildingCode = buildingCodes[0];
    var resolution = PhoneDeviceCallingSearchSpace.Resolve(
        buildingPatterns[buildingCode],
        await LoadModuleDefaultsAsync(context));
    if (resolution is null)
    {
        return " Device calling search space not set. " + PhoneDeviceCallingSearchSpace.MissingMessage(buildingCode);
    }
    await PhoneDeviceCallingSearchSpace.SetAsync(cucm, phoneName, resolution.Name, context.CancellationToken);
    return $" Device calling search space: '{resolution.Name}' ({resolution.Describe(buildingCode)}).";
}

static string RequireModuleDefault(string? value, string key) =>
    !string.IsNullOrWhiteSpace(value)
        ? value.Trim()
        : throw new InvalidOperationException(
            $"CUCM setting '{key}' is required for the classroom workflow. Set it with " +
            "'vt cucm configure' > Defaults.");

static async Task<UserDidSelection> SelectUserDidForPhoneAsync(
    ModuleContext context,
    CucmUser user,
    CucmPhone phone,
    int? lineIndex = null)
{
    var inventory = await new UserDidStore(context.DataDirectory)
        .LoadAsync(context.CancellationToken);
    var currentLine = lineIndex is null
        ? null
        : phone.Lines.FirstOrDefault(line => line.Index == lineIndex);
    return UserDidSelector.Select(
        inventory,
        user.TelephoneNumber,
        user.UserId,
        phone.Name,
        lineIndex,
        user.PrimaryExtension?.Pattern,
        user.PrimaryExtension?.RoutePartitionName,
        phone.OwnerUserName,
        currentLine?.Pattern,
        currentLine?.RoutePartitionName,
        allowInventoryFallback: false);
}

// For "user" kind templates: prompts for an owner (if the template calls for one), otherwise
// proceeds straight to the review screen with no owner.
static async Task<ModuleResponse> CreateLineTemplateOwnerOrReviewResponseAsync(
    ModuleContext context,
    CucmService cucm,
    LineTemplate template,
    string templateName,
    string phoneName,
    int lineIndex,
    string pattern,
    string? routePartitionName)
{
    if (template.AssociateEndUser)
    {
        var phoneForOwnerPrompt = await RequirePhoneAsync(cucm, phoneName, context.CancellationToken);
        return new ModuleTextPromptResponse(
            $"Owner for {pattern}",
            "Owner user ID (leave blank for none)",
            [
                "phones", "apply-template-user-owner-review", phoneName, lineIndex.ToString(),
                templateName, pattern, routePartitionName ?? string.Empty,
            ],
            phoneForOwnerPrompt.OwnerUserName,
            AllowEmpty: true);
    }
    var phone = await RequirePhoneAsync(cucm, phoneName, context.CancellationToken);
    return await CreateLineTemplateReviewResponseAsync(
        context, cucm, template, templateName, phone, phoneName, lineIndex, pattern,
        routePartitionName, ownerUserId: null, room: null, building: null);
}

// Substitutes the template's tokens against the resolved context, then renders a single-row
// "review" table (Save-confirmed) whose row Arguments carry every concrete resolved value forward
// to 'apply-template-apply'. Null substituted fields mean "leave unchanged" and are not written.
static async Task<ModuleResponse> CreateLineTemplateReviewResponseAsync(
    ModuleContext context,
    CucmService cucm,
    LineTemplate template,
    string templateName,
    VSharp.Cucm.Models.CucmPhone phone,
    string phoneName,
    int lineIndex,
    string pattern,
    string? routePartitionName,
    string? ownerUserId,
    string? room,
    string? building)
{
    string? userDisplayName = null;
    if (ownerUserId is not null)
    {
        var owner = await RequireUserAsync(cucm, ownerUserId, context.CancellationToken);
        userDisplayName = Normalize(owner.DisplayName) ??
            Normalize(string.Join(
                " ",
                new[] { owner.FirstName, owner.LastName }.Where(part => !string.IsNullOrWhiteSpace(part))));
    }

    string? Substitute(string? value) => Normalize(PhoneConfigurationChecks.SubstituteLineTemplateTokens(
        value, room, building, pattern, phoneName, lineIndex.ToString(), phone.DevicePoolName,
        userDisplayName, ownerUserId));

    var alertingName = Substitute(template.AlertingName);
    var display = Substitute(template.Display);
    var label = Substitute(template.Label);
    var externalMask = Substitute(template.ExternalPhoneNumberMask);
    var voiceMailProfileName = Substitute(template.VoiceMailProfileName);

    var existing = await cucm.GetDirectoryNumberAsync(pattern, routePartitionName, context.CancellationToken);

    return new ModuleTableResponse(
        $"Review template '{templateName}' for line {lineIndex} on {phoneName}",
        [
            "DN", "PARTITION", "DN ACTION", "ALERTING NAME", "CALLER ID", "LABEL",
            "EXTERNAL MASK", "VOICEMAIL PROFILE", "OWNER",
        ],
        [
            new ModuleTableRow(
                "submit",
                [
                    pattern,
                    DisplayPartition(routePartitionName),
                    existing is null ? "Create in CUCM" : "Use existing CUCM DN",
                    alertingName ?? "<unchanged>",
                    display ?? "<unchanged>",
                    label ?? "<unchanged>",
                    externalMask ?? "<unchanged>",
                    voiceMailProfileName ?? "<unchanged>",
                    ownerUserId is null ? "<unchanged>" : $"{ownerUserId} ({OwnerActionLabel(phone.OwnerUserName, ownerUserId)})",
                ],
                [
                    "phones", "apply-template-apply", phoneName, lineIndex.ToString(), pattern,
                    routePartitionName ?? string.Empty, alertingName ?? string.Empty, display ?? string.Empty,
                    label ?? string.Empty, externalMask ?? string.Empty, voiceMailProfileName ?? string.Empty,
                    ownerUserId ?? string.Empty,
                ]),
        ],
            SubmitMode: ModuleTableSubmitMode.Save);
}

static async ValueTask<ModuleCommandOutcome> DirectoryNumbersAsync(ModuleContext context)
{
    try
    {
        using var cucm = await CreateCucmAsync(context);
        var resourceQueries = new CucmResourceQueryService(cucm);
        if (TryParseListArguments(context.Arguments, out var maxRecords, out var pageSize))
        {
            var rows = new List<ModuleTableRow>();
            await foreach (var line in cucm.ListDirectoryNumbersAsync(
                maxRecords,
                pageSize,
                context.CancellationToken))
            {
                var rowPattern = line.Pattern ?? string.Empty;
                var rowPartition = line.RoutePartitionName ?? string.Empty;
                rows.Add(new ModuleTableRow(
                    line.Uuid ?? $"{rowPattern}:{rowPartition}",
                    [
                        Clean(rowPattern),
                        Clean(rowPartition),
                        Clean(line.Description),
                        Clean(line.CallingSearchSpaceName),
                        Clean(line.VoiceMailProfileName),
                    ],
                    string.IsNullOrWhiteSpace(rowPattern)
                        ? null
                        : DirectoryNumberPatternArguments("select", rowPattern, rowPartition)));
            }
            return ModuleCommandResult.Render(new ModuleTableResponse(
                "CUCM directory numbers",
                ["PATTERN", "PARTITION", "DESCRIPTION", "CSS", "VOICEMAIL PROFILE"],
                rows));
        }
        if (TryParseDirectoryNumberPatternArguments(
            context.Arguments,
            "select",
            out var selectPattern,
            out var selectPartition))
        {
            var selected = await RequireDirectoryNumberAsync(
                cucm,
                selectPattern,
                selectPartition,
                context.CancellationToken);
            var selectedPartition = selected.RoutePartitionName ?? selectPartition;
            return ModuleCommandResult.Render(new ModuleTableResponse(
                $"CUCM directory number: {selected.Pattern}",
                ["ACTION", "DETAIL"],
                [
                    new ModuleTableRow(
                        "info",
                        ["View details", Clean(selected.Description)],
                        DirectoryNumberPatternArguments("info", selectPattern, selectedPartition)),
                    new ModuleTableRow(
                        "edit",
                        [
                            "Edit",
                            "Update description, CSS, voicemail profile, and forwarding",
                        ],
                        DirectoryNumberPatternArguments("edit", selectPattern, selectedPartition)),
                    new ModuleTableRow(
                        "delete",
                        ["Delete", "Remove this directory number from CUCM"],
                        DirectoryNumberPatternArguments("delete", selectPattern, selectedPartition)),
                ]));
        }
        if (TryParseDirectoryNumberPatternArguments(
            context.Arguments,
            "info",
            out var infoPattern,
            out var infoPartition))
        {
            var line = await RequireDirectoryNumberAsync(
                cucm,
                infoPattern,
                infoPartition,
                context.CancellationToken);
            return ModuleCommandResult.Render(CreateDirectoryNumberInfoResponse(line));
        }
        if (TryParseDirectoryNumberPatternArguments(
            context.Arguments,
            "edit",
            out var editPattern,
            out var editPartition))
        {
            var current = await RequireDirectoryNumberAsync(
                cucm,
                editPattern,
                editPartition,
                context.CancellationToken);
            var editState = new DnWizardState(
                current.Pattern ?? editPattern,
                current.Description,
                current.RoutePartitionName ?? editPartition,
                current.CallingSearchSpaceName,
                current.VoiceMailProfileName,
                current.CallPickupGroupName,
                current.CallForwardAll.Destination,
                current.CallForwardAll.CallingSearchSpaceName,
                current.CallForwardAll.ForwardToVoiceMail);
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Edit directory number {editState.Pattern}",
                "Description",
                WizardArguments("edit-css", editState),
                editState.Description,
                AllowEmpty: true));
        }
        if (TryParseWizardStateWithOptionalValue(context.Arguments, "edit-css", out var editCssBaseState, out var editDescription))
        {
            return ModuleCommandResult.Render(await CreateNamedSelectorResponseAsync(
                context,
                resourceQueries,
                "Select line calling search space",
                "edit-voicemail-profile",
                editCssBaseState with { Description = Normalize(editDescription) },
                "css"));
        }
        if (TryParseWizardState(context.Arguments, "edit-voicemail-profile", out var editCssState))
        {
            return ModuleCommandResult.Render(await CreateNamedSelectorResponseAsync(
                context,
                resourceQueries,
                "Select voicemail profile",
                "edit-pickup-group",
                editCssState,
                "voicemail-profile"));
        }
        if (TryParseWizardState(context.Arguments, "edit-pickup-group", out var editVoicemailPickupState))
        {
            return ModuleCommandResult.Render(await CreateNamedSelectorResponseAsync(
                context,
                resourceQueries,
                "Select call pickup group",
                "edit-forward",
                editVoicemailPickupState,
                "pickup-group"));
        }
        if (TryParseWizardState(context.Arguments, "edit-forward", out var editVoicemailState))
        {
            return ModuleCommandResult.Render(CreateForwardingSelectorResponse(
                editVoicemailState,
                "edit-review",
                "edit-forward-destination",
                "edit-forward-voicemail"));
        }
        if (TryParseWizardState(
            context.Arguments,
            "edit-forward-destination",
            out var editDestinationState))
        {
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                "Configure forward all",
                "Forward destination",
                WizardArguments("edit-forward-destination-value", editDestinationState)));
        }
        if (TryParseWizardStateWithValue(
            context.Arguments,
            "edit-forward-destination-value",
            out var editDestinationValueState,
            out var editForwardDestination))
        {
            return ModuleCommandResult.Render(await CreateNamedSelectorResponseAsync(
                context,
                resourceQueries,
                "Select forward-all calling search space",
                "edit-review",
                editDestinationValueState with { ForwardDestination = editForwardDestination },
                "forward-css"));
        }
        if (TryParseWizardState(
            context.Arguments,
            "edit-forward-voicemail",
            out var editVoicemailForwardState))
        {
            return ModuleCommandResult.Render(await CreateNamedSelectorResponseAsync(
                context,
                resourceQueries,
                "Select forward-all calling search space",
                "edit-review",
                editVoicemailForwardState with { ForwardToVoiceMail = true },
                "forward-css"));
        }
        if (TryParseWizardState(context.Arguments, "edit-review", out var editReviewState))
        {
            return ModuleCommandResult.Render(CreateDirectoryNumberReviewResponse(
                editReviewState,
                "Review directory number changes",
                "edit-update"));
        }
        if (TryParseWizardState(context.Arguments, "edit-update", out var editUpdateState))
        {
            await cucm.UpdateDirectoryNumberAsync(
                editUpdateState.ToUpdateRequest(),
                context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Updated directory number '{editUpdateState.Pattern}' in partition " +
                $"'{DisplayPartition(editUpdateState.RoutePartitionName)}'.");
        }
        if (TryParseDirectoryNumberPatternArguments(
            context.Arguments,
            "delete",
            out var deletePattern,
            out var deletePartition))
        {
            var toDelete = await RequireDirectoryNumberAsync(
                cucm,
                deletePattern,
                deletePartition,
                context.CancellationToken);
            var deletePartitionResolved = toDelete.RoutePartitionName ?? deletePartition;
            return ModuleCommandResult.Render(new ModuleTableResponse(
                "Confirm delete",
                ["PATTERN", "PARTITION", "DESCRIPTION"],
                [
                    new ModuleTableRow(
                        "confirm",
                        [
                            Clean(toDelete.Pattern),
                            DisplayPartition(deletePartitionResolved),
                            Clean(toDelete.Description),
                        ],
                        [
                            "dn", "delete-confirm", deletePattern,
                            deletePartitionResolved ?? string.Empty,
                        ]),
                ],
                SubmitMode: ModuleTableSubmitMode.Save));
        }
        if (context.Arguments is ["delete-confirm", var confirmPattern, var confirmPartitionRaw])
        {
            var confirmPartition = Normalize(confirmPartitionRaw);
            await cucm.DeleteDirectoryNumberAsync(
                confirmPattern,
                confirmPartition,
                context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Deleted directory number '{confirmPattern}' from partition " +
                $"'{DisplayPartition(confirmPartition)}'.");
        }
        if (context.Arguments is ["add"])
        {
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                "Add CUCM directory number",
                "Directory number",
                ["dn", "add-description"]));
        }
        if (context.Arguments is ["add-description", var descriptionPattern])
        {
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                $"Add directory number {descriptionPattern}",
                "Description",
                ["dn", "add-partition", descriptionPattern],
                AllowEmpty: true));
        }
        if (context.Arguments is ["add-partition", var partitionPattern, var description])
        {
            return ModuleCommandResult.Render(await CreateNamedSelectorResponseAsync(
                context,
                resourceQueries,
                "Select route partition",
                "add-css",
                new DnWizardState(partitionPattern, description),
                "partition"));
        }
        if (TryParseWizardState(context.Arguments, "add-css", out var partitionState))
        {
            return ModuleCommandResult.Render(await CreateNamedSelectorResponseAsync(
                context,
                resourceQueries,
                "Select line calling search space",
                "add-voicemail-profile",
                partitionState,
                "css"));
        }
        if (TryParseWizardState(
            context.Arguments,
            "add-voicemail-profile",
            out var cssState))
        {
            return ModuleCommandResult.Render(await CreateNamedSelectorResponseAsync(
                context,
                resourceQueries,
                "Select voicemail profile",
                "add-pickup-group",
                cssState,
                "voicemail-profile"));
        }
        if (TryParseWizardState(
            context.Arguments,
            "add-pickup-group",
            out var voicemailPickupState))
        {
            return ModuleCommandResult.Render(await CreateNamedSelectorResponseAsync(
                context,
                resourceQueries,
                "Select call pickup group",
                "add-forward",
                voicemailPickupState,
                "pickup-group"));
        }
        if (TryParseWizardState(context.Arguments, "add-forward", out var forwardingState))
        {
            return ModuleCommandResult.Render(CreateForwardingSelectorResponse(
                forwardingState,
                "add-review",
                "add-forward-destination",
                "add-forward-voicemail"));
        }
        if (TryParseWizardState(
            context.Arguments,
            "add-forward-destination",
            out var destinationState))
        {
            return ModuleCommandResult.Render(new ModuleTextPromptResponse(
                "Configure forward all",
                "Forward destination",
                WizardArguments("add-forward-destination-value", destinationState)));
        }
        if (TryParseWizardStateWithValue(
            context.Arguments,
            "add-forward-destination-value",
            out var destinationValueState,
            out var forwardDestination))
        {
            return ModuleCommandResult.Render(await CreateNamedSelectorResponseAsync(
                context,
                resourceQueries,
                "Select forward-all calling search space",
                "add-review",
                destinationValueState with { ForwardDestination = forwardDestination },
                "forward-css"));
        }
        if (TryParseWizardState(
            context.Arguments,
            "add-forward-voicemail",
            out var voicemailForwardState))
        {
            return ModuleCommandResult.Render(await CreateNamedSelectorResponseAsync(
                context,
                resourceQueries,
                "Select forward-all calling search space",
                "add-review",
                voicemailForwardState with { ForwardToVoiceMail = true },
                "forward-css"));
        }
        if (TryParseWizardState(context.Arguments, "add-review", out var reviewState))
        {
            return ModuleCommandResult.Render(CreateDirectoryNumberReviewResponse(
                reviewState,
                "Review directory number",
                "add-create"));
        }
        if (TryParseWizardState(context.Arguments, "add-create", out var createState))
        {
            var uuid = await cucm.AddDirectoryNumberAsync(
                createState.ToRequest(),
                context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Created directory number '{createState.Pattern}' in partition " +
                $"'{DisplayPartition(createState.RoutePartitionName)}'" +
                (string.IsNullOrWhiteSpace(uuid) ? "." : $" ({uuid})."));
        }
        if (context.Arguments.Count > 1 && context.Arguments[0] == "add")
        {
            if (!TryParseDirectoryNumberAddArguments(
                context.Arguments.Skip(1).ToArray(),
                out var request,
                out var error))
            {
                return ModuleCommandResult.Fail(
                    $"{error}\n{DirectoryNumberUsage()}",
                    exitCode: 2);
            }
            var uuid = await cucm.AddDirectoryNumberAsync(request, context.CancellationToken);
            return ModuleCommandResult.Ok(
                $"Created directory number '{request.Pattern}' in partition " +
                $"'{DisplayPartition(request.RoutePartitionName)}'" +
                (string.IsNullOrWhiteSpace(uuid) ? "." : $" ({uuid})."));
        }

        return ModuleCommandResult.Fail(DirectoryNumberUsage(), exitCode: 2);
    }
    catch (Exception exception) when (IsExpected(exception))
    {
        return ModuleCommandResult.Fail(exception.Message);
    }
}

static ModuleResponse CreateDirectoryNumberInfoResponse(CucmDirectoryNumber line)
{
    var cfa = line.CallForwardAll;
    var forwarding = cfa.ForwardToVoiceMail
        ? "Voicemail"
        : string.IsNullOrWhiteSpace(cfa.Destination)
            ? "Disabled"
            : cfa.Destination;
    return new ModuleTableResponse(
        $"CUCM directory number: {line.Pattern}",
        ["PROPERTY", "VALUE"],
        [
            new ModuleTableRow("pattern", ["Pattern", Clean(line.Pattern)]),
            new ModuleTableRow(
                "partition",
                ["Route partition", DisplayPartition(line.RoutePartitionName)]),
            new ModuleTableRow("description", ["Description", Clean(line.Description)]),
            new ModuleTableRow("css", ["Calling search space", Clean(line.CallingSearchSpaceName)]),
            new ModuleTableRow(
                "voicemail-profile",
                ["Voicemail profile", Clean(line.VoiceMailProfileName)]),
            new ModuleTableRow("forward-all", ["Forward all", Clean(forwarding)]),
            new ModuleTableRow(
                "forward-css",
                ["Forward-all CSS", Clean(cfa.CallingSearchSpaceName)]),
        ],
        Selectable: false,
        Searchable: false);
}

    static async Task<ModuleResponse> CreateNamedSelectorResponseAsync(
    ModuleContext context,
    CucmResourceQueryService resourceQueries,
    string title,
    string nextRoute,
    DnWizardState state,
    string resourceType)
{
    var rows = new List<ModuleTableRow>
    {
        new($"none:{resourceType}", ["<None>", string.Empty], WizardArguments(nextRoute, state)),
    };
    var resources = resourceType switch
    {
        "partition" => await resourceQueries.ListRoutePartitionsAsync(context.CancellationToken),
        "css" or "forward-css" => await resourceQueries.ListCallingSearchSpacesAsync(context.CancellationToken),
        "voicemail-profile" => await resourceQueries.ListVoiceMailProfilesAsync(context.CancellationToken),
        "pickup-group" => await resourceQueries.ListCallPickupGroupsAsync(context.CancellationToken),
        _ => throw new InvalidOperationException($"Unknown CUCM resource type '{resourceType}'."),
    };
    foreach (var resource in resources)
    {
        rows.Add(new ModuleTableRow(
            resource.Uuid ?? $"{resourceType}:{resource.Name}",
            [Clean(resource.Name), Clean(resource.Description)],
            WizardArguments(nextRoute, SetWizardResource(state, resourceType, resource.Name))));
    }
    return new ModuleTableResponse(
        title,
        ["NAME", "DESCRIPTION"],
        rows,
        SubmitMode: ModuleTableSubmitMode.Save);
}

static ModuleResponse CreateForwardingSelectorResponse(
    DnWizardState state,
    string disabledRoute,
    string destinationRoute,
    string voicemailRoute) =>
    new ModuleTableResponse(
        "Configure forward all",
        ["OPTION", "DETAIL"],
        [
            new ModuleTableRow(
                "disabled",
                ["Disabled", "Do not forward all calls"],
                WizardArguments(disabledRoute, state)),
            new ModuleTableRow(
                "destination",
                ["Destination", "Forward all calls to a number"],
                WizardArguments(destinationRoute, state)),
            new ModuleTableRow(
                "voicemail",
                ["Voicemail", "Forward all calls to voicemail"],
                WizardArguments(voicemailRoute, state)),
        ],
            SubmitMode: ModuleTableSubmitMode.Save);

        static ModuleResponse CreateDirectoryNumberReviewResponse(
    DnWizardState state,
    string title,
    string submitRoute)
{
    var forwarding = state.ForwardToVoiceMail
        ? "Voicemail"
        : string.IsNullOrWhiteSpace(state.ForwardDestination)
            ? "Disabled"
            : state.ForwardDestination;
    return new ModuleTableResponse(
        title,
        ["PATTERN", "PARTITION", "DESCRIPTION", "CSS", "VOICEMAIL", "PICKUP GROUP", "FORWARD ALL", "FORWARD CSS"],
        [
            new ModuleTableRow(
                "submit",
                [
                    Clean(state.Pattern),
                    DisplayPartition(state.RoutePartitionName),
                    Clean(state.Description),
                    Clean(state.CallingSearchSpaceName),
                    Clean(state.VoiceMailProfileName),
                    DisplayPartition(state.CallPickupGroupName),
                    Clean(forwarding),
                    Clean(state.ForwardCallingSearchSpaceName),
                ],
                WizardArguments(submitRoute, state)),
            ],
            SubmitMode: ModuleTableSubmitMode.Save);
}

static DnWizardState SetWizardResource(
    DnWizardState state,
    string resourceType,
    string value) => resourceType switch
{
    "partition" => state with { RoutePartitionName = value },
    "css" => state with { CallingSearchSpaceName = value },
    "voicemail-profile" => state with { VoiceMailProfileName = value },
    "pickup-group" => state with { CallPickupGroupName = value },
    "forward-css" => state with { ForwardCallingSearchSpaceName = value },
    _ => throw new InvalidOperationException($"Unknown CUCM resource type '{resourceType}'."),
};

static async Task<ModuleResponse> CreatePhoneNamedSelectorResponseAsync(
    ModuleContext context,
    CucmService cucm,
    string title,
    string nextRoute,
    PhoneWizardState state,
    string resourceType,
    bool allowNone)
{
    var rows = new List<ModuleTableRow>();
    if (allowNone)
    {
        rows.Add(new ModuleTableRow(
            $"none:{resourceType}",
            ["<None>", string.Empty],
            PhoneWizardArguments(nextRoute, state)));
    }
    var resources = resourceType switch
    {
        "device-pool" => cucm.ListDevicePoolsAsync(cancellationToken: context.CancellationToken),
        "phone-template" => cucm.ListPhoneButtonTemplatesAsync(
            cancellationToken: context.CancellationToken),
        "security-profile" => cucm.ListPhoneSecurityProfilesAsync(
            cancellationToken: context.CancellationToken),
        _ => throw new InvalidOperationException(
            $"Unknown CUCM phone resource type '{resourceType}'."),
    };
    await foreach (var resource in resources)
    {
        if (string.IsNullOrWhiteSpace(resource.Name))
        {
            continue;
        }
        rows.Add(new ModuleTableRow(
            resource.Uuid ?? $"{resourceType}:{resource.Name}",
            [Clean(resource.Name), Clean(resource.Description)],
            PhoneWizardArguments(nextRoute, SetPhoneWizardResource(state, resourceType, resource.Name))));
    }
    return new ModuleTableResponse(
        title,
        ["NAME", "DESCRIPTION"],
        rows,
        SubmitMode: ModuleTableSubmitMode.Save);
}

static PhoneWizardState SetPhoneWizardResource(
    PhoneWizardState state,
    string resourceType,
    string value) => resourceType switch
{
    "device-pool" => state with { DevicePoolName = value },
    "phone-template" => state with { PhoneTemplateName = value },
    "security-profile" => state with { SecurityProfileName = value },
    _ => throw new InvalidOperationException($"Unknown CUCM phone resource type '{resourceType}'."),
};

static ModuleResponse CreatePhoneReviewResponse(PhoneWizardState state) =>
    new ModuleTableResponse(
        "Review new phone",
        ["NAME", "DESCRIPTION", "PRODUCT", "DEVICE POOL", "PHONE TEMPLATE", "SECURITY PROFILE", "OWNER"],
        [
            new ModuleTableRow(
                "submit",
                [
                    Clean(state.Name),
                    Clean(state.Description),
                    Clean(state.Product),
                    Clean(state.DevicePoolName),
                    Clean(state.PhoneTemplateName),
                    Clean(state.SecurityProfileName),
                    Clean(state.OwnerUserName),
                ],
                PhoneWizardArguments("add-create", state)),
        ],
            SubmitMode: ModuleTableSubmitMode.Save);

static IReadOnlyList<string> PhoneWizardArguments(string route, PhoneWizardState state) =>
    [
        "phones",
        route,
        state.Name,
        state.Description ?? string.Empty,
        state.Product ?? string.Empty,
        state.DevicePoolName ?? string.Empty,
        state.PhoneTemplateName ?? string.Empty,
        state.SecurityProfileName ?? string.Empty,
        state.OwnerUserName ?? string.Empty,
    ];

static bool TryParsePhoneWizardState(
    IReadOnlyList<string> arguments,
    string route,
    out PhoneWizardState state)
{
    state = new PhoneWizardState(string.Empty);
    if (arguments.Count != 8 || arguments[0] != route)
    {
        return false;
    }
    state = new PhoneWizardState(
        arguments[1],
        Normalize(arguments[2]),
        Normalize(arguments[3]),
        Normalize(arguments[4]),
        Normalize(arguments[5]),
        Normalize(arguments[6]),
        Normalize(arguments[7]));
    return true;
}

static bool TryParsePhoneWizardStateWithValue(
    IReadOnlyList<string> arguments,
    string route,
    out PhoneWizardState state,
    out string value)
{
    state = new PhoneWizardState(string.Empty);
    value = string.Empty;
    if (arguments.Count != 9 || !TryParsePhoneWizardState(arguments.Take(8).ToArray(), route, out state))
    {
        return false;
    }
    value = arguments[8];
    return true;
}

static IReadOnlyList<string> DirectoryNumberPatternArguments(
    string verb,
    string pattern,
    string? partition) =>
    string.IsNullOrWhiteSpace(partition)
        ? ["dn", verb, pattern]
        : ["dn", verb, pattern, "--partition", partition];

static bool TryParseDirectoryNumberPatternArguments(
    IReadOnlyList<string> arguments,
    string verb,
    out string pattern,
    out string? partition)
{
    pattern = string.Empty;
    partition = null;
    if (arguments.Count < 2 || arguments[0] != verb || string.IsNullOrWhiteSpace(arguments[1]))
    {
        return false;
    }
    pattern = arguments[1];
    if (arguments.Count == 2)
    {
        return true;
    }
    if (arguments.Count == 4 && arguments[2] == "--partition")
    {
        partition = arguments[3];
        return true;
    }
    return false;
}

static async Task<CucmDirectoryNumber> RequireDirectoryNumberAsync(
    CucmService cucm,
    string pattern,
    string? partition,
    CancellationToken cancellationToken) =>
    await cucm.GetDirectoryNumberAsync(pattern, partition, cancellationToken) ??
        throw new InvalidOperationException(
            $"CUCM directory number '{pattern}' in partition " +
            $"'{DisplayPartition(partition)}' was not found.");


static bool TryParseDirectoryNumberAddArguments(
    IReadOnlyList<string> arguments,
    out CucmDirectoryNumberCreateRequest request,
    out string error)
{
    request = new CucmDirectoryNumberCreateRequest(string.Empty);
    error = string.Empty;
    if (arguments.Count == 0 || string.IsNullOrWhiteSpace(arguments[0]))
    {
        error = "A directory-number pattern is required.";
        return false;
    }

    string? partition = null;
    string? description = null;
    string? css = null;
    string? voicemailProfile = null;
    string? forwardDestination = null;
    string? forwardCss = null;
    var forwardToVoiceMail = false;
    for (var index = 1; index < arguments.Count; index++)
    {
        var option = arguments[index];
        if (option == "--forward-to-voicemail")
        {
            forwardToVoiceMail = true;
            continue;
        }
        if (index + 1 >= arguments.Count)
        {
            error = $"Option '{option}' requires a value.";
            return false;
        }
        var value = arguments[++index];
        switch (option)
        {
            case "--partition":
                partition = value;
                break;
            case "--description":
                description = value;
                break;
            case "--css":
                css = value;
                break;
            case "--voicemail-profile":
                voicemailProfile = value;
                break;
            case "--forward-destination":
                forwardDestination = value;
                break;
            case "--forward-css":
                forwardCss = value;
                break;
            default:
                error = $"Unknown directory-number option '{option}'.";
                return false;
        }
    }
    if (forwardToVoiceMail && !string.IsNullOrWhiteSpace(forwardDestination))
    {
        error = "Use either --forward-to-voicemail or --forward-destination, not both.";
        return false;
    }
    if (!string.IsNullOrWhiteSpace(forwardCss) &&
        !forwardToVoiceMail &&
        string.IsNullOrWhiteSpace(forwardDestination))
    {
        error = "--forward-css requires --forward-destination or --forward-to-voicemail.";
        return false;
    }

    var callForwardAll = forwardToVoiceMail || !string.IsNullOrWhiteSpace(forwardDestination)
        ? new CucmCallForwardSettings(
            forwardToVoiceMail,
            Normalize(forwardCss),
            Destination: Normalize(forwardDestination))
        : null;
    request = new CucmDirectoryNumberCreateRequest(
        arguments[0],
        Normalize(partition),
        Normalize(description),
        Normalize(css),
        Normalize(voicemailProfile),
        callForwardAll);
    return true;
}

static IReadOnlyList<string> WizardArguments(string route, DnWizardState state) =>
    [
        "dn",
        route,
        state.Pattern,
        state.Description ?? string.Empty,
        state.RoutePartitionName ?? string.Empty,
        state.CallingSearchSpaceName ?? string.Empty,
        state.VoiceMailProfileName ?? string.Empty,
        state.CallPickupGroupName ?? string.Empty,
        state.ForwardDestination ?? string.Empty,
        state.ForwardCallingSearchSpaceName ?? string.Empty,
        state.ForwardToVoiceMail.ToString(),
    ];

static bool TryParseWizardState(
    IReadOnlyList<string> arguments,
    string route,
    out DnWizardState state)
{
    state = new DnWizardState(string.Empty);
    if (arguments.Count != 10 || arguments[0] != route)
    {
        return false;
    }
    state = new DnWizardState(
        arguments[1],
        Normalize(arguments[2]),
        Normalize(arguments[3]),
        Normalize(arguments[4]),
        Normalize(arguments[5]),
        Normalize(arguments[6]),
        Normalize(arguments[7]),
        Normalize(arguments[8]),
        bool.TryParse(arguments[9], out var forwardToVoiceMail) && forwardToVoiceMail);
    return true;
}

static bool TryParseWizardStateWithValue(
    IReadOnlyList<string> arguments,
    string route,
    out DnWizardState state,
    out string value)
{
    state = new DnWizardState(string.Empty);
    value = string.Empty;
    if (arguments.Count != 11 || !TryParseWizardState(arguments.Take(10).ToArray(), route, out state))
    {
        return false;
    }
    value = arguments[10];
    return !string.IsNullOrWhiteSpace(value);
}

// Same shape as TryParseWizardStateWithValue, but for continuations whose value is allowed to
// be blank (e.g. clearing a description), unlike a required field such as forward destination.
static bool TryParseWizardStateWithOptionalValue(
    IReadOnlyList<string> arguments,
    string route,
    out DnWizardState state,
    out string value)
{
    state = new DnWizardState(string.Empty);
    value = string.Empty;
    if (arguments.Count != 11 || !TryParseWizardState(arguments.Take(10).ToArray(), route, out state))
    {
        return false;
    }
    value = arguments[10];
    return true;
}

static string DirectoryNumberUsage() =>
        "Usage: vt cucm dn list [--max <count>] [--page-size <count>]\n" +
        "       vt cucm dn info <pattern> [--partition <name>]\n" +
        "       vt cucm dn edit <pattern> [--partition <name>]\n" +
        "       vt cucm dn delete <pattern> [--partition <name>]\n" +
        "       vt cucm dn add [<pattern> [--partition <name>] [--description <text>] " +
        "[--css <name>] [--voicemail-profile <name>] [--forward-destination <number>] " +
        "[--forward-css <name>] [--forward-to-voicemail]]";

static string DisplayPartition(string? partition) =>
    string.IsNullOrWhiteSpace(partition) ? "<None>" : Clean(partition);

static string? Normalize(string? value) =>
    string.IsNullOrWhiteSpace(value) ? null : value;

static string FormatProfile(PhoneConfigurationProfile profile) => profile switch
{
    PhoneConfigurationProfile.BasicRoom => "Basic room",
    PhoneConfigurationProfile.Classroom => "Classroom",
    PhoneConfigurationProfile.RoomRouting => "Room routing",
    _ => profile.ToString(),
};

static async Task<CucmService> CreateCucmAsync(ModuleContext context)
{
    var publisher = context.RequireConfiguration("publisher").Trim();
    if (!int.TryParse(context.RequireConfiguration("port"), out var port) ||
        port is < 1 or > 65535)
    {
        throw new InvalidOperationException("CUCM setting 'port' must be between 1 and 65535.");
    }
    var certificatePath = context.Configuration.GetValueOrDefault("trusted-certificate");
    var certificate = await TrustedCertificateLoader.LoadAsync(
        certificatePath,
        context.CancellationToken);
    var endpoint = new UriBuilder(Uri.UriSchemeHttps, publisher, port, "axl/").Uri.ToString();
    return new CucmService(new CucmServiceConfig(
        endpoint,
        context.RequireConfiguration("axl-version"),
        context.RequireSecret("AXL_USERNAME"),
        context.RequireSecret("AXL_PASSWORD"),
        certificate));
}

static async Task<VSharp.Cucm.Models.CucmPhone> RequirePhoneAsync(
    CucmService cucm,
    string phoneName,
    CancellationToken cancellationToken) =>
    await cucm.GetPhoneAsync(phoneName, cancellationToken) ??
        throw new InvalidOperationException($"CUCM phone '{phoneName}' was not found.");

static async Task<VSharp.Cucm.Models.CucmPhoneLineAppearance> RequireLineAsync(
    CucmService cucm,
    string phoneName,
    int lineIndex,
    CancellationToken cancellationToken)
{
    var phone = await RequirePhoneAsync(cucm, phoneName, cancellationToken);
    return phone.Lines.FirstOrDefault(line => line.Index == lineIndex) ??
        throw new InvalidOperationException(
            $"CUCM phone '{phoneName}' has no line appearance at index {lineIndex}.");
}

static bool TryParseListArguments(
    IReadOnlyList<string> arguments,
    out int? maxRecords,
    out int pageSize)
{
    maxRecords = null;
    pageSize = CucmService.DefaultPageSize;
    // A bare command (no arguments) is treated the same as an explicit "list".
    if (arguments.Count > 0 && arguments[0] != "list")
    {
        return false;
    }
    var startIndex = arguments.Count > 0 ? 1 : 0;
    for (var index = startIndex; index < arguments.Count; index++)
    {
        if (index + 1 >= arguments.Count ||
            !int.TryParse(arguments[index + 1], out var value) ||
            value <= 0)
        {
            return false;
        }
        switch (arguments[index])
        {
            case "--max":
                maxRecords = value;
                break;
            case "--page-size":
                pageSize = value;
                break;
            default:
                return false;
        }
        index++;
    }
    return true;
}

static bool IsExpected(Exception exception) =>
    exception is ArgumentException or
                 HttpRequestException or
                 IOException or
                 InvalidOperationException;

static string Clean(string? value) =>
    value?.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ') ?? string.Empty;

sealed record DnWizardState(
    string Pattern,
    string? Description = null,
    string? RoutePartitionName = null,
    string? CallingSearchSpaceName = null,
    string? VoiceMailProfileName = null,
    string? CallPickupGroupName = null,
    string? ForwardDestination = null,
    string? ForwardCallingSearchSpaceName = null,
    bool ForwardToVoiceMail = false)
{
    public CucmDirectoryNumberCreateRequest ToRequest()
    {
        var callForwardAll = ForwardToVoiceMail || !string.IsNullOrWhiteSpace(ForwardDestination)
            ? new CucmCallForwardSettings(
                ForwardToVoiceMail,
                ForwardCallingSearchSpaceName,
                Destination: ForwardDestination)
            : null;
        return new CucmDirectoryNumberCreateRequest(
            Pattern,
            RoutePartitionName,
            Description,
            CallingSearchSpaceName,
            VoiceMailProfileName,
            callForwardAll,
            CallPickupGroupName: CallPickupGroupName);
    }

    public CucmDirectoryNumberUpdateRequest ToUpdateRequest()
    {
        var callForwardAll = ForwardToVoiceMail || !string.IsNullOrWhiteSpace(ForwardDestination)
            ? new CucmCallForwardSettings(
                ForwardToVoiceMail,
                ForwardCallingSearchSpaceName,
                Destination: ForwardDestination)
            : null;
        return new CucmDirectoryNumberUpdateRequest(
            Pattern,
            RoutePartitionName,
            Description,
            CallingSearchSpaceName,
            VoiceMailProfileName,
            callForwardAll,
            CallPickupGroupName: CallPickupGroupName);
    }
}

sealed record PhoneWizardState(
    string Name,
    string? Description = null,
    string? Product = null,
    string? DevicePoolName = null,
    string? PhoneTemplateName = null,
    string? SecurityProfileName = null,
    string? OwnerUserName = null)
{
    public CucmPhoneCreateRequest ToCreateRequest() =>
        new(
            Name,
            Product ?? string.Empty,
            DevicePoolName ?? string.Empty,
            Description,
            PhoneTemplateName: PhoneTemplateName,
            SecurityProfileName: SecurityProfileName,
            OwnerUserName: OwnerUserName);
}

sealed record ProvisionWizardState(
    bool IsNewPhone,
    string PhoneName,
    string? Description = null,
    string? Product = null,
    string? DevicePoolName = null,
    string? PhoneTemplateName = null,
    string? SecurityProfileName = null,
    string? UserId = null,
    string? PreviousOwnerUserName = null);

sealed record PhoneExportRecord(
    string Name,
    string? Description,
    string? Product,
    string? Model,
    string? Protocol,
    string? Owner,
    string? DevicePool,
    string? PhoneTemplate,
    string? SecurityProfile,
    string Lines);

