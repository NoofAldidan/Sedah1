using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AdvancedManufacturingCenterFabLab.Models
{
    public class Request
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "اسم مقدم الطلب مطلوب")]
        [StringLength(200)]
        public string ClientName { get; set; }

        [StringLength(200)]
        public string? ProjectTitle { get; set; }

        [StringLength(100)]
        public string? Status { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // العلاقة مع المنتجات
        public List<Product> Products { get; set; } = new List<Product>();
    }
}
