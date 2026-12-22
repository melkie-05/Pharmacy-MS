using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Application.Abstractions
{
    public interface IOrganizationService
    {
        Task<Organization> GetOrganizationAsync(CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> SaveOrganizationAsync(Organization organization, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Branch>> GetBranchesAsync(CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> SaveBranchAsync(Branch branch, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Warehouse>> GetWarehousesAsync(Guid? branchId = null, CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> SaveWarehouseAsync(Warehouse warehouse, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<CashRegister>> GetCashRegistersAsync(Guid? branchId = null, CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> SaveCashRegisterAsync(CashRegister register, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Device>> GetDevicesAsync(Guid? branchId = null, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<TaxCode>> GetTaxCodesAsync(CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> SaveTaxCodeAsync(TaxCode taxCode, CancellationToken cancellationToken = default);
    }
}
