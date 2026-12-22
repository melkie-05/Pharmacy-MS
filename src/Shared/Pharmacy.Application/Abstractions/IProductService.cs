using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Pharmacy.Contracts.Catalogue;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Application.Abstractions
{
    public interface IProductService
    {
        Task<IReadOnlyList<ProductSummaryDto>> GetProductsAsync(
            string search = null,
            Guid? categoryId = null,
            string statusFilter = null,
            CancellationToken cancellationToken = default);

        Task<Product> GetProductByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error, Guid? ProductId)> SaveProductAsync(SaveProductRequest request, CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> DeactivateProductAsync(Guid id, string reason, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ProductCategory>> GetCategoriesAsync(CancellationToken cancellationToken = default);
        Task<(bool Succeeded, string Error)> SaveCategoryAsync(ProductCategory category, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<Unit>> GetUnitsAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<Manufacturer>> GetManufacturersAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<DosageForm>> GetDosageFormsAsync(CancellationToken cancellationToken = default);

        decimal ConvertToBaseUnits(decimal quantity, decimal conversionFactor);
    }
}
