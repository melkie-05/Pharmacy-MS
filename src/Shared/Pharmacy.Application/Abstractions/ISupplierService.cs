using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Application.Abstractions
{
    public interface ISupplierService
    {
        Task<IReadOnlyList<Supplier>> GetSuppliersAsync(string search = null, CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> SaveSupplierAsync(Supplier supplier, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<PurchaseOrder>> GetSupplierPurchaseHistoryAsync(Guid supplierId, CancellationToken cancellationToken = default);
    }
}
