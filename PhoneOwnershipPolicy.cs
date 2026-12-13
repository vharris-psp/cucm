internal static class PhoneOwnershipPolicy
{
    internal static bool IsReplacement(string? currentOwner, string targetOwner) =>
        !string.IsNullOrWhiteSpace(currentOwner) &&
        !currentOwner.Equals(targetOwner, StringComparison.OrdinalIgnoreCase);

    internal static string ReviewTitle(
        string defaultTitle,
        string? currentOwner,
        string targetOwner) =>
        IsReplacement(currentOwner, targetOwner)
            ? $"Confirm ownership replacement: '{currentOwner}' to '{targetOwner}'"
            : defaultTitle;

    internal static string ActionLabel(string? currentOwner, string targetOwner)
    {
        if (string.IsNullOrWhiteSpace(currentOwner))
        {
            return "Set new owner";
        }

        return currentOwner.Equals(targetOwner, StringComparison.OrdinalIgnoreCase)
            ? "Keep current owner"
            : $"Replace '{currentOwner}'";
    }
}
