using System;
using System.Collections.Generic;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class Product : BaseEntity
    {
        // General
        public string Sku { get; set; } = string.Empty;
        public string PrimaryBarcode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public Guid CategoryId { get; set; }
        public ProductCategory Category { get; set; }
        public bool IsMedicine { get; set; } = true;
        public string Status { get; set; } = "Active";
        public string Description { get; set; } = string.Empty;
        public string ImagePath { get; set; } = string.Empty;

        // Medicine Details
        public string GenericName { get; set; } = string.Empty;
        public string ActiveIngredient { get; set; } = string.Empty;
        public string Strength { get; set; } = string.Empty;
        public Guid? DosageFormId { get; set; }
        public DosageForm DosageForm { get; set; }
        public string RouteOfAdministration { get; set; } = string.Empty;
        public Guid? ManufacturerId { get; set; }
        public Manufacturer Manufacturer { get; set; }
        public string PrescriptionClass { get; set; } = "OTC";
        public string StorageConditions { get; set; } = string.Empty;

        // Packaging & Units
        public Guid BaseUnitId { get; set; }
        public Unit BaseUnit { get; set; }
        public Guid PurchaseUnitId { get; set; }
        public Unit PurchaseUnit { get; set; }
        public Guid SaleUnitId { get; set; }
        public Unit SaleUnit { get; set; }
        public decimal PurchaseToBaseFactor { get; set; } = 1m;
        public decimal SaleToBaseFactor { get; set; } = 1m;

        // Pricing & Tax
        public decimal CostPrice { get; set; }
        public decimal RetailPrice { get; set; }
        public Guid? TaxCodeId { get; set; }
        public TaxCode TaxCode { get; set; }

        // Inventory Rules
        public bool TrackBatch { get; set; } = true;
        public bool TrackExpiry { get; set; } = true;
        public bool AllowNegativeStock { get; set; }
        public decimal ReorderLevel { get; set; } = 10m;
        public decimal MaxStockLevel { get; set; } = 1000m;
        public Guid? DefaultWarehouseId { get; set; }

        // Regulatory
        public string RegistrationNumber { get; set; } = string.Empty;
        public bool IsColdChain { get; set; }
        public bool IsControlled { get; set; }
        public string ControlledSchedule { get; set; } = string.Empty;

        public ICollection<ProductBarcode> Barcodes { get; set; } = new List<ProductBarcode>();
        public ICollection<UnitConversion> UnitConversions { get; set; } = new List<UnitConversion>();
        public ICollection<ProductAttachment> Attachments { get; set; } = new List<ProductAttachment>();
    }
}
