using System.ComponentModel.DataAnnotations;

namespace Store.Data.Caching;

public sealed class CacheOptions
{
    public const string SectionName = "Cache";

    /// <summary>How long product data stays cached, unless a write clears it sooner.</summary>
    [Range(1, 86400)]
    public int ExpirationSeconds { get; set; } = 60;
}
