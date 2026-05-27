using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace ATSKeygen.Models
{
    public class Product
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [Column("name")]
        public string Name { get; set; } = string.Empty;

        [Column("version")]
        public string Version { get; set; } = string.Empty;

        [Column("description")]
        public string Description { get; set; } = string.Empty;

        [Column("sku")]
        public string Sku { get; set; } = string.Empty;

        [Column("license_type")]
        public string LicenseType { get; set; } = "perpetual";

        [Column("max_users_default")]
        public int MaxUsersDefault { get; set; } = 1;

        [Column("grace_days")]
        public int GraceDays { get; set; } = 7;

        [Column("is_active")]
        public int IsActive { get; set; } = 1;

        [Column("created_at")]
        public string CreatedAt { get; set; } = string.Empty;

        public ICollection<License> Licenses { get; set; } = [];
    }

}
