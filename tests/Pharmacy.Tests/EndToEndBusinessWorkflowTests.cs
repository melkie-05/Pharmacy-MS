using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Pharmacy.Application.Abstractions;
using Pharmacy.Contracts.Catalogue;
using Pharmacy.Contracts.Inventory;
using Pharmacy.Contracts.Pos;
using Pharmacy.Contracts.Purchasing;
using Pharmacy.Domain.Entities;
using Pharmacy.Infrastructure;

namespace Pharmacy.Tests;

public sealed class EndToEndBusinessWorkflowTests : IDisposable
{
    private readonly string _tempDbPath;
    private readonly ServiceProvider _provider;

    public EndToEndBusinessWorkflowTests()
    {
        _tempDbPath = Path.Combine(Path.GetTempPath(), $"pms_e2e_{Guid.NewGuid():N}.db");
        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));
        services.AddPharmacyInfrastructure(_tempDbPath);
        _provider = services.BuildServiceProvider();
    }

    public void Dispose()
    {
        _provider.Dispose();
        if (File.Exists(_tempDbPath))
        {
            try { File.Delete(_tempDbPath); } catch { }
        }
    }

    [Fact]
    public async Task FullPharmacyLifecycle_PurchasingReceivingFefoPosReturnCashShiftAndAudit_Succeeds()
    {
        using var scope = _provider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>().InitializeAsync();

        var orgSvc = scope.ServiceProvider.GetRequiredService<IOrganizationService>();
        var prodSvc = scope.ServiceProvider.GetRequiredService<IProductService>();
        var supSvc = scope.ServiceProvider.GetRequiredService<ISupplierService>();
        var poSvc = scope.ServiceProvider.GetRequiredService<IPurchasingService>();
        var invSvc = scope.ServiceProvider.GetRequiredService<IInventoryService>();
        var posSvc = scope.ServiceProvider.GetRequiredService<IPosService>();
        var custSvc = scope.ServiceProvider.GetRequiredService<ICustomerService>();
        var cashSvc = scope.ServiceProvider.GetRequiredService<ICashService>();
        var auditSvc = scope.ServiceProvider.GetRequiredService<IAuditService>();

        var branch = (await orgSvc.GetBranchesAsync()).First();
        var warehouse = (await orgSvc.GetWarehousesAsync(branch.Id)).First();
        var register = (await orgSvc.GetCashRegistersAsync(branch.Id)).First();

        // 1. Create Product
        var categories = await prodSvc.GetCategoriesAsync();
        var units = await prodSvc.GetUnitsAsync();
        var tab = units.First(u => u.Code == "TAB");
        var prodResult = await prodSvc.SaveProductAsync(new SaveProductRequest
        {
            Sku = "PARA-500",
            PrimaryBarcode = "6291002002002",
            Name = "Paracetamol 500mg",
            GenericName = "Paracetamol",
            Strength = "500mg",
            CategoryId = categories.First(c => c.Code == "ANALGESICS").Id,
            BaseUnitId = tab.Id,
            PurchaseUnitId = tab.Id,
            SaleUnitId = tab.Id,
            PurchaseToBaseFactor = 1m,
            SaleToBaseFactor = 1m,
            CostPrice = 5m,
            RetailPrice = 10m,
            IsControlled = true
        });
        Assert.True(prodResult.Succeeded);
        var productId = prodResult.ProductId!.Value;

        // 2. Create Supplier
        var supplier = new Supplier { Code = "SUP-01", Name = "Pharma Supplies PLC", Phone = "+251911000001" };
        Assert.True((await supSvc.SaveSupplierAsync(supplier)).Succeeded);

        // 3. Create, Submit, Approve PO
        var poRes = await poSvc.CreatePurchaseOrderAsync(new CreatePurchaseOrderRequest
        {
            SupplierId = supplier.Id,
            BranchId = branch.Id,
            WarehouseId = warehouse.Id,
            Lines = new[]
            {
                new PurchaseOrderLineRequest { ProductId = productId, OrderedQuantity = 50m, UnitCost = 5m }
            }
        });
        Assert.True(poRes.Succeeded);
        var poId = poRes.OrderId!.Value;
        Assert.True((await poSvc.SubmitPurchaseOrderAsync(poId)).Succeeded);
        Assert.True((await poSvc.ApprovePurchaseOrderAsync(poId)).Succeeded);

        // 4. Receive Goods with 2 batches (one expired, one valid) to verify FEFO & expired blocking
        var po = await poSvc.GetPurchaseOrderByIdAsync(poId);
        var poLineId = po!.Lines.First().Id;

        var grnRes = await poSvc.ReceiveGoodsAsync(new ReceiveGoodsRequest
        {
            PurchaseOrderId = poId,
            SupplierInvoiceNumber = "SINV-1001",
            Lines = new[]
            {
                new ReceiveGoodsLineRequest
                {
                    PurchaseOrderLineId = poLineId,
                    ProductId = productId,
                    BatchNumber = "EXP-OLD",
                    ExpiryDateUtc = DateTime.UtcNow.AddDays(-5),
                    ReceivedQuantity = 10m,
                    AcceptedQuantity = 10m,
                    UnitCost = 5m
                },
                new ReceiveGoodsLineRequest
                {
                    PurchaseOrderLineId = poLineId,
                    ProductId = productId,
                    BatchNumber = "VALID-2028",
                    ExpiryDateUtc = DateTime.UtcNow.AddYears(2),
                    ReceivedQuantity = 40m,
                    AcceptedQuantity = 40m,
                    UnitCost = 5m
                }
            }
        });
        Assert.True(grnRes.Succeeded);

        // 5. Verify FEFO excludes expired batch
        var fefo = await invSvc.GetFefoEligibleBatchesAsync(productId, warehouse.Id);
        Assert.Single(fefo);
        Assert.Equal("VALID-2028", fefo[0].BatchNumber);
        Assert.Equal(40m, fefo[0].AvailableQuantity);

        // 6. Register Customer & Open Cash Shift on a fresh register
        var customer = new Customer { FullName = "Abebe Kebede", Phone = "+251911223344" };
        Assert.True((await custSvc.SaveCustomerAsync(customer)).Succeeded);

        var testRegister = new CashRegister { BranchId = branch.Id, Code = "REG-TEST", Name = "Test Register" };
        Assert.True((await orgSvc.SaveCashRegisterAsync(testRegister)).Succeeded);
        var shiftRes = await cashSvc.OpenShiftAsync(branch.Id, testRegister.Id, 500m);
        Assert.True(shiftRes.Succeeded);

        // 7. Complete POS Sale (5 units @ 10 ETB = 50 ETB)
        var txId = Guid.NewGuid();
        var saleRes = await posSvc.CompleteSaleAsync(new CompleteSaleRequest
        {
            ClientTransactionId = txId,
            BranchId = branch.Id,
            WarehouseId = warehouse.Id,
            RegisterId = testRegister.Id,
            CashShiftId = shiftRes.ShiftId,
            CustomerId = customer.Id,
            Lines = new[] { new SaleLineRequest { ProductId = productId, Quantity = 5m, UnitPrice = 10m } },
            Payments = new[] { new SalePaymentRequest { PaymentMethod = "Cash", Amount = 100m } }
        });
        Assert.True(saleRes.Succeeded);
        Assert.Equal(50m, saleRes.GrandTotal);
        Assert.Equal(50m, saleRes.ChangeDue);

        // Idempotent retry must not double-deduct stock
        var retryRes = await posSvc.CompleteSaleAsync(new CompleteSaleRequest
        {
            ClientTransactionId = txId,
            BranchId = branch.Id,
            WarehouseId = warehouse.Id,
            RegisterId = register.Id,
            Lines = new[] { new SaleLineRequest { ProductId = productId, Quantity = 5m, UnitPrice = 10m } },
            Payments = new[] { new SalePaymentRequest { PaymentMethod = "Cash", Amount = 100m } }
        });
        Assert.True(retryRes.Succeeded);
        Assert.Equal(saleRes.SaleId, retryRes.SaleId);

        // Verify valid batch dropped from 40 to 35
        var afterSaleFefo = await invSvc.GetFefoEligibleBatchesAsync(productId, warehouse.Id);
        Assert.Equal(35m, afterSaleFefo[0].AvailableQuantity);

        // 8. Process Return (2 units, Restock)
        var retRes = await posSvc.ProcessReturnAsync(new ProcessReturnRequest
        {
            OriginalSaleId = saleRes.SaleId!.Value,
            RefundMethod = "Cash",
            Reason = "Customer returned unopened strip",
            Disposition = "Restock",
            Lines = new[]
            {
                new ReturnLineRequest
                {
                    ProductId = productId,
                    BatchId = afterSaleFefo[0].BatchId,
                    Quantity = 2m,
                    RefundAmount = 20m
                }
            }
        });
        Assert.True(retRes.Succeeded);

        // Verify valid batch restored to 37
        var afterReturnFefo = await invSvc.GetFefoEligibleBatchesAsync(productId, warehouse.Id);
        Assert.Equal(37m, afterReturnFefo[0].AvailableQuantity);

        // 9. Close Shift & Verify Cash Reconciliation (500 float + 50 sales = 550 expected)
        Assert.True((await cashSvc.CloseShiftAsync(shiftRes.ShiftId!.Value, 550m, "Balanced")).Succeeded);
        var shifts = await cashSvc.GetShiftHistoryAsync();
        Assert.Equal(0m, shifts[0].Variance);

        // 10. Verify Audit Logs recorded sensitive actions
        var logs = await auditSvc.GetLogsAsync();
        Assert.Contains(logs, l => l.Action == "GoodsReceiptPosted");
        Assert.Contains(logs, l => l.Action == "SaleCompleted");
        Assert.Contains(logs, l => l.Action == "SaleReturnPosted");
        Assert.Contains(logs, l => l.Action == "CashShiftClosed");

        // 11. Verify Bulk Quarantine of Expired Batches & Central Inventory Matrix
        var quarantineRes = await invSvc.BulkQuarantineExpiredBatchesAsync();
        Assert.True(quarantineRes.Succeeded);
        Assert.True(quarantineRes.QuarantinedCount >= 1);

        var matrix = await invSvc.GetCentralInventoryMatrixAsync();
        Assert.NotEmpty(matrix);
    }
}
