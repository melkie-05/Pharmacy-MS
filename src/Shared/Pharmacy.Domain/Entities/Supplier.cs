using System;
using System.Collections.Generic;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class Supplier : BaseEntity
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string ContactPerson { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Tin { get; set; } = string.Empty;
        public int PaymentTermsDays { get; set; } = 30;
        public decimal CreditLimit { get; set; }
        public decimal OutstandingBalance { get; set; }
        public string Status { get; set; } = "Active";
        public string Notes { get; set; } = string.Empty;

        public ICollection<PurchaseOrder> PurchaseOrders { get; set; } = new List<PurchaseOrder>();
    }
}
