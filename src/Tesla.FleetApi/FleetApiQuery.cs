using System.Globalization;
using System.Text;

namespace Tesla.FleetApi;

/// <summary>
/// Builds Fleet API query strings.
/// </summary>
internal static class FleetApiQuery
{
    /// <summary>
    /// Appends non-empty query pairs to <paramref name="path"/>.
    /// </summary>
    public static string Append(string path, params (string Key, string? Value)[] pairs)
    {
        StringBuilder query = new();
        foreach ((string key, string? value) in pairs)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            query.Append(query.Length == 0 ? '?' : '&');
            query.Append(Uri.EscapeDataString(key));
            query.Append('=');
            query.Append(Uri.EscapeDataString(value));
        }

        return query.Length == 0 ? path : path + query;
    }

    /// <summary>Formats an optional integer query value.</summary>
    public static string? Format(int? value) =>
        value is int number ? number.ToString(CultureInfo.InvariantCulture) : null;

    /// <summary>Formats an optional boolean query value as <c>true</c> or <c>false</c>.</summary>
    public static string? Format(bool? value) =>
        value is bool flag ? (flag ? "true" : "false") : null;
}
