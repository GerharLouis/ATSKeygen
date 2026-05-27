using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace ATSKeygen.Models
{
    public class License
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("product")]
        public string? Product { get; set; }

        [Column("license_key")]
        public string? LicenseKey { get; set; }

        [Column("expiry_date")]
        public string? ExpiryDate { get; set; }

        [Column("max_users")]
        public int? MaxUsers { get; set; }

        [Column("hwid")]
        public string? Hwid { get; set; }

        [Column("date_generated")]
        public string? DateGenerated { get; set; }

        [Column("client_name")]
        public string? ClientName { get; set; }

        [Column("client_id")]
        public int? ClientId { get; set; }

        [ForeignKey(nameof(ClientId))]
        public Client? Client { get; set; }

        [Column("product_id")]
        public int? ProductId { get; set; }

        [ForeignKey(nameof(ProductId))]
        public Product? ProductRef { get; set; }
    }

}
