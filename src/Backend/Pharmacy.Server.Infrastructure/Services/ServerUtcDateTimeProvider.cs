using Pharmacy.Application.Abstractions;

namespace Pharmacy.Server.Infrastructure.Services;

public sealed class ServerUtcDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
