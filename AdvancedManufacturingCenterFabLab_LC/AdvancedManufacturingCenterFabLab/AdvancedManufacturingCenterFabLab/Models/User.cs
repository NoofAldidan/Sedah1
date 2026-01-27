using System;
using System.ComponentModel.DataAnnotations;

namespace AdvancedManufacturingCenterFabLab.Models
{
    using System.ComponentModel.DataAnnotations;

    //public class User
    //{
    //    [Key]
    //    public int ID { get; set; }

    //    [Required]
    //    public string User_Type { get; set; } = "Client";

    //    [Required]
    //    public string Full_Name { get; set; }

    //    [Required, EmailAddress]
    //    public string Email { get; set; }

    //    [Required]
    //    public string Phone { get; set; }

    //    public string? Ext_Num { get; set; }

    //    [Required]
    //    public string Pass { get; set; }

    //    public DateTime? CreatedAt { get; set; } = DateTime.Now;

    //    public string? ResetToken { get; set; }
    //    public DateTime? ResetTokenExpiry { get; set; }

    //    public ICollection<Order>? Orders { get; set; }

    //}

    public class SmtpSettings
    {
        public string Server { get; set; }
        public int Port { get; set; }
        public string SenderName { get; set; }
        public string SenderEmail { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public bool EnableSsl { get; set; }
    }

}
