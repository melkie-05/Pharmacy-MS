using System;
using System.Collections.Generic;

namespace Pharmacy.Contracts.Catalogue
{
    public sealed class ProductSummaryDto
    {
        public Guid Id { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string PrimaryBarcode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string GenericName { get; set; } = string.Empty;
        public string Strength { get; set; } = string.Empty;
        public string DosageFormName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string BaseUnitSymbol { get; set; } = string.Empty;
        public decimal CostPrice { get; set; }
        public decimal RetailPrice { get; set; }
        public string TaxCode { get; set; } = string.Empty;
        public string PrescriptionClass { get; set; } = "OTC";
        public bool IsControlled { get; set; }
        public string Status { get; set; } = "Active";
    }

    public sealed class SaveProductRequest
    {
        public Guid? Id { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string PrimaryBarcode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public Guid CategoryId { get; set; }
        public bool IsMedicine { get; set; } = true;
        public string Status { get; set; } = "Active";
        public string Description { get; set; } = string.Empty;

        public string GenericName { get; set; } = string.Empty;
        public string ActiveIngredient { get; set; } = string.Empty;
        public string Strength { get; set; } = string.Empty;
        public Guid? DosageFormId { get; set; }
        public string RouteOfAdministration { get; set; } = string.Empty;
        public Guid? ManufacturerId { get; set; }
        public string PrescriptionClass { get; set; } = "OTC";
        public string StorageConditions { get; set; } = string.Empty;

        public Guid BaseUnitId { get; set; }
        public Guid PurchaseUnitId { get; set; }
        public Guid SaleUnitId { get; set; }
        public decimal PurchaseToBaseFactor { get; set; } = 1m;
        public decimal SaleToBaseFactor { get; set; } = 1m;
        public IReadOnlyList<string> AdditionalBarcodes { get; set; } = Array.Empty<string>();

        public decimal CostPrice { get; set; }
        public decimal RetailPrice { get; set; }
        public Guid? TaxCodeId { get; set; }

        public bool TrackBatch { get; set; } = true;
        public bool TrackExpiry { get; set; } = true;
        public bool AllowNegativeStock { get; set; }
        public decimal ReorderLevel { get; set; } = 10m;
        public decimal MaxStockLevel { get; set; } = 1000m;
        public Guid? DefaultWarehouseId { get; set; }

        public string RegistrationNumber { get; set; } = string.Empty;
        public bool IsColdChain { get; set; }
        public bool IsControlled { get; set; }
        public string ControlledSchedule { get; set; } = string.Empty;
    }
}
