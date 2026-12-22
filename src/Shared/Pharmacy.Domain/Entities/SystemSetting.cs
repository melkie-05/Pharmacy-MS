using System;
using Pharmacy.Domain.Common;

namespace Pharmacy.Domain.Entities
{
    /// <summary>
    /// Represents a configurable system or branch-level setting stored in the database.
    /// </summary>
    public class SystemSetting : BaseEntity
    {
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public string Category { get; set; } = "General";
        public string DataType { get; set; } = "String";
        public string Description { get; set; }
        public bool IsEncrypted { get; set; }
        public bool IsReadOnly { get; set; }
        public Guid? BranchId { get; set; }
    }
}
