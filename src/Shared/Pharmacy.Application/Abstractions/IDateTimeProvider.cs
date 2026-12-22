using System;

namespace Pharmacy.Application.Abstractions
{
    /// <summary>
    /// Provides canonical UTC timestamps for domain and application services.
    /// </summary>
    public interface IDateTimeProvider
    {
        DateTime UtcNow { get; }
    }
}
