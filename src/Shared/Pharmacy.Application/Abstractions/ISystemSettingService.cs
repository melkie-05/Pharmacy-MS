using System;
using System.Threading;
using System.Threading.Tasks;

namespace Pharmacy.Application.Abstractions
{
    /// <summary>
    /// Manages configurable system and branch settings.
    /// </summary>
    public interface ISystemSettingService
    {
        Task<string> GetValueAsync(string key, string defaultValue = "", Guid? branchId = null, CancellationToken cancellationToken = default);

        Task SetValueAsync(
            string key,
            string value,
            string category = "General",
            string dataType = "String",
            string description = null,
            Guid? branchId = null,
            CancellationToken cancellationToken = default);
    }
}
