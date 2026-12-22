using System;
using System.Collections.Generic;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class Customer : BaseEntity
    {
        public string Code { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string CustomerType { get; set; } = "Retail";
        public DateTime? DateOfBirthUtc { get; set; }
        public string Gender { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public bool ConsentGiven { get; set; } = true;
        public decimal CreditLimit { get; set; }
        public decimal CurrentCreditBalance { get; set; }
        public bool IsActive { get; set; } = true;

        public ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();
        public ICollection<Sale> Sales { get; set; } = new List<Sale>();
    }
}
