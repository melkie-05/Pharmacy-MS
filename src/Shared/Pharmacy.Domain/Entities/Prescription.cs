using System;
using System.Collections.Generic;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class Prescription : BaseEntity
    {
        public string PrescriptionNumber { get; set; } = string.Empty;
        public Guid CustomerId { get; set; }
        public Customer Customer { get; set; }

        public string PrescriberName { get; set; } = string.Empty;
        public string PrescriberLicense { get; set; } = string.Empty;
        public string FacilityName { get; set; } = string.Empty;
        public DateTime PrescribedDateUtc { get; set; } = DateTime.UtcNow;
        public string Status { get; set; } = "Pending";
        public string Notes { get; set; } = string.Empty;

        public ICollection<PrescriptionLine> Lines { get; set; } = new List<PrescriptionLine>();
    }

    public class PrescriptionLine : BaseEntity
    {
        public Guid PrescriptionId { get; set; }
        public Prescription Prescription { get; set; }

        public Guid ProductId { get; set; }
        public Product Product { get; set; }

        public decimal PrescribedQuantity { get; set; }
        public decimal DispensedQuantity { get; set; }
        public string Directions { get; set; } = string.Empty;
        public int RefillsAllowed { get; set; }
        public int RefillsUsed { get; set; }
    }
}
