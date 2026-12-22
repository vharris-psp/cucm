using System.Text.Json;

// Invokes the module entry point with '--vt-module-describe' and inspects the declared settings,
// which drive what 'vt module configure' forces the user to enter.
public sealed class ModuleDescriptorTests
{
    [Theory]
    [InlineData("classroom-room-line-template")]
    [InlineData("classroom-user-line-template")]
    public void DeprecatedClassroomLineTemplateSettingsAreOptional(string name)
    {
        var setting = ReadSetting(name);

        Assert.False(setting.GetProperty("required").GetBoolean());
        Assert.False(setting.TryGetProperty("defaultValue", out _));
        Assert.StartsWith("Deprecated:", setting.GetProperty("description").GetString());
    }

    [Fact]
    public void LegacyBuildingPatternsSettingIsOptionalWithEmptyObjectDefault()
    {
        var setting = ReadSetting("building-patterns");

        Assert.False(setting.GetProperty("required").GetBoolean());
        Assert.Equal("{}", setting.GetProperty("defaultValue").GetString());
    }

    private static JsonElement ReadSetting(string name)
    {
        var entryPoint = typeof(BuildingProfileStore).Assembly.EntryPoint!;
        var originalOut = Console.Out;
        using var output = new StringWriter();
        try
        {
            Console.SetOut(output);
            var exitCode = entryPoint.Invoke(null, [new[] { "--vt-module-describe" }]);
            Assert.Equal(0, exitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }

        using var document = JsonDocument.Parse(output.ToString());
        return document.RootElement
            .GetProperty("configuration")
            .EnumerateArray()
            .Single(setting => setting.GetProperty("name").GetString() == name)
            .Clone();
    }
}
