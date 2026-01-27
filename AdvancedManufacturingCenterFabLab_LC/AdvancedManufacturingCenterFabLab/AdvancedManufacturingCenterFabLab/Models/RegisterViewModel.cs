using System.Text.RegularExpressions;
using System.ComponentModel.DataAnnotations;

namespace AdvancedManufacturingCenterFabLab.Models
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "الاسم الكامل مطلوب")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "البريد الإلكتروني مطلوب")]
        [EmailAddress(ErrorMessage = "البريد الإلكتروني غير صالح")]
        public string Email { get; set; }

        [Required(ErrorMessage = "رقم الجوال مطلوب")]
        [Phone(ErrorMessage = "رقم الجوال غير صالح")]
        public string Phone { get; set; }

        [Required(ErrorMessage = "رقم التحويلة مطلوب")]
        public string ExtNum { get; set; }

        [Required(ErrorMessage = "كلمة المرور مطلوبة")]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [Required(ErrorMessage = "تأكيد كلمة المرور مطلوب")]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "كلمة المرور وتأكيدها غير متطابقين")]
        public string ConfirmPassword { get; set; }
    }
}
