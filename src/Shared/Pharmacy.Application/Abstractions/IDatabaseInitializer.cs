using System.Threading;
using System.Threading.Tasks;

namespace Pharmacy.Application.Abstractions
{
    /// <summary>
    /// Applies pending database migrations and ensures required baseline seed data exists.
    /// </summary>
    public interface IDatabaseInitializer
    {
        Task InitializeAsync(CancellationToken cancellationToken = default);
    }
}
