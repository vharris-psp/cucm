using System.Xml;
using VSharp.Cucm;
using VSharp.Cucm.Models;

internal static class DirectoryNumberLookup
{
    internal static string? ResolveRoutePartition(
        string? selectedPartition,
        string? configuredDefault) =>
        Normalize(selectedPartition) ?? Normalize(configuredDefault);

    internal static async Task<CucmDirectoryNumber?> GetForPhoneLineAsync(
        CucmService cucm,
        string pattern,
        string? routePartitionName,
        CucmPhone phone,
        int lineIndex,
        CancellationToken cancellationToken)
    {
        try
        {
            return await cucm.GetDirectoryNumberAsync(
                pattern,
                routePartitionName,
                cancellationToken);
        }
        catch (InvalidOperationException exception)
        {
            var matches = new List<CucmDirectoryNumber>();
            try
            {
                await foreach (var candidate in cucm.ListDirectoryNumbersAsync(
                    cancellationToken: cancellationToken,
                    routePartitionName: routePartitionName))
                {
                    if (string.Equals(candidate.Pattern, pattern, StringComparison.Ordinal))
                    {
                        matches.Add(candidate);
                    }
                }
            }
            catch (Exception diagnosticException) when (
                diagnosticException is HttpRequestException or IOException or XmlException ||
                diagnosticException is InvalidOperationException axlException &&
                axlException.Message.StartsWith("CUCM AXL ", StringComparison.Ordinal))
            {
                var failure = new InvalidOperationException(
                    FormatFailure(
                        pattern,
                        routePartitionName,
                        phone,
                        lineIndex,
                        matches,
                        exception.Message,
                        diagnosticException.Message),
                    exception);
                failure.Data["ListLineDiagnosticException"] = diagnosticException;
                throw failure;
            }

            throw new InvalidOperationException(
                FormatFailure(
                    pattern,
                    routePartitionName,
                    phone,
                    lineIndex,
                    matches,
                    exception.Message),
                exception);
        }
    }

    internal static string FormatFailure(
        string pattern,
        string? routePartitionName,
        CucmPhone phone,
        int lineIndex,
        IReadOnlyList<CucmDirectoryNumber> matches,
        string failure,
        string? diagnosticFailure = null)
    {
        var currentLine = phone.Lines.FirstOrDefault(line => line.Index == lineIndex);
        var requestedPartition = Display(routePartitionName);
        var phoneContext =
            $"Phone '{Display(phone.Name)}' (UUID '{Display(phone.Uuid)}') line {lineIndex} " +
            $"currently uses pattern '{Display(currentLine?.Pattern)}' in partition " +
            $"'{Display(currentLine?.RoutePartitionName)}'.";
        var matchContext = diagnosticFailure is not null
            ? $"CUCM listLine diagnostic failed: {diagnosticFailure}."
            : matches.Count == 0
            ? "CUCM listLine returned no exact matching DNs."
            : "CUCM exact matches: " + string.Join(
                "; ",
                matches.Select(match =>
                    $"pattern='{Display(match.Pattern)}', " +
                    $"partition='{Display(match.RoutePartitionName)}', " +
                    $"UUID='{Display(match.Uuid)}', " +
                    $"description='{Display(match.Description)}', " +
                    $"usage='{Display(match.Usage)}'")) + ".";

        return
            $"Unable to resolve DN pattern '{pattern}' in partition '{requestedPartition}'. " +
            $"{phoneContext} {matchContext} CUCM error: {failure}";
    }

    private static string Display(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "<none>" : value.Trim();

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
