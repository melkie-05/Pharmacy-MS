using System;
using System.Collections.Generic;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class ProductCategory : BaseEntity
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public Guid? ParentCategoryId { get; set; }
        public bool IsMedicineCategory { get; set; } = true;
        public bool IsActive { get; set; } = true;

        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}
