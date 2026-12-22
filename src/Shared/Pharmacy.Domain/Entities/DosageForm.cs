using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    public class DosageForm : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string DefaultRoute { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }
}
