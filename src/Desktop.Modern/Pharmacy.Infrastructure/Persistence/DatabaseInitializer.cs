using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Pharmacy.Application.Abstractions;
using Pharmacy.Application.Security;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Infrastructure.Persistence;

public sealed class DatabaseInitializer : IDatabaseInitializer
{
    private readonly PharmacyDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(
        PharmacyDbContext dbContext,
        IPasswordHasher passwordHasher,
        ILogger<DatabaseInitializer> logger)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Applying pending database migrations...");
        await _dbContext.Database.MigrateAsync(cancellationToken);

        await _dbContext.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", cancellationToken);
        await _dbContext.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys=ON;", cancellationToken);

        await SeedDefaultSettingsAsync(cancellationToken);
        await SeedOrganizationAndTaxAsync(cancellationToken);
        await SeedCatalogueMasterDataAsync(cancellationToken);
        await SeedPermissionsAndRolesAsync(cancellationToken);
        await SeedDefaultAdminUserAsync(cancellationToken);
        await SeedDemoOperationalDataAsync(cancellationToken);

        _logger.LogInformation("Database initialization completed.");
    }

    private async Task SeedDemoOperationalDataAsync(CancellationToken cancellationToken)
    {
        if (await _dbContext.Products.AnyAsync(cancellationToken))
        {
            return;
        }

        var branch = await _dbContext.Branches.FirstOrDefaultAsync(cancellationToken);
        var warehouse = await _dbContext.Warehouses.FirstOrDefaultAsync(cancellationToken);
        var register = await _dbContext.CashRegisters.FirstOrDefaultAsync(cancellationToken);
        var adminUser = await _dbContext.Users.FirstOrDefaultAsync(cancellationToken);
        if (branch is null || warehouse is null || register is null) return;

        var categories = await _dbContext.ProductCategories.ToDictionaryAsync(c => c.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var units = await _dbContext.Units.ToDictionaryAsync(u => u.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var forms = await _dbContext.DosageForms.ToDictionaryAsync(f => f.Name, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var taxExempt = await _dbContext.TaxCodes.FirstOrDefaultAsync(t => t.Code == "EXEMPT", cancellationToken);
        var taxVat15 = await _dbContext.TaxCodes.FirstOrDefaultAsync(t => t.Code == "VAT15", cancellationToken);

        var tab = units["TAB"].Id;
        var cap = units["CAP"].Id;
        var str = units["STR"].Id;
        var vial = units["VIAL"].Id;
        var btl = units["BTL"].Id;

        var now = DateTime.UtcNow;

        // 1. Seed Suppliers
        var sup1 = new Supplier { Code = "SUP-EPHARM", Name = "EPHARM Distribution PLC", ContactPerson = "Dawit Bekele", Phone = "+251 11 442 1000", Email = "sales@epharm.et", Address = "Addis Ababa, Nifas Silk", Tin = "0001234567", PaymentTermsDays = 30, OutstandingBalance = 13500m, Status = "Active" };
        var sup2 = new Supplier { Code = "SUP-PHARMA", Name = "Pharma Supplies Ethiopia", ContactPerson = "Sara Tadesse", Phone = "+251 91 122 3344", Email = "orders@pharmasupplies.et", Address = "Bole Sub-city, Addis Ababa", Tin = "0007654321", PaymentTermsDays = 45, OutstandingBalance = 0m, Status = "Active" };
        var sup3 = new Supplier { Code = "SUP-ADDIS", Name = "Addis Medics Import", ContactPerson = "Yonas Girma", Phone = "+251 91 155 6677", Email = "info@addismedics.et", Address = "Kirkos, Addis Ababa", Tin = "0009988776", PaymentTermsDays = 15, OutstandingBalance = 0m, Status = "Active" };
        await _dbContext.Suppliers.AddRangeAsync(new[] { sup1, sup2, sup3 }, cancellationToken);

        // 2. Seed 10 Realistic Products
        var products = new[]
        {
            new Product { Sku = "AMX-500", PrimaryBarcode = "629100100001", Name = "Amoxicillin 500mg", GenericName = "Amoxicillin", ActiveIngredient = "Amoxicillin Trihydrate", Strength = "500mg", CategoryId = categories["ANTIBIOTICS"].Id, DosageFormId = forms["Capsule"].Id, BaseUnitId = cap, PurchaseUnitId = str, SaleUnitId = cap, PurchaseToBaseFactor = 10m, CostPrice = 8.50m, RetailPrice = 14.00m, TaxCodeId = taxExempt?.Id, PrescriptionClass = "PrescriptionOnly", ReorderLevel = 50m, DefaultWarehouseId = warehouse.Id },
            new Product { Sku = "PAR-500", PrimaryBarcode = "629100100002", Name = "Paracetamol 500mg", GenericName = "Paracetamol", ActiveIngredient = "Acetaminophen", Strength = "500mg", CategoryId = categories["ANALGESICS"].Id, DosageFormId = forms["Tablet"].Id, BaseUnitId = tab, PurchaseUnitId = str, SaleUnitId = tab, PurchaseToBaseFactor = 10m, CostPrice = 3.00m, RetailPrice = 5.50m, TaxCodeId = taxExempt?.Id, PrescriptionClass = "OTC", ReorderLevel = 100m, DefaultWarehouseId = warehouse.Id },
            new Product { Sku = "MET-850", PrimaryBarcode = "629100100003", Name = "Metformin 850mg", GenericName = "Metformin HCl", ActiveIngredient = "Metformin", Strength = "850mg", CategoryId = categories["DIABETES"].Id, DosageFormId = forms["Tablet"].Id, BaseUnitId = tab, PurchaseUnitId = str, SaleUnitId = tab, PurchaseToBaseFactor = 10m, CostPrice = 6.00m, RetailPrice = 10.50m, TaxCodeId = taxExempt?.Id, PrescriptionClass = "PrescriptionOnly", ReorderLevel = 40m, DefaultWarehouseId = warehouse.Id },
            new Product { Sku = "CEF-1G", PrimaryBarcode = "629100100004", Name = "Ceftriaxone 1g Inj", GenericName = "Ceftriaxone", ActiveIngredient = "Ceftriaxone Sodium", Strength = "1g", CategoryId = categories["ANTIBIOTICS"].Id, DosageFormId = forms["Injection"].Id, BaseUnitId = vial, PurchaseUnitId = vial, SaleUnitId = vial, PurchaseToBaseFactor = 1m, CostPrice = 42.00m, RetailPrice = 68.00m, TaxCodeId = taxExempt?.Id, PrescriptionClass = "PrescriptionOnly", ReorderLevel = 20m, DefaultWarehouseId = warehouse.Id },
            new Product { Sku = "IBU-400", PrimaryBarcode = "629100100005", Name = "Ibuprofen 400mg", GenericName = "Ibuprofen", ActiveIngredient = "Ibuprofen", Strength = "400mg", CategoryId = categories["ANALGESICS"].Id, DosageFormId = forms["Tablet"].Id, BaseUnitId = tab, PurchaseUnitId = str, SaleUnitId = tab, PurchaseToBaseFactor = 10m, CostPrice = 4.20m, RetailPrice = 7.50m, TaxCodeId = taxExempt?.Id, PrescriptionClass = "OTC", ReorderLevel = 60m, DefaultWarehouseId = warehouse.Id },
            new Product { Sku = "OME-20", PrimaryBarcode = "629100100006", Name = "Omeprazole 20mg", GenericName = "Omeprazole", ActiveIngredient = "Omeprazole", Strength = "20mg", CategoryId = categories["GASTRO"].Id, DosageFormId = forms["Capsule"].Id, BaseUnitId = cap, PurchaseUnitId = str, SaleUnitId = cap, PurchaseToBaseFactor = 10m, CostPrice = 7.00m, RetailPrice = 12.00m, TaxCodeId = taxExempt?.Id, PrescriptionClass = "OTC", ReorderLevel = 40m, DefaultWarehouseId = warehouse.Id },
            new Product { Sku = "VIT-C500", PrimaryBarcode = "629100100007", Name = "Vitamin C 500mg", GenericName = "Ascorbic Acid", ActiveIngredient = "Vitamin C", Strength = "500mg", CategoryId = categories["VITAMINS"].Id, DosageFormId = forms["Tablet"].Id, BaseUnitId = tab, PurchaseUnitId = str, SaleUnitId = tab, PurchaseToBaseFactor = 10m, CostPrice = 4.50m, RetailPrice = 8.00m, TaxCodeId = taxVat15?.Id, PrescriptionClass = "OTC", ReorderLevel = 50m, DefaultWarehouseId = warehouse.Id },
            new Product { Sku = "AZI-500", PrimaryBarcode = "629100100008", Name = "Azithromycin 500mg", GenericName = "Azithromycin", ActiveIngredient = "Azithromycin Dihydrate", Strength = "500mg", CategoryId = categories["ANTIBIOTICS"].Id, DosageFormId = forms["Tablet"].Id, BaseUnitId = tab, PurchaseUnitId = str, SaleUnitId = tab, PurchaseToBaseFactor = 3m, CostPrice = 22.00m, RetailPrice = 36.00m, TaxCodeId = taxExempt?.Id, PrescriptionClass = "PrescriptionOnly", ReorderLevel = 30m, DefaultWarehouseId = warehouse.Id },
            new Product { Sku = "TRA-50", PrimaryBarcode = "629100100009", Name = "Tramadol 50mg", GenericName = "Tramadol HCl", ActiveIngredient = "Tramadol", Strength = "50mg", CategoryId = categories["ANALGESICS"].Id, DosageFormId = forms["Capsule"].Id, BaseUnitId = cap, PurchaseUnitId = str, SaleUnitId = cap, PurchaseToBaseFactor = 10m, CostPrice = 12.00m, RetailPrice = 20.00m, TaxCodeId = taxExempt?.Id, PrescriptionClass = "Controlled", IsControlled = true, ControlledSchedule = "Schedule II", ReorderLevel = 20m, DefaultWarehouseId = warehouse.Id },
            new Product { Sku = "INS-GLA", PrimaryBarcode = "629100100010", Name = "Insulin Glargine 100IU/ml", GenericName = "Insulin Glargine", ActiveIngredient = "Insulin Glargine", Strength = "100IU/ml", CategoryId = categories["DIABETES"].Id, DosageFormId = forms["Injection"].Id, BaseUnitId = btl, PurchaseUnitId = btl, SaleUnitId = btl, PurchaseToBaseFactor = 1m, CostPrice = 420.00m, RetailPrice = 560.00m, TaxCodeId = taxExempt?.Id, PrescriptionClass = "PrescriptionOnly", IsColdChain = true, StorageConditions = "2°C to 8°C Refrigerated", ReorderLevel = 10m, DefaultWarehouseId = warehouse.Id }
        };
        await _dbContext.Products.AddRangeAsync(products, cancellationToken);

        // 3. Seed Batches, Stock Balances & Initial Movements (including near-expiry & low stock for alerts)
        var batches = new List<ProductBatch>();
        var balances = new List<StockBalance>();
        var movements = new List<StockMovement>();

        var stockSpecs = new (Product Product, string BatchNo, DateTime Expiry, decimal Qty)[]
        {
            (products[0], "AMX2026-045", now.AddDays(14), 120m),   // Near expiry!
            (products[0], "AMX2028-101", now.AddYears(2), 300m),
            (products[1], "PAR2027-078", now.AddMonths(8), 450m),
            (products[2], "MET2026-112", now.AddDays(22), 80m),    // Near expiry!
            (products[3], "CEF2027-067", now.AddMonths(14), 60m),
            (products[4], "IBU2028-009", now.AddYears(2), 250m),
            (products[5], "OME2027-033", now.AddMonths(10), 180m),
            (products[6], "VIT2027-019", now.AddMonths(12), 15m),  // Low stock!
            (products[7], "AZI2028-055", now.AddYears(2), 90m),
            (products[8], "TRA2027-001", now.AddMonths(16), 50m),
            (products[9], "INS2027-012", now.AddMonths(9), 25m)
        };

        foreach (var spec in stockSpecs)
        {
            var batch = new ProductBatch
            {
                ProductId = spec.Product.Id,
                BatchNumber = spec.BatchNo,
                ExpiryDateUtc = spec.Expiry,
                SupplierId = sup1.Id,
                UnitCost = spec.Product.CostPrice,
                Status = "Active",
                ReceivedAtUtc = now.AddDays(-7)
            };
            batches.Add(batch);

            balances.Add(new StockBalance
            {
                BranchId = branch.Id,
                WarehouseId = warehouse.Id,
                ProductId = spec.Product.Id,
                BatchId = batch.Id,
                OnHandQuantity = spec.Qty
            });

            movements.Add(new StockMovement
            {
                BranchId = branch.Id,
                WarehouseId = warehouse.Id,
                ProductId = spec.Product.Id,
                BatchId = batch.Id,
                MovementType = "OpeningBalance",
                QuantityDelta = spec.Qty,
                UnitCost = spec.Product.CostPrice,
                ReferenceDocument = "INIT-DEMO-001",
                Reason = "Initial pharmacy stock setup",
                ActorId = adminUser?.Id,
                DeviceName = Environment.MachineName,
                OccurredAtUtc = now.AddDays(-7)
            });
        }

        await _dbContext.ProductBatches.AddRangeAsync(batches, cancellationToken);
        await _dbContext.StockBalances.AddRangeAsync(balances, cancellationToken);
        await _dbContext.StockMovements.AddRangeAsync(movements, cancellationToken);

        // 4. Seed Customers / Patients
        var cust1 = new Customer { Code = "CUST-0001", FullName = "Abebe Kebede", Phone = "+251 91 123 4567", CustomerType = "Retail", Address = "Bole, Addis Ababa", ConsentGiven = true };
        var cust2 = new Customer { Code = "CUST-0002", FullName = "Mekdes Alemu", Phone = "+251 91 234 5678", CustomerType = "Patient", Address = "Yeka, Addis Ababa", ConsentGiven = true };
        var cust3 = new Customer { Code = "CUST-0003", FullName = "Fitsum Tadesse", Phone = "+251 91 345 6789", CustomerType = "Patient", Address = "Kirkos, Addis Ababa", ConsentGiven = true };
        await _dbContext.Customers.AddRangeAsync(new[] { cust1, cust2, cust3 }, cancellationToken);

        // 5. Seed Open Cash Shift & Sample Sales Today
        var shift = new CashShift
        {
            ShiftNumber = $"SHF-{now:yyyyMMdd}-0001",
            BranchId = branch.Id,
            RegisterId = register.Id,
            CashierId = adminUser?.Id ?? Guid.Empty,
            CashierName = adminUser?.FullName ?? "System Administrator",
            OpenedAtUtc = now.AddHours(-3),
            Status = "Open",
            OpeningFloat = 2000.00m,
            TotalCashSales = 1360.00m,
            TotalNonCashSales = 680.00m,
            ExpectedCash = 3360.00m
        };
        await _dbContext.CashShifts.AddAsync(shift, cancellationToken);

        var sale1 = new Sale
        {
            InvoiceNumber = $"INV-{now:yyyyMMdd}-00001",
            BranchId = branch.Id,
            WarehouseId = warehouse.Id,
            RegisterId = register.Id,
            CashShiftId = shift.Id,
            CashierId = adminUser?.Id ?? Guid.Empty,
            CashierName = adminUser?.FullName ?? "System Administrator",
            CustomerId = cust1.Id,
            Subtotal = 1360.00m,
            GrandTotal = 1360.00m,
            CurrencyCode = "ETB",
            SoldAtUtc = now.AddHours(-2),
            Lines = new List<SaleLine>
            {
                new() { ProductId = products[3].Id, ProductName = products[3].Name, Quantity = 20m, UnitPrice = 68.00m, UnitCost = 42.00m, TaxCode = "EXEMPT", LineTotal = 1360.00m }
            },
            Payments = new List<Payment>
            {
                new() { PaymentMethod = "Cash", Amount = 1360.00m, Status = "Settled", PaidAtUtc = now.AddHours(-2) }
            }
        };

        var sale2 = new Sale
        {
            InvoiceNumber = $"INV-{now:yyyyMMdd}-00002",
            BranchId = branch.Id,
            WarehouseId = warehouse.Id,
            RegisterId = register.Id,
            CashShiftId = shift.Id,
            CashierId = adminUser?.Id ?? Guid.Empty,
            CashierName = adminUser?.FullName ?? "System Administrator",
            CustomerId = cust2.Id,
            Subtotal = 680.00m,
            GrandTotal = 680.00m,
            CurrencyCode = "ETB",
            SoldAtUtc = now.AddHours(-1),
            Lines = new List<SaleLine>
            {
                new() { ProductId = products[0].Id, ProductName = products[0].Name, Quantity = 20m, UnitPrice = 14.00m, UnitCost = 8.50m, TaxCode = "EXEMPT", LineTotal = 280.00m },
                new() { ProductId = products[8].Id, ProductName = products[8].Name, Quantity = 20m, UnitPrice = 20.00m, UnitCost = 12.00m, TaxCode = "EXEMPT", LineTotal = 400.00m }
            },
            Payments = new List<Payment>
            {
                new() { PaymentMethod = "Telebirr", Amount = 680.00m, ReferenceNumber = "TB-984512", Status = "Settled", PaidAtUtc = now.AddHours(-1) }
            }
        };
        await _dbContext.Sales.AddRangeAsync(new[] { sale1, sale2 }, cancellationToken);

        // 6. Seed Sample Prescription & Controlled Register Entry
        var rx = new Prescription
        {
            PrescriptionNumber = $"RX-{now:yyyyMMdd}-0001",
            CustomerId = cust2.Id,
            PrescriberName = "Dr. Selamawit Desta",
            PrescriberLicense = "MOH-ET-4412",
            FacilityName = "Tikur Anbessa Clinic",
            PrescribedDateUtc = now.AddHours(-4),
            Status = "Pending",
            Lines = new List<PrescriptionLine>
            {
                new() { ProductId = products[0].Id, PrescribedQuantity = 21m, Directions = "1 capsule every 8 hours for 7 days" }
            }
        };
        await _dbContext.Prescriptions.AddAsync(rx, cancellationToken);

        await _dbContext.ControlledMedicineRegisterEntries.AddAsync(new ControlledMedicineRegisterEntry
        {
            BranchId = branch.Id,
            ProductId = products[8].Id,
            BatchId = batches[9].Id,
            EntryType = "Opening",
            QuantityChange = 50m,
            BalanceAfter = 50m,
            ReferenceDocument = "INIT-DEMO-001",
            PharmacistUsername = adminUser?.Username ?? "admin",
            Notes = "Initial controlled medicine register balance",
            OccurredAtUtc = now.AddDays(-7)
        }, cancellationToken);

        // 7. Seed Sample Purchase Order & Notifications
        var po = new PurchaseOrder
        {
            OrderNumber = $"PO-{now:yyyyMMdd}-0001",
            SupplierId = sup1.Id,
            BranchId = branch.Id,
            WarehouseId = warehouse.Id,
            OrderDateUtc = now.AddDays(-1),
            ExpectedDateUtc = now.AddDays(3),
            Status = "Approved",
            Subtotal = 13500m,
            GrandTotal = 13500m,
            Notes = "Monthly antibiotic & analgesic replenishment",
            Lines = new List<PurchaseOrderLine>
            {
                new() { ProductId = products[0].Id, OrderedQuantity = 100m, UnitCost = 85.00m, LineTotal = 8500m },
                new() { ProductId = products[1].Id, OrderedQuantity = 100m, UnitCost = 50.00m, LineTotal = 5000m }
            }
        };
        await _dbContext.PurchaseOrders.AddAsync(po, cancellationToken);

        await _dbContext.AppNotifications.AddRangeAsync(new[]
        {
            new AppNotification { Title = "Near-Expiry Alert", Message = "Amoxicillin 500mg (AMX2026-045) expires in 14 days.", Severity = "Warning", Category = "Expiry", OccurredAtUtc = now },
            new AppNotification { Title = "Low Stock Alert", Message = "Vitamin C 500mg is below reorder level (15 left vs 50 reorder).", Severity = "Warning", Category = "Inventory", OccurredAtUtc = now }
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded comprehensive Ethiopian pharmacy demo data.");
    }

    private async Task SeedCatalogueMasterDataAsync(CancellationToken cancellationToken)
    {
        if (!await _dbContext.ProductCategories.AnyAsync(cancellationToken))
        {
            await _dbContext.ProductCategories.AddRangeAsync(new[]
            {
                new ProductCategory { Code = "ANALGESICS", Name = "Analgesics & Antipyretics", IsMedicineCategory = true },
                new ProductCategory { Code = "ANTIBIOTICS", Name = "Antibiotics & Antimicrobials", IsMedicineCategory = true },
                new ProductCategory { Code = "CARDIO", Name = "Cardiovascular", IsMedicineCategory = true },
                new ProductCategory { Code = "DIABETES", Name = "Diabetes & Endocrine", IsMedicineCategory = true },
                new ProductCategory { Code = "GASTRO", Name = "Gastrointestinal", IsMedicineCategory = true },
                new ProductCategory { Code = "VITAMINS", Name = "Vitamins & Supplements", IsMedicineCategory = true },
                new ProductCategory { Code = "DEVICES", Name = "Medical Devices & Diagnostics", IsMedicineCategory = false },
                new ProductCategory { Code = "PERSONAL", Name = "Personal Care & Cosmetics", IsMedicineCategory = false }
            }, cancellationToken);
        }

        if (!await _dbContext.Units.AnyAsync(cancellationToken))
        {
            await _dbContext.Units.AddRangeAsync(new[]
            {
                new Unit { Code = "TAB", Name = "Tablet", Symbol = "tab" },
                new Unit { Code = "CAP", Name = "Capsule", Symbol = "cap" },
                new Unit { Code = "STR", Name = "Strip (10s)", Symbol = "strip" },
                new Unit { Code = "BOX", Name = "Box", Symbol = "box" },
                new Unit { Code = "BTL", Name = "Bottle", Symbol = "btl" },
                new Unit { Code = "VIAL", Name = "Vial", Symbol = "vial" },
                new Unit { Code = "AMP", Name = "Ampoule", Symbol = "amp" },
                new Unit { Code = "TUBE", Name = "Tube", Symbol = "tube" },
                new Unit { Code = "PCS", Name = "Piece", Symbol = "pcs" }
            }, cancellationToken);
        }

        if (!await _dbContext.DosageForms.AnyAsync(cancellationToken))
        {
            await _dbContext.DosageForms.AddRangeAsync(new[]
            {
                new DosageForm { Name = "Tablet", DefaultRoute = "Oral" },
                new DosageForm { Name = "Capsule", DefaultRoute = "Oral" },
                new DosageForm { Name = "Syrup / Suspension", DefaultRoute = "Oral" },
                new DosageForm { Name = "Injection", DefaultRoute = "Intravenous / Intramuscular" },
                new DosageForm { Name = "Cream / Ointment", DefaultRoute = "Topical" },
                new DosageForm { Name = "Eye / Ear Drops", DefaultRoute = "Ophthalmic / Otic" },
                new DosageForm { Name = "Inhaler", DefaultRoute = "Inhalation" },
                new DosageForm { Name = "Medical Device", DefaultRoute = "External" }
            }, cancellationToken);
        }

        if (!await _dbContext.Manufacturers.AnyAsync(cancellationToken))
        {
            await _dbContext.Manufacturers.AddRangeAsync(new[]
            {
                new Manufacturer { Name = "Ethiopian Pharmaceuticals Manufacturing (EPHARM)", Country = "Ethiopia" },
                new Manufacturer { Name = "Cadila Pharmaceuticals Ethiopia", Country = "Ethiopia" },
                new Manufacturer { Name = "Julphar Ethiopia", Country = "Ethiopia" },
                new Manufacturer { Name = "Sanofi", Country = "France" },
                new Manufacturer { Name = "GlaxoSmithKline (GSK)", Country = "UK" },
                new Manufacturer { Name = "Novartis", Country = "Switzerland" }
            }, cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedOrganizationAndTaxAsync(CancellationToken cancellationToken)
    {
        if (!await _dbContext.Organizations.AnyAsync(cancellationToken))
        {
            var org = new Organization
            {
                LegalName = "Merkez Pharmacy PLC",
                TradeName = "Merkez Pharmacy",
                PharmacyType = "CommunityPharmacy",
                DefaultCurrency = "ETB",
                IsActive = true
            };

            var branch = new Branch
            {
                Organization = org,
                Code = "MAIN",
                Name = "Main Pharmacy Branch",
                IsHeadOffice = true,
                IsActive = true
            };

            var warehouse = new Warehouse
            {
                Branch = branch,
                Code = "WH-01",
                Name = "Main Dispensary & Store",
                IsDefault = true,
                IsColdChainCapable = true,
                IsActive = true
            };

            var shelf = new StorageLocation
            {
                Warehouse = warehouse,
                Code = "SHELF-A1",
                Name = "Main Shelf A1",
                ZoneType = "Shelf",
                IsActive = true
            };

            var register = new CashRegister
            {
                Branch = branch,
                Code = "REG-01",
                Name = "Front Counter Register 01",
                IsActive = true
            };

            var device = new Device
            {
                Branch = branch,
                DeviceCode = $"WS-{Environment.MachineName}",
                MachineName = Environment.MachineName,
                DeviceType = "Workstation",
                IsActive = true,
                LastSeenAtUtc = DateTime.UtcNow
            };

            await _dbContext.Organizations.AddAsync(org, cancellationToken);
            await _dbContext.Branches.AddAsync(branch, cancellationToken);
            await _dbContext.Warehouses.AddAsync(warehouse, cancellationToken);
            await _dbContext.StorageLocations.AddAsync(shelf, cancellationToken);
            await _dbContext.CashRegisters.AddAsync(register, cancellationToken);
            await _dbContext.Devices.AddAsync(device, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Seeded default organization, branch, warehouse, register, and device.");
        }

        if (!await _dbContext.TaxCodes.AnyAsync(cancellationToken))
        {
            var taxCodes = new[]
            {
                new TaxCode
                {
                    Code = "VAT15",
                    Name = "Standard VAT (15% Example)",
                    TaxType = "StandardVat",
                    Rate = 0.15m,
                    IsInclusive = true,
                    IsDefault = false,
                    IsActive = true
                },
                new TaxCode
                {
                    Code = "VAT0",
                    Name = "Zero-Rated (0%)",
                    TaxType = "ZeroRated",
                    Rate = 0.00m,
                    IsInclusive = true,
                    IsDefault = false,
                    IsActive = true
                },
                new TaxCode
                {
                    Code = "EXEMPT",
                    Name = "VAT Exempt",
                    TaxType = "Exempt",
                    Rate = 0.00m,
                    IsInclusive = true,
                    IsDefault = true,
                    IsActive = true
                }
            };

            await _dbContext.TaxCodes.AddRangeAsync(taxCodes, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Seeded default configurable tax codes.");
        }
    }

    private async Task SeedDefaultSettingsAsync(CancellationToken cancellationToken)
    {
        var defaults = new[]
        {
            new SystemSetting
            {
                Key = "System.Edition",
                Value = "Starter",
                Category = "System",
                DataType = "String",
                Description = "Active product edition (Starter, Professional, Enterprise)."
            },
            new SystemSetting
            {
                Key = "Localization.DefaultCurrency",
                Value = "ETB",
                Category = "Localization",
                DataType = "String",
                Description = "Default operating currency code."
            },
            new SystemSetting
            {
                Key = "Localization.DefaultCalendar",
                Value = "Gregorian",
                Category = "Localization",
                DataType = "String",
                Description = "Default UI calendar mode (Gregorian, Ethiopian, Dual)."
            },
            new SystemSetting
            {
                Key = "Localization.DefaultLanguage",
                Value = "en-US",
                Category = "Localization",
                DataType = "String",
                Description = "Default UI language culture."
            },
            new SystemSetting
            {
                Key = "Tax.DefaultVatRate",
                Value = "0.15",
                Category = "Tax",
                DataType = "Decimal",
                Description = "Configurable standard VAT rate example (15%). Must be verified per product tax class."
            },
            new SystemSetting
            {
                Key = "POS.AllowNegativeStock",
                Value = "false",
                Category = "POS",
                DataType = "Boolean",
                Description = "Controls whether sales may post when available batch stock is insufficient."
            }
        };

        var existingKeys = await _dbContext.SystemSettings
            .Where(s => s.BranchId == null)
            .Select(s => s.Key)
            .ToListAsync(cancellationToken);

        var missing = defaults.Where(d => !existingKeys.Contains(d.Key, StringComparer.OrdinalIgnoreCase)).ToList();
        if (missing.Count > 0)
        {
            await _dbContext.SystemSettings.AddRangeAsync(missing, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Seeded {Count} default system settings.", missing.Count);
        }
    }

    private async Task SeedPermissionsAndRolesAsync(CancellationToken cancellationToken)
    {
        var permissionSpecs = new (string Key, string Name, string Module, string Description)[]
        {
            (PermissionKeys.OverviewView, "View Overview Dashboard", "Overview", "Access operational dashboard and KPIs"),
            (PermissionKeys.PosSaleCreate, "Create POS Sale", "Point of Sale", "Scan, add items, and post sales at POS"),
            (PermissionKeys.PosDiscountOverride, "Override POS Discount", "Point of Sale", "Apply manual discounts at POS"),
            (PermissionKeys.PosRefundApprove, "Approve POS Refund", "Point of Sale", "Authorize customer returns and refunds"),
            (PermissionKeys.SaleView, "View Sales History", "Sales", "View sales invoices and receipts"),
            (PermissionKeys.ProductView, "View Products", "Products", "Search and view product catalogue"),
            (PermissionKeys.ProductCreate, "Create Products", "Products", "Add new medicines and retail products"),
            (PermissionKeys.ProductUpdate, "Update Products", "Products", "Edit product details and pricing"),
            (PermissionKeys.InventoryView, "View Inventory", "Inventory", "View stock balances and batch register"),
            (PermissionKeys.InventoryReceive, "Receive Goods", "Inventory", "Post goods receipts into batch stock"),
            (PermissionKeys.InventoryAdjustRequest, "Request Stock Adjustment", "Inventory", "Create stock count or adjustment requests"),
            (PermissionKeys.InventoryAdjustApprove, "Approve Stock Adjustment", "Inventory", "Approve and post inventory adjustments"),
            (PermissionKeys.PurchaseView, "View Purchases", "Purchasing", "View purchase requests and purchase orders"),
            (PermissionKeys.PurchaseOrderCreate, "Create Purchase Order", "Purchasing", "Create and submit purchase orders"),
            (PermissionKeys.PurchaseOrderApprove, "Approve Purchase Order", "Purchasing", "Approve submitted purchase orders"),
            (PermissionKeys.SupplierView, "View Suppliers", "Suppliers", "View supplier profiles and balances"),
            (PermissionKeys.SupplierManage, "Manage Suppliers", "Suppliers", "Create and update suppliers"),
            (PermissionKeys.CustomerView, "View Customers", "Customers", "View customer and patient records"),
            (PermissionKeys.CustomerManage, "Manage Customers", "Customers", "Create and update customer records"),
            (PermissionKeys.PrescriptionView, "View Prescriptions", "Prescriptions", "View prescription records"),
            (PermissionKeys.PrescriptionDispense, "Dispense Prescriptions", "Prescriptions", "Verify and dispense prescriptions"),
            (PermissionKeys.ControlledDispense, "Dispense Controlled Medicines", "Controlled", "Access controlled medicine registers and dispensing"),
            (PermissionKeys.TransferView, "View Transfers", "Transfers", "View warehouse and branch stock transfers"),
            (PermissionKeys.TransferApprove, "Approve Transfers", "Transfers", "Approve and dispatch stock transfers"),
            (PermissionKeys.CashView, "View Cash & Expenses", "Cash & Finance", "View cash registers, shifts, and expenses"),
            (PermissionKeys.CashShiftManage, "Manage Cash Shifts", "Cash & Finance", "Open, close, and reconcile cashier shifts"),
            (PermissionKeys.ReportView, "View Operational Reports", "Reports", "View operational and inventory reports"),
            (PermissionKeys.ReportFinanceView, "View Financial Reports", "Reports", "View profit, tax, and financial reports"),
            (PermissionKeys.NotificationView, "View Notifications", "Notifications", "View system alerts and reminders"),
            (PermissionKeys.UserView, "View Users", "Administration", "View user accounts"),
            (PermissionKeys.UserManage, "Manage Users", "Administration", "Create, edit, deactivate, and reset user passwords"),
            (PermissionKeys.UserRoleManage, "Manage Roles & Permissions", "Administration", "Configure roles and permission assignments"),
            (PermissionKeys.AuditView, "View Audit History", "Administration", "View immutable audit trail"),
            (PermissionKeys.SettingsManage, "Manage Settings", "Settings", "Configure organization, tax, calendar, and devices"),
            (PermissionKeys.BackupRestore, "Backup & Restore", "Settings", "Create backups and perform database restore")
        };

        var existingPermissions = await _dbContext.Permissions.ToListAsync(cancellationToken);
        var addedPermissions = false;
        foreach (var spec in permissionSpecs)
        {
            if (existingPermissions.All(p => !string.Equals(p.Key, spec.Key, StringComparison.OrdinalIgnoreCase)))
            {
                var p = new Permission
                {
                    Key = spec.Key,
                    Name = spec.Name,
                    Module = spec.Module,
                    Description = spec.Description
                };
                await _dbContext.Permissions.AddAsync(p, cancellationToken);
                existingPermissions.Add(p);
                addedPermissions = true;
            }
        }

        if (addedPermissions)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        var allKeys = existingPermissions.Select(p => p.Key).ToArray();

        var roleSpecs = new (string Code, string Name, string Description, string[] Keys)[]
        {
            ("SYS_ADMIN", "System Administrator", "Full system configuration, user, role, backup, and audit administration", allKeys),
            ("OWNER", "Pharmacy Owner", "Full business oversight, approvals, financials, and branch configuration", allKeys),
            ("BRANCH_MANAGER", "Branch Manager", "Branch operations, approvals, inventory, sales, and staff oversight", new[]
            {
                PermissionKeys.OverviewView, PermissionKeys.PosSaleCreate, PermissionKeys.PosDiscountOverride, PermissionKeys.PosRefundApprove,
                PermissionKeys.SaleView, PermissionKeys.ProductView, PermissionKeys.ProductCreate, PermissionKeys.ProductUpdate,
                PermissionKeys.InventoryView, PermissionKeys.InventoryReceive, PermissionKeys.InventoryAdjustRequest, PermissionKeys.InventoryAdjustApprove,
                PermissionKeys.PurchaseView, PermissionKeys.PurchaseOrderCreate, PermissionKeys.PurchaseOrderApprove,
                PermissionKeys.SupplierView, PermissionKeys.SupplierManage, PermissionKeys.CustomerView, PermissionKeys.CustomerManage,
                PermissionKeys.PrescriptionView, PermissionKeys.TransferView, PermissionKeys.TransferApprove,
                PermissionKeys.CashView, PermissionKeys.CashShiftManage, PermissionKeys.ReportView, PermissionKeys.ReportFinanceView,
                PermissionKeys.NotificationView, PermissionKeys.UserView, PermissionKeys.AuditView
            }),
            ("PHARMACIST", "Pharmacist", "Medicine catalogue, prescription verification, dispensing, and controlled medicines", new[]
            {
                PermissionKeys.OverviewView, PermissionKeys.PosSaleCreate, PermissionKeys.SaleView,
                PermissionKeys.ProductView, PermissionKeys.ProductCreate, PermissionKeys.ProductUpdate,
                PermissionKeys.InventoryView, PermissionKeys.PrescriptionView, PermissionKeys.PrescriptionDispense,
                PermissionKeys.ControlledDispense, PermissionKeys.CustomerView, PermissionKeys.CustomerManage,
                PermissionKeys.ReportView, PermissionKeys.NotificationView
            }),
            ("DISPENSER", "Pharmacy Dispenser", "Prescription intake, dispensing support, and POS checkout", new[]
            {
                PermissionKeys.OverviewView, PermissionKeys.PosSaleCreate, PermissionKeys.SaleView,
                PermissionKeys.ProductView, PermissionKeys.InventoryView, PermissionKeys.PrescriptionView,
                PermissionKeys.PrescriptionDispense, PermissionKeys.CustomerView, PermissionKeys.NotificationView
            }),
            ("CASHIER", "Cashier", "Fast POS checkout, customer lookup, and cashier shift operations", new[]
            {
                PermissionKeys.OverviewView, PermissionKeys.PosSaleCreate, PermissionKeys.SaleView,
                PermissionKeys.ProductView, PermissionKeys.CustomerView, PermissionKeys.CashView,
                PermissionKeys.CashShiftManage, PermissionKeys.NotificationView
            }),
            ("INVENTORY_OFFICER", "Inventory Officer", "Receiving, batch/expiry control, stock counts, and transfers", new[]
            {
                PermissionKeys.OverviewView, PermissionKeys.ProductView, PermissionKeys.InventoryView,
                PermissionKeys.InventoryReceive, PermissionKeys.InventoryAdjustRequest,
                PermissionKeys.PurchaseView, PermissionKeys.SupplierView, PermissionKeys.TransferView,
                PermissionKeys.ReportView, PermissionKeys.NotificationView
            }),
            ("PURCHASING_OFFICER", "Purchasing Officer", "Supplier management, purchase requests, and purchase orders", new[]
            {
                PermissionKeys.OverviewView, PermissionKeys.ProductView, PermissionKeys.InventoryView,
                PermissionKeys.PurchaseView, PermissionKeys.PurchaseOrderCreate,
                PermissionKeys.SupplierView, PermissionKeys.SupplierManage, PermissionKeys.ReportView,
                PermissionKeys.NotificationView
            }),
            ("ACCOUNTANT", "Accountant", "Financial reconciliation, expenses, supplier balances, and tax reports", new[]
            {
                PermissionKeys.OverviewView, PermissionKeys.SaleView, PermissionKeys.PurchaseView,
                PermissionKeys.SupplierView, PermissionKeys.CashView, PermissionKeys.ReportView,
                PermissionKeys.ReportFinanceView, PermissionKeys.NotificationView, PermissionKeys.AuditView
            }),
            ("AUDITOR", "Auditor", "Read-only access to operational reports and immutable audit logs", new[]
            {
                PermissionKeys.OverviewView, PermissionKeys.SaleView, PermissionKeys.ProductView,
                PermissionKeys.InventoryView, PermissionKeys.PurchaseView, PermissionKeys.ReportView,
                PermissionKeys.ReportFinanceView, PermissionKeys.AuditView, PermissionKeys.NotificationView
            })
        };

        var existingRoles = await _dbContext.Roles
            .Include(r => r.RolePermissions)
            .ToListAsync(cancellationToken);

        var permissionByKey = existingPermissions.ToDictionary(p => p.Key, StringComparer.OrdinalIgnoreCase);
        var rolesChanged = false;

        foreach (var spec in roleSpecs)
        {
            var role = existingRoles.FirstOrDefault(r => string.Equals(r.Code, spec.Code, StringComparison.OrdinalIgnoreCase));
            if (role is null)
            {
                role = new Role
                {
                    Code = spec.Code,
                    Name = spec.Name,
                    Description = spec.Description,
                    IsSystemRole = true,
                    IsActive = true
                };

                foreach (var key in spec.Keys)
                {
                    if (permissionByKey.TryGetValue(key, out var perm))
                    {
                        role.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = perm.Id });
                    }
                }

                await _dbContext.Roles.AddAsync(role, cancellationToken);
                rolesChanged = true;
            }
        }

        if (rolesChanged)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Seeded initial RBAC roles and permissions.");
        }
    }

    private async Task SeedDefaultAdminUserAsync(CancellationToken cancellationToken)
    {
        var hasAnyUser = await _dbContext.Users.AnyAsync(cancellationToken);
        if (hasAnyUser)
        {
            return;
        }

        var sysAdminRole = await _dbContext.Roles.FirstOrDefaultAsync(r => r.Code == "SYS_ADMIN", cancellationToken);
        if (sysAdminRole is null)
        {
            return;
        }

        var admin = new User
        {
            Username = "admin",
            FullName = "System Administrator",
            Email = "admin@pharmacy.local",
            PasswordHash = _passwordHasher.HashPassword("Admin@1234"),
            IsActive = true,
            MustChangePassword = false
        };

        admin.UserRoles.Add(new UserRole { UserId = admin.Id, RoleId = sysAdminRole.Id });

        await _dbContext.Users.AddAsync(admin, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded initial administrator account ('admin').");
    }
}
