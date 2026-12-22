using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class Manufacturer : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public string Website { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }
}
