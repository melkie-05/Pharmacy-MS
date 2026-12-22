using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Application.Abstractions
{
    public interface IAuditService
    {
        Task LogAsync(
            string action,
            string entityName,
            string entityId,
            string beforeValuesJson = null,
            string afterValuesJson = null,
            string reason = null,
            string referenceTransaction = null,
            Guid? branchId = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<AuditLog>> GetLogsAsync(
            string search = null,
            string actionFilter = null,
            int maxRows = 250,
            CancellationToken cancellationToken = default);
    }
}
