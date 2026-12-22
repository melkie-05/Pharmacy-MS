using System;
using System.Collections.Generic;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class Organization : BaseEntity
    {
        public string LegalName { get; set; } = string.Empty;
        public string TradeName { get; set; } = string.Empty;
        public string Tin { get; set; } = string.Empty;
        public string VatRegistrationNumber { get; set; } = string.Empty;
        public string PharmacyType { get; set; } = "CommunityPharmacy";
        public string LicenseNumber { get; set; } = string.Empty;
        public DateTime? LicenseExpiryDateUtc { get; set; }
        public string TechnicalManagerName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string DefaultCurrency { get; set; } = "ETB";
        public bool IsActive { get; set; } = true;

        public ICollection<Branch> Branches { get; set; } = new List<Branch>();
    }
}
