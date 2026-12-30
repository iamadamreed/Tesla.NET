using System.Diagnostics.CodeAnalysis;

namespace Tesla.Abstractions.Identifiers;

/// <summary>
/// Validates Tesla identifiers used on Fleet API paths.
/// </summary>
public static class IdentifierGuard
{
    /// <summary>
    /// Tesla VINs are exactly 17 characters.
    /// </summary>
    public const int VinLength = 17;

    /// <summary>
    /// Returns whether <paramref name="value"/> is a 17-character VIN using the Tesla/ISO character set.
    /// </summary>
    /// <param name="value">The candidate VIN.</param>
    /// <returns><see langword="true"/> when the value is a valid VIN.</returns>
    public static bool IsValidVin([NotNullWhen(true)] string? value)
    {
        if (value is null || value.Length != VinLength)
        {
            return false;
        }

        foreach (char c in value)
        {
            if (!IsVinChar(c))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Validates a VIN and returns the uppercase form.
    /// </summary>
    /// <param name="value">The candidate VIN.</param>
    /// <param name="paramName">The parameter name used in exception messages.</param>
    /// <returns>The uppercase VIN.</returns>
    /// <exception cref="ArgumentException">Thrown when the VIN is invalid.</exception>
    public static string ValidateVin(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("VIN must be a 17-character identifier.", paramName);
        }

        string normalized = value.Trim().ToUpperInvariant();
        if (!IsValidVin(normalized))
        {
            throw new ArgumentException("VIN must be 17 characters from the ISO 3779 alphabet (A-H, J-N, P, R-Z, 0-9).", paramName);
        }

        return normalized;
    }

    private static bool IsVinChar(char c) =>
        c is (>= '0' and <= '9')
        or (>= 'A' and <= 'H')
        or (>= 'J' and <= 'N')
        or 'P'
        or (>= 'R' and <= 'Z');
}
