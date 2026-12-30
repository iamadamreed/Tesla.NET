namespace Tesla.Abstractions.Regions;

/// <summary>
/// Fleet API operating region. Tokens are audience-bound to a regional base URL.
/// </summary>
public enum TeslaRegion
{
    /// <summary>
    /// North America, Asia-Pacific (excluding China).
    /// </summary>
    NorthAmerica = 0,

    /// <summary>
    /// Europe, Middle East, and Africa.
    /// </summary>
    Europe = 1,

    /// <summary>
    /// China. Requires a separate application on developer.tesla.cn.
    /// </summary>
    China = 2,
}
