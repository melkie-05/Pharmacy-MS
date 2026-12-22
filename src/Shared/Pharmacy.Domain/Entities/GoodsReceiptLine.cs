using System;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class GoodsReceiptLine : BaseEntity
    {
        public Guid GoodsReceiptId { get; set; }
        public GoodsReceipt GoodsReceipt { get; set; }

        public Guid? PurchaseOrderLineId { get; set; }
        public Guid ProductId { get; set; }
        public Product Product { get; set; }

        public string BatchNumber { get; set; } = string.Empty;
        public DateTime? ExpiryDateUtc { get; set; }
        public decimal ReceivedQuantity { get; set; }
        public decimal AcceptedQuantity { get; set; }
        public decimal RejectedQuantity { get; set; }
        public decimal UnitCost { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal LineTotal { get; set; }
    }
}
