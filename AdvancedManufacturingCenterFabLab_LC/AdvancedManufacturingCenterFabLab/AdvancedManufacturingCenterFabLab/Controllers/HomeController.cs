using AdvancedManufacturingCenterFabLab.Data;
using AdvancedManufacturingCenterFabLab.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Diagnostics;
using System.Formats.Tar;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;


namespace AdvancedManufacturingCenterFabLab.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<HomeController> _logger;

        public HomeController(ApplicationDbContext context, ILogger<HomeController> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IActionResult> ClosedRequests(int page = 1)
        {
            int pageSize = 5;

            string email = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(email))
                return RedirectToAction("Login");

            var currentUser = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == email);

            if (currentUser == null)
                return RedirectToAction("Login");

            IQueryable<AdvancedManufacturingCenterFabLab.Data.Order> orders =
                _context.Orders.Include(o => o.User);

            if (!string.IsNullOrEmpty(currentUser.User_Type) &&
                currentUser.User_Type.ToLower() == "client")
            {
                orders = orders.Where(o =>
                    o.UserID == currentUser.ID &&
                    (o.Status == "ملغى" || o.Status == "مرفوض" || o.Status == "منفذ" || o.Status == "إيقاف بسبب فشل الدفع"));
            }
            else
            {
                orders = orders.Where(o =>
                    o.Status == "ملغى" || o.Status == "مرفوض" || o.Status == "منفذ" || o.Status == "إيقاف بسبب فشل الدفع");
            }

            orders = orders.OrderByDescending(o => o.Submit_Date);

            int totalOrders = await orders.CountAsync();

            var pagedOrders = await orders
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalOrders / (double)pageSize);
            ViewBag.CurrentUserType = currentUser.User_Type;


            return View(pagedOrders);
        }

        public async Task<IActionResult> ViewRequest(int id)
        {

            // 1️⃣ جلب إيميل المستخدم الحالي من السيشن
            string email = HttpContext.Session.GetString("UserEmail");

            if (string.IsNullOrEmpty(email))
                return RedirectToAction("Login");

            // 2️⃣ جلب المستخدم الحالي من جدول Users
            var currentUser = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == email);

            if (currentUser == null)
                return RedirectToAction("Login");

            // 3️⃣ جلب الطلب وصاحب الطلب
            var request = await _context.Orders
                .Include(o => o.User)
                .FirstOrDefaultAsync(o => o.ID == id);

            if (request == null)
                return NotFound();

            // 4️⃣ تمرير نوع المستخدم الحالي للـ View
            ViewBag.CurrentUserType = currentUser.User_Type;


            return View(request);
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model); // الأخطاء من DataAnnotations ستظهر تلقائياً
            }

            // تحقق من كلمة المرور (طول + حرف كبير + رقم)
            string passwordPattern = @"^(?=.*[A-Z])(?=.*\d).{8,}$";
            if (!Regex.IsMatch(model.Password, passwordPattern))
            {
                ModelState.AddModelError("Password", "كلمة المرور يجب أن تحتوي على 8 أحرف على الأقل، حرف كبير ورقم واحد على الأقل.");
                return View(model);
            }

            // تحقق من رقم الجوال بصيغة دولية
            string phonePattern = @"^\+\d{10,15}$";
            if (!Regex.IsMatch(model.Phone, phonePattern))
            {
                ModelState.AddModelError("Phone", "رقم الجوال يجب أن يكون بصيغة +رمز الدولة ورقم الهاتف (مثال: +966501234567).");
                return View(model);
            }

            string extPattern = @"^\d{4,10}$"; // يسمح بالأرقام من 5 إلى 9 خانات
            if (!Regex.IsMatch(model.ExtNum, extPattern))
            {
                ModelState.AddModelError("ExtNum", "رقم التحويلة يجب أن يكون من 5 إلى 9 أرقام.");
                return View(model);
            }

            // تحقق من تأكيد كلمة المرور
            if (model.Password != model.ConfirmPassword)
            {
                ModelState.AddModelError("ConfirmPassword", "كلمة المرور غير متطابقة.");
                return View(model);
            }

            // تحقق من البريد الإلكتروني موجود مسبقاً
            if (_context.Users.Any(u => u.Email == model.Email))
            {
                ModelState.AddModelError("Email", "البريد الإلكتروني مستخدم مسبقاً.");
                return View(model);
            }
            // تحقق من صيغة الإيميل العامة
            if (!Regex.IsMatch(model.Email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                ModelState.AddModelError("Email", "البريد الإلكتروني غير صالح.");
                return View(model);
            }

            // ملاحظة للجامعة
            if (model.Email.EndsWith("@iau.edu.sa"))
            {
                ViewBag.UniversityNote = "انت تستخدم بريد الجامعة.";
            }
            else
            {
                ViewBag.UniversityNote = "يمكنك استخدام بريد عام مثل Gmail أو Hotmail.";
            }

            // إنشاء المستخدم
            var user = new AdvancedManufacturingCenterFabLab.Data.User
            {
                Full_Name = model.FullName,
                Email = model.Email,
                Phone = model.Phone,
                Ext_Num = model.ExtNum,
                Pass = HashPassword(model.Password),
                User_Type = "Client",
                CreatedAt = DateTime.Now  // هذا يحل المشكلة

            };

            _context.Users.Add(user);
            _context.SaveChanges();

            return RedirectToAction("Login");
        }


        // 🔐 دالة تشفير كلمة المرور (SHA256)
        private string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                return BitConverter.ToString(bytes).Replace("-", "").ToLower();
            }
        }

        // GET: Login
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // POST: Login
        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // جلب المستخدم من قاعدة البيانات حسب البريد
            var user = await _context.Users
                        .FirstOrDefaultAsync(u => u.Email == model.Email);

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "البريد أو كلمة المرور غير صحيحة");
                return View(model);
            }

            // التحقق من كلمة المرور المشفرة
            if (!VerifyPassword(model.Password, user.Pass))
            {
                ModelState.AddModelError(string.Empty, "البريد أو كلمة المرور غير صحيحة");
                return View(model);
            }

            //// تسجيل الدخول (يمكن استخدام جلسة أو ASP.NET Identity)
            //HttpContext.Session.SetString("UserEmail", user.Email);
            //HttpContext.Session.SetString("UserName", user.Full_Name);

            //// إعادة التوجيه للصفحة الرئيسية بعد تسجيل الدخول
            //return RedirectToAction("Home", "Home");

            // تسجيل الدخول (جلسة)
            HttpContext.Session.SetString("UserEmail", user.Email);
            HttpContext.Session.SetString("UserName", user.Full_Name);
            HttpContext.Session.SetString("UserType", user.User_Type);
            HttpContext.Session.SetInt32("UserID", user.ID);

            // التوجيه حسب نوع المستخدم
            switch (user.User_Type)
            {
                case "Client":
                    return RedirectToAction("Home", "Home");

                case "Admin":
                    return RedirectToAction("Index", "Reviewers");


                case "المشرف":
                default:
                    return RedirectToAction("ReviewerHome", "Home");
            }
        }

        // دالة للتحقق من كلمة المرور المشفرة (مثال على SHA256)
        private bool VerifyPassword(string password, string hashedPassword)
        {
            using (var sha256 = SHA256.Create())
            {
                var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                var hashedInput = BitConverter.ToString(bytes).Replace("-", "").ToLower();
                return hashedInput == hashedPassword;
            }
        }

        [HttpPost]
        public IActionResult SendReset(string Email)
        {
            // 1) التحقق من أن الإيميل مدخل
            if (string.IsNullOrEmpty(Email))
            {
                ViewBag.Message = "يرجى إدخال البريد الإلكتروني.";
                ViewBag.ShowModal = true;
                return View("ResetPassword");
            }

            // 2) التحقق من صحة صيغة الإيميل
            if (!Regex.IsMatch(Email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                ViewBag.Message = "صيغة البريد الإلكتروني غير صحيحة.";
                ViewBag.ShowModal = true;
                return View("ResetPassword");
            }

            // 3) البحث عن المستخدم
            var user = _context.Users.SingleOrDefault(u => u.Email == Email);
            if (user == null)
            {
                ViewBag.Message = "البريد الإلكتروني غير موجود.";
                ViewBag.ShowModal = true;
                return View("ResetPassword");
            }

            DateTime now = DateTime.Now;

            if (user.ResetTokenExpiry.HasValue)
            {
                // وقت إرسال الإيميل = وقت الانتهاء - 30 دقيقة
                DateTime sentTime = user.ResetTokenExpiry.Value.AddMinutes(-30);
                double minutesPassed = (now - sentTime).TotalMinutes;

                // ⛔ أقل من 5 دقائق
                if (minutesPassed < 5)
                {
                    ViewBag.Message = ((5 - minutesPassed) < 1)
                    ? "يرجى الانتظار أقل من دقيقة قبل إعادة إرسال رابط إعادة تعيين كلمة المرور.\n\n" +
                      "إذا لم تجد الرسالة، يرجى التحقق من مجلد غير الهام (Spam) أو الترويجات (Promotions)."
                    : $"يرجى الانتظار {Math.Ceiling(5 - minutesPassed)} دقائق قبل إعادة إرسال رابط إعادة تعيين كلمة المرور.\n\n" +
                      "إذا لم تجد الرسالة، يرجى التحقق من مجلد غير الهام (Spam) أو الترويجات (Promotions).";



                    ViewBag.ShowModal = true;
                    return View("ResetPassword");
                }

                // 🔁 من 5 إلى أقل من 30 دقيقة → نفس التوكن
                if (minutesPassed < 30)
                {
                    try
                    {
                        SendResetEmail(user); // يستخدم نفس ResetToken
                        ViewBag.Message =
                       "تم إعادة إرسال رابط إعادة تعيين كلمة المرور.\n\n" +
                       "إذا لم تجد الرسالة، يرجى التحقق من مجلد غير الهام (Spam) أو الترويجات (Promotions).";
                    }
                    catch (Exception ex)
                    {
                        ViewBag.Message = "حدث خطأ أثناء إرسال البريد: " + ex.Message;
                    }

                    ViewBag.ShowModal = true;
                    user.ResetTokenExpiry = DateTime.Now.AddMinutes(30);
                    _context.SaveChanges();
                    return View("ResetPassword");
                }
            }

            // إنشاء التوكن
            string token = Convert.ToBase64String(Guid.NewGuid().ToByteArray())
                            .Replace("=", "").Replace("+", "").Replace("/", "");

            user.ResetToken = token;
            user.ResetTokenExpiry = DateTime.Now.AddMinutes(30);
            _context.SaveChanges();

            try
            {
                SendResetEmail(user);

                ViewBag.Message =
                "تم إرسال رابط إعادة تعيين كلمة المرور إلى بريدك الإلكتروني.\n" +
                "إذا لم تجد الرسالة، يرجى التحقق من مجلد غير الهام (Spam) أو الترويجات (Promotions)";
            }
            catch (Exception ex)
            {
                ViewBag.Message = "حدث خطأ أثناء إرسال البريد: " + ex.Message;
            }

            ViewBag.ShowModal = true;
            return View("ResetPassword"); // ✔️ صفحة إدخال الإيميل
        }


        private void SendResetEmail(AdvancedManufacturingCenterFabLab.Data.User user)
        {
            string resetUrl = Url.Action("StepTwoResetPass", "Home", new { token = user.ResetToken }, Request.Scheme);

            MailMessage mail = new MailMessage
            {
                From = new MailAddress("roaaalorefann@gmail.com", "AEMC"),
                Subject = "إعادة تعيين كلمة المرور",
                IsBodyHtml = true
            };

            mail.Body = $@"
            <!DOCTYPE html>
            <html lang='ar'>
            <head>
                <meta charset='UTF-8'>
                <style>
                    body {{
                        font-family: 'Tahoma', sans-serif;
                        background-color: #f8f9fc;
                        direction: rtl;
                        text-align: right;
                    }}
                    .container {{
                        background: #ffffff;
                        padding: 25px;
                        border-radius: 12px;
                        max-width: 600px;
                        margin: 40px auto;
                        box-shadow: 0 4px 15px rgba(0,0,0,0.1);
                    }}
                    .title {{
                        font-size: 22px;
                        font-weight: bold;
                        color: #2a4d69;
                        margin-bottom: 15px;
                    }}
                    .text {{
                        font-size: 15px;
                        margin-bottom: 20px;
                        line-height: 1.8;
                        color: #333;
                    }}
                    .btn {{
                        display: inline-block;
                        padding: 12px 25px;
                        background: #2a4d69;
                        color: white !important;
                        text-decoration: none;
                        border-radius: 8px;
                        font-size: 16px;
                        font-weight: bold;
                    }}
                    .footer {{
                        margin-top: 25px;
                        font-size: 13px;
                        color: gray;
                        text-align: center;
                    }}
                </style>
            </head>

            <body>
                <div class='container'>
                    <div class='title'>إعادة تعيين كلمة المرور</div>

                    <div class='text'>
                        مرحباً <b>{user.Full_Name}</b>،
                        <br><br>
                        تم طلب إعادة تعيين كلمة المرور لحسابك في منصة <b>AEMC</b>.
                        <br>
                        استخدم الزر التالي لتعيين كلمة مرور جديدة:
                    </div>

                    <div style='text-align:center; margin: 25px 0;'>
                        <a href='{resetUrl}' class='btn'>إعادة تعيين كلمة المرور</a>
                    </div>

                    <div class='text'>
                        رابط إعادة التعيين صالح لمدة <b>30 دقيقة</b>.
                        <br><br>
                        إذا لم تطلب هذا الإجراء، يمكنك تجاهل هذه الرسالة بكل بساطة.
                    </div>

                    <div class='footer'>
                        هذا البريد أرسل تلقائياً، الرجاء عدم الرد عليه.<br>
                        © AEMC 2026
                    </div>
                </div>
            </body>
            </html>";

            mail.To.Add(user.Email);

            SmtpClient smtp = new SmtpClient("smtp.gmail.com", 587)
            {
                UseDefaultCredentials = false,
                Credentials = new System.Net.NetworkCredential("roaaalorefann@gmail.com", "rpvycxnpjrjgyjei"),
                EnableSsl = true,
                Timeout = 120000
            };

            try
            {
                // تسجيل البريد قبل الإرسال
                _logger.LogInformation("محاولة إرسال البريد إلى: " + user.Email);

                smtp.Send(mail);

                _logger.LogInformation("تم إرسال البريد بنجاح إلى: " + user.Email);
            }
            catch (Exception ex)
            {
                _logger.LogError("خطأ أثناء إرسال البريد إلى: " + user.Email + " | " + ex.ToString());
                throw; // يرجع الخطأ إلى SendReset
            }


        }


        [HttpGet]
        public IActionResult StepTwoResetPass(string token)
        {
            if (string.IsNullOrEmpty(token))
            {
                ViewBag.Message = "الرابط غير صالح.";
                ViewBag.ShowModal = true;
                return View();
            }

            ViewBag.Token = token;
            return View();
        }

        [HttpPost]
        public IActionResult StepTwoResetPass(string token, string newPassword, string confirmPassword)
        {
            // إعادة تمرير التوكن للصفحة لو صار خطأ
            ViewBag.Token = token;

            if (string.IsNullOrEmpty(token))
            {
                ViewBag.Message = "الرابط غير صالح.";
                ViewBag.ShowModal = true;
                return View();
            }

            // التحقق من وجود المستخدم بالتوكن
            var user = _context.Users.SingleOrDefault(u => u.ResetToken == token);

            if (user == null || !user.ResetTokenExpiry.HasValue || user.ResetTokenExpiry < DateTime.Now)
            {
                ViewBag.Message = "الرابط غير صالح أو انتهت صلاحيته.";
                ViewBag.ShowModal = true;
                return View();
            }

            // التحقق من شروط الباسورد الجديدة
            string passwordPattern = @"^(?=.*[A-Z])(?=.*\d).{8,}$";
            if (!Regex.IsMatch(newPassword, passwordPattern))
            {
                ViewBag.Message = "كلمة المرور الجديدة يجب أن تحتوي على 8 أحرف على الأقل، حرف كبير ورقم واحد على الأقل.";
                ViewBag.ShowModal = true;
                return View();
            }

            // التحقق من تطابق الباسورد
            if (newPassword != confirmPassword)
            {
                ViewBag.Message = "كلمتا المرور غير متطابقتين.";
                ViewBag.ShowModal = true;
                return View();
            }

            // تحديث كلمة المرور
            user.Pass = HashPassword(newPassword);

            // حذف التوكن لأن العملية تمت بنجاح
            user.ResetToken = null;
            user.ResetTokenExpiry = null;

            _context.SaveChanges();

            ViewBag.Message = "تم تغيير كلمة المرور بنجاح.";
            ViewBag.ShowModal = true;

            return View("Login");
        }


        public IActionResult ReviewerHome()
        {


            string email = HttpContext.Session.GetString("UserEmail");
            var userRole = HttpContext.Session.GetString("UserType"); // الاسم الصحيح

            var user = _context.Users.FirstOrDefault(u => u.Email == email);

            ViewBag.UserName = user?.Full_Name ?? "المستخدم";
            ViewBag.UserRole = userRole;

            if (string.IsNullOrEmpty(email))
                return RedirectToAction("Login");

            return View(user);
        }

        public IActionResult Home()
        {
            string email = HttpContext.Session.GetString("UserEmail");
            var userRole = HttpContext.Session.GetString("UserType"); // الاسم الصحيح

            if (string.IsNullOrEmpty(email))
                return RedirectToAction("Login");

            var user = _context.Users.FirstOrDefault(u => u.Email == email);

            ViewBag.UserName = user?.Full_Name ?? "المستخدم";
            ViewBag.UserRole = userRole;

            return View(user);
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear(); // مسح الجلسة بالكامل
            return RedirectToAction("Login", "Home"); // رجوع لصفحة تسجيل الدخول
        }

        public IActionResult Profile()
        {
            string email = HttpContext.Session.GetString("UserEmail");

            if (string.IsNullOrEmpty(email))
                return RedirectToAction("Login"); // إذا لم يكن مسجل الدخول

            var user = _context.Users.FirstOrDefault(u => u.Email == email);

            if (user == null)
                return RedirectToAction("Login"); // تأكد من وجود المستخدم

            return View(user); // تمرير النموذج للـ View
        }

        [HttpPost]
        public IActionResult UpdateProfile(AdvancedManufacturingCenterFabLab.Data.User model)
        {
            string email = HttpContext.Session.GetString("UserEmail");

            if (string.IsNullOrEmpty(email))
                return RedirectToAction("Login");

            var user = _context.Users.FirstOrDefault(u => u.Email == email);

            if (user == null)
                return RedirectToAction("Login");

            // تحديث البيانات — يمكنك اختيار الحقول اللي تسمحين بتعديلها
            user.Full_Name = model.Full_Name;
            user.Phone = model.Phone;
            user.Ext_Num = model.Ext_Num;
            user.CR_Number_User = model.CR_Number_User;
            user.Tax_Number_User = model.Tax_Number_User;
            user.NA_Number_User = model.NA_Number_User;


            // **مهم**: ما نسمح للمستخدم يغيّر إيميله  
            // user.Email = model.Email; ← ❌ لا تفعّلينها

            _context.SaveChanges();

            TempData["Success"] = "تم تحديث البيانات بنجاح ✔";

            return RedirectToAction("Profile");
        }


        [HttpGet]
        public async Task<IActionResult> CreateRequest1()
        {
            // جلب البريد من الجلسة
            string email = HttpContext.Session.GetString("UserEmail");

            if (string.IsNullOrEmpty(email))
                return RedirectToAction("Login", "Home");

            // جلب بيانات المستخدم مع التعامل مع القيم الفارغة
            var Client = await _context.Users
                .Where(u => u.Email == email)
                .Select(u => new {
                    Full_Name = u.Full_Name ?? "",
                    Email = u.Email ?? "",
                    Phone = u.Phone ?? "",
                    Ext_Num = u.Ext_Num ?? "",
                    Job_ID = u.Job_ID ?? "",
                    Affiliation_Status = u.Affiliation_Status ?? "",
                    CR_Number_User = u.CR_Number_User ?? "",
                    Tax_Number_User = u.Tax_Number_User ?? "",
                    NA_Number_User = u.NA_Number_User ?? "",
                    IsIAU = u.IsIAU.HasValue ? (u.IsIAU.Value ? "True" : "False") : ""

                })
                .FirstOrDefaultAsync();

            if (Client == null)
                return RedirectToAction("Login", "Home");

            // نرسل معلومات المستخدم للواجهة فقط للعرض
            ViewBag.Full_Name = Client.Full_Name;
            ViewBag.Email = Client.Email;
            ViewBag.Phone = Client.Phone;
            ViewBag.Ext_Num = Client.Ext_Num;
            ViewBag.IsIAU = Client.IsIAU;
            ViewBag.Job_ID = Client.Job_ID;
            ViewBag.Affiliation_Status = Client.Affiliation_Status;
            ViewBag.CR_Number_User = Client.CR_Number_User;
            ViewBag.Tax_Number_User = Client.Tax_Number_User;
            ViewBag.NA_Number_User = Client.NA_Number_User;

            // استخدم هذا إذا تريد Order من Models
            return View(new AdvancedManufacturingCenterFabLab.Models.Order());
        }

        [HttpPost]
        public async Task<IActionResult> CreateRequest1(
       AdvancedManufacturingCenterFabLab.Data.Order model,
       IFormFile NationalAddressFile,
       IFormFile CRFile,
       IFormFile TaxFile,
       List<IFormFile> FilesUploaded,
       List<IFormFile> AttachmentsUploaded)
        {
            var userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null)
                return RedirectToAction("Login", "Home");

            model.UserID = userId.Value;
            model.Submit_Date = DateTime.Now;
            model.Status = "تحت المعالجة";
            model.ReviewerStage = "المشرف";

            string uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Upload");
            if (!Directory.Exists(uploadPath))
                Directory.CreateDirectory(uploadPath);

            // دالة لمعاملة اسماء الملفات
            string CleanFileName(string fileName)
            {
                // محاولة إصلاح الترميز إذا جاي بصيغة Latin1
                byte[] bytes = Encoding.GetEncoding("ISO-8859-1").GetBytes(fileName);
                string utf8Name = Encoding.UTF8.GetString(bytes);

                // استبدال الفراغات
                utf8Name = utf8Name.Replace(" ", "_");

                // إزالة المحارف غير الصالحة
                foreach (char c in Path.GetInvalidFileNameChars())
                {
                    utf8Name = utf8Name.Replace(c.ToString(), "");
                }

                return utf8Name;
            }


            // حفظ ملفات التصميم
            if (FilesUploaded != null && FilesUploaded.Count > 0)
            {
                List<string> savedFiles = new List<string>();
                foreach (var file in FilesUploaded)
                {
                    if (file.Length > 0)
                    {
                        string safeName = CleanFileName(file.FileName);
                        string uniqueFileName = $"{Guid.NewGuid()}_{safeName}";
                        string filePath = Path.Combine(uploadPath, uniqueFileName);
                        using (var stream = new FileStream(filePath, FileMode.Create))
                            await file.CopyToAsync(stream);

                        savedFiles.Add(uniqueFileName);
                    }
                }
                model.Files = string.Join(";", savedFiles);
            }

            // حفظ المرفقات
            if (AttachmentsUploaded != null && AttachmentsUploaded.Count > 0)
            {
                List<string> savedAttachments = new List<string>();
                foreach (var file in AttachmentsUploaded)
                {
                    if (file.Length > 0)
                    {
                        string safeName = CleanFileName(file.FileName);
                        string uniqueFileName = $"{Guid.NewGuid()}_{safeName}";
                        string filePath = Path.Combine(uploadPath, uniqueFileName);
                        using (var stream = new FileStream(filePath, FileMode.Create))
                            await file.CopyToAsync(stream);

                        savedAttachments.Add(uniqueFileName);
                    }
                }
                model.Attachments = string.Join(";", savedAttachments);
            }

            // حفظ ملف العنوان الوطني
            if (NationalAddressFile != null && NationalAddressFile.Length > 0)
            {
                string safeName = CleanFileName(NationalAddressFile.FileName);
                string uniqueFileName = $"{Guid.NewGuid()}_{safeName}";
                string path = Path.Combine(uploadPath, uniqueFileName);
                using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
                await NationalAddressFile.CopyToAsync(stream);
                model.National_Address_File = uniqueFileName;
            }

            // حفظ ملف السجل التجاري
            if (CRFile != null && CRFile.Length > 0)
            {
                string safeName = CleanFileName(CRFile.FileName);
                string uniqueFileName = $"{Guid.NewGuid()}_{safeName}";
                string path = Path.Combine(uploadPath, uniqueFileName);
                using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
                await CRFile.CopyToAsync(stream);
                model.CR_File = uniqueFileName;
            }

            // حفظ ملف الرقم الضريبي
            if (TaxFile != null && TaxFile.Length > 0)
            {
                string safeName = CleanFileName(TaxFile.FileName);
                string uniqueFileName = $"{Guid.NewGuid()}_{safeName}";
                string path = Path.Combine(uploadPath, uniqueFileName);
                using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
                await TaxFile.CopyToAsync(stream);
                model.Tax_File = uniqueFileName;
            }



            _context.Orders.Add(model);
            await _context.SaveChangesAsync();


            var user = await _context.Users
            .FirstOrDefaultAsync(u => u.ID == model.UserID);

            if (user != null && !string.IsNullOrEmpty(user.Email))
            {
                SendClientNotification(
                    user.Email,     // إيميل العميل
                    model.Status,   // "تحت المعالجة"
                    model.ID        // رقم الطلب
                );
            }

            return RedirectToAction("MyRequests", "Orders");
        }



        // داخل HomeController
        public async Task<IActionResult> Reviewers()
        {
            var reviewerTypes = new[]
            {
        "المشرف",
        "مدير فني",
        "فني إنتاج",
        "لجنة الاعتماد",
        "مدقق إداري"
    };

            var reviewers = await _context.Users
                .Where(u => reviewerTypes.Contains(u.User_Type))
                .ToListAsync();

            return View(reviewers);
        }



        // صفحة الطلبات الجديدة لكل مراجع
        public async Task<IActionResult> RecentRequests(int page = 1)
        {
            int pageSize = 5; // عدد الطلبات في الصفحة

            // بيانات المستخدم من السيشن
            var userId = HttpContext.Session.GetInt32("UserID");
            var userRole = HttpContext.Session.GetString("UserType");
            string email = HttpContext.Session.GetString("UserEmail");

            if (string.IsNullOrEmpty(email))
                return RedirectToAction("Login");

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);

            ViewBag.UserName = user?.Full_Name ?? "المستخدم";
            ViewBag.UserRole = userRole;

            if (string.IsNullOrEmpty(userRole))
                return RedirectToAction("Login", "Home");

    

            IQueryable<AdvancedManufacturingCenterFabLab.Data.Order> orders =
    _context.Orders
        .AsNoTracking()
        .Include(o => o.User);



            // فلترة حسب الدور
            if (userRole == "المشرف")
            {
                orders = orders.Where(o =>
                    o.Status == "تحت المعالجة" ||
                    o.Status == "قيد التحقق من الدفع");
            }
            else if (userRole == "مدير فني")
            {
                orders = orders.Where(o =>
                    o.Status == "بانتظار رد المدير الفني" ||
                    o.Status == "بانتظار رد العميل على السعر الصادر");
            }
            else if (userRole == "لجنة اعتماد")
            {
                orders = orders.Where(o =>
                    o.Status == "بانتظار رد لجنة الاعتماد" ||
                    o.Status == "بانتظار رد العميل على السعر الصادر");
            }
            else if (userRole == "فني إنتاج")
            {
                orders = orders.Where(o =>
                    o.Status == "مدفوع" ||
                    o.Status == "تحت التنفيذ" ||
                    o.Status == "جدولة التصنيع" ||
                    o.Status == "بدء التصنيع" ||
                    o.Status == "جاهز للتسليم" ||
                    o.Status == "إصدار الفاتورة");
            }
            else if (userRole == "مدقق إداري")
            {
                orders = orders.Where(o =>
                    o.Status == "تحت المعالجة" ||
                    o.Status == "يحتاج إلى تعديل" ||
                    o.Status == "بانتظار رد لجنة الاعتماد" ||
                    o.Status == "بانتظار رد العميل على السعر الصادر" ||
                    o.Status == "إعادة رفع الإيصال" ||
                    o.Status == "مدفوع" ||
                    o.Status == "تحت التنفيذ" ||
                    o.Status == "جدولة التصنيع" ||
                    o.Status == "بدء التصنيع" ||
                    o.Status == "جاهز للتسليم" ||
                    o.Status == "إصدار الفاتورة");
            }

            // ترتيب
            orders = orders.OrderByDescending(o => o.Submit_Date);

            // إجمالي الطلبات (بعد الفلترة)
            int totalOrders = await orders.CountAsync();

            // Pagination
            var pagedOrders = await orders
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // معلومات الصفحات
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalOrders / (double)pageSize);

            return View(pagedOrders);
        }

        public IActionResult ViewRequestForReviewer(int id)
        {
            // قراءة نوع المستخدم من السيشن
            var userType = HttpContext.Session.GetString("UserType");

            if (string.IsNullOrEmpty(userType))
                return RedirectToAction("Login", "Home");

            // التوجيه حسب نوع المستخدم
            switch (userType)
            {
                case "المشرف":
                    return RedirectToAction("View_Application_Supervisor", "Home", new { id = id });

                case "مدير فني":
                    return RedirectToAction("View_Application_TechnicalDirector", "Home", new { id = id });

                case "لجنة اعتماد":
                    return RedirectToAction("View_Application_AccreditationCommittee", "Home", new { id = id });

                case "فني إنتاج":
                    return RedirectToAction("View_Application_ProductionTechnician", "Home", new { id = id });

                case "مدقق إداري":
                    return RedirectToAction("ViewRequest", "Home", new { id = id });

                default:
                    return RedirectToAction("Login", "Home");
            }
        }

        public async Task<IActionResult> View_Application_Supervisor(int id)
        {

            // التحقق من الصلاحية
            var userType = HttpContext.Session.GetString("UserType");
            if (userType != "المشرف")
                return RedirectToAction("Login", "Home");
            //ايميل المراجع
            string reviewerEmail = HttpContext.Session.GetString("UserEmail");

            // جلب الطلب مع صاحب الطلب
            var order = await _context.Orders
                .Include(o => o.User)
                .FirstOrDefaultAsync(o => o.ID == id);

            if (order == null)
                return NotFound();

            if (order.User == null)
                return NotFound("الطلب غير مرتبط بأي مستخدم");

            // بيانات صاحب الطلب
            ViewBag.Full_Name = order.User.Full_Name ?? "";
            ViewBag.Email = order.User.Email ?? "";
            ViewBag.Phone = order.User.Phone ?? "";
            ViewBag.Ext_Num = order.User.Ext_Num ?? "";
            ViewBag.Job_ID = order.User.Job_ID ?? "";
            ViewBag.Affiliation_Status = order.User.Affiliation_Status ?? "";
            ViewBag.IsIAU = order.User.IsIAU.HasValue
                                ? (order.User.IsIAU.Value ? "True" : "False")
                                : "";

            return View(order);
        }


        [HttpPost]
        public IActionResult SupervisorDecision(int ID, string decision, string reason)
        {
            var order = _context.Orders.FirstOrDefault(o => o.ID == ID);

            if (order == null)
                return NotFound();

            // اسم المشرف من السيشن
            var supervisorName = HttpContext.Session.GetString("UserFullName");

            order.SupervisorName = supervisorName;
            order.SupervisionDate = DateTime.Now;
            //order.ReviewerStage = decision == "approved" ? "SupervisorApproved" : "SupervisorNeedsEdit";
            order.Reason = reason;

            // إضافة الاختبار مراحل المراجعة
            switch (decision)
            {
                case "approved":
                    order.ReviewerStage = "مدير فني";
                    break;

                case "need-more-information":
                    order.ReviewerStage = "العميل";
                    break;

                case "retry-payment":
                    order.ReviewerStage = "العميل";
                    break;

                case "stop-order":
                    order.ReviewerStage = "المشرف";
                    break;

                case "paid":
                    order.ReviewerStage = "فني إنتاج";
                    break;

            }


            _context.SaveChanges();

            return RedirectToAction("View_Application_Supervisor", new { id = ID });
        }


        [HttpPost]
        public IActionResult SubmitSupervisorDecision(int orderId, string decision, string reason)
        {
            var userName = HttpContext.Session.GetString("UserName");
            string email = HttpContext.Session.GetString("UserEmail");

            if (userName == null)
                return RedirectToAction("Login", "Home");

            var order = _context.Orders.FirstOrDefault(o => o.ID == orderId);

            if (order == null)
                return NotFound();

            // إضافة الاختبار مراحل المراجعة
            if (decision == "approved")
            {
                order.Status = "بانتظار رد المدير الفني";
                order.Reason = null;
                order.ReviewerStage = "مدير فني";

            }
            else if (decision == "need-more-information")
            {
                order.Status = "يحتاج إلى تعديل";
                order.Reason = reason;
                order.ReviewerStage = "العميل";

            }

            else if (decision == "retry-payment")
            {
                order.Status = "إعادة رفع الإيصال";
                order.ReviewerStage = "العميل";

            }

            else if (decision == "stop-order")
            {
                order.Status = "إيقاف بسبب فشل الدفع";
                order.Reason = reason;
                order.ReviewerStage = "المشرف";
            }
            else if (decision == "paid")
            {
                order.Status = "مدفوع";
                order.ReviewerStage = "فني إنتاج";
            }

            order.SupervisorName = userName;
            order.SupervisionDate = DateTime.Now;



            _context.SaveChanges();


            // جلب إيميل العميل
            var user = _context.Users
                .FirstOrDefault(u => u.ID == order.UserID);

            if (user != null && !string.IsNullOrEmpty(user.Email))
            {
                SendClientNotification(
                    user.Email,
                    order.Status,
                    order.ID
                );
            }

            return RedirectToAction("RecentRequests", "Home");
        }

        public async Task<IActionResult> View_Application_TechnicalDirector(int id)
        {
            // التحقق من الصلاحية
            var userType = HttpContext.Session.GetString("UserType");
            if (userType != "مدير فني")
                return RedirectToAction("Login", "Home");
            //ايميل المراجع
            string reviewerEmail = HttpContext.Session.GetString("UserEmail");

            // جلب الطلب مع صاحب الطلب
            var order = await _context.Orders
                .Include(o => o.User)
                .FirstOrDefaultAsync(o => o.ID == id);

            if (order == null)
                return NotFound();

            if (order.User == null)
                return NotFound("الطلب غير مرتبط بأي مستخدم");

            // بيانات صاحب الطلب
            ViewBag.Full_Name = order.User.Full_Name ?? "";
            ViewBag.Email = order.User.Email ?? "";
            ViewBag.Phone = order.User.Phone ?? "";
            ViewBag.Ext_Num = order.User.Ext_Num ?? "";
            ViewBag.Job_ID = order.User.Job_ID ?? "";
            ViewBag.Affiliation_Status = order.User.Affiliation_Status ?? "";
            ViewBag.IsIAU = order.User.IsIAU.HasValue
                                ? (order.User.IsIAU.Value ? "True" : "False")
                                : "";

            return View(order);
        }


        [HttpPost]
        public IActionResult SubmitTechnicalDirectorDecision(int orderId, string decision, string price, string reason)
        {
            var userName = HttpContext.Session.GetString("UserName");
            var order = _context.Orders.FirstOrDefault(o => o.ID == orderId);

            if (order == null)
                return NotFound();

            if (decision == "issuePrice")
            {
                decimal parsedPrice;

                if (decimal.TryParse(price, out parsedPrice))
                {
                    order.Price = parsedPrice;
                }
                else
                {
                    ModelState.AddModelError("", "صيغة السعر غير صحيحة");
                    return View("View_Application_TechnicalDirector", order);
                }

                order.Status = "بانتظار رد العميل على السعر الصادر";
                order.ReviewerStage = "العميل";
                order.Reason = null;
            }
            else if (decision == "internalApproval")
            {
                order.Status = "بانتظار رد لجنة الاعتماد";
                order.Price = null;
                order.ReviewerStage = "لجنة الاعتماد";
                order.Reason = null;

            }
            else if (decision == "reject")
            {
                order.Status = "مرفوض";
                order.Price = null;
                order.ReviewerStage = "العميل";
                order.Reason = reason;
            }

            order.TechnicalManagerName = userName;
            order.TechnicalDecisionDate = DateTime.Now;

            _context.SaveChanges();

            // جلب إيميل العميل
            var user = _context.Users
                .FirstOrDefault(u => u.ID == order.UserID);

            if (user != null && !string.IsNullOrEmpty(user.Email))
            {
                SendClientNotification(
                    user.Email,
                    order.Status,
                    order.ID
                );
            }

            return RedirectToAction("RecentRequests", "Home");
        }


        public async Task<IActionResult> View_Application_AccreditationCommittee(int id)
        {
            // التأكد من تسجيل الدخول
            var userType = HttpContext.Session.GetString("UserType");
            if (userType != "لجنة اعتماد")
                return RedirectToAction("Login", "Home");

            //ايميل المراجع
            string reviewerEmail = HttpContext.Session.GetString("UserEmail");

            // جلب الطلب مع صاحب الطلب
            var order = await _context.Orders
                .Include(o => o.User)
                .FirstOrDefaultAsync(o => o.ID == id);

            if (order == null)
                return NotFound();

            if (order.User == null)
                return NotFound("الطلب غير مرتبط بأي مستخدم");

            // بيانات صاحب الطلب
            ViewBag.Full_Name = order.User.Full_Name ?? "";
            ViewBag.Email = order.User.Email ?? "";
            ViewBag.Phone = order.User.Phone ?? "";
            ViewBag.Ext_Num = order.User.Ext_Num ?? "";
            ViewBag.Job_ID = order.User.Job_ID ?? "";
            ViewBag.Affiliation_Status = order.User.Affiliation_Status ?? "";
            ViewBag.IsIAU = order.User.IsIAU.HasValue
                                ? (order.User.IsIAU.Value ? "True" : "False")
                                : "";

            return View(order);
        }

        [HttpPost]
        public IActionResult SubmitAccreditationDecision(int orderId, string decision, string price, string reason)
        {
            var userName = HttpContext.Session.GetString("UserName") ?? "غير معروف";

            var order = _context.Orders.FirstOrDefault(o => o.ID == orderId);
            if (order == null) return NotFound();

            if (decision == "issuePrice")
            {
                if (decimal.TryParse(price, out decimal parsedPrice))
                {
                    order.Price = parsedPrice;
                    order.Status = "بانتظار رد العميل على السعر الصادر";
                    order.ReviewerStage = "العميل";
                    order.Reason = null;
                }
                else
                {
                    ModelState.AddModelError("", "صيغة السعر غير صحيحة");
                    return View("View_Application_AccreditationCommittee", order);
                }
            }
            else if (decision == "reject")
            {
                order.Status = "مرفوض";
                order.Reason = reason;
                order.Price = null;
                order.ReviewerStage = "لجنة الاعتماد";
            }

            // حفظ اسم المراجع والتاريخ
            order.AccreditationCommitteeName = userName;
            order.AccreditationDate = DateTime.Now;

            _context.SaveChanges();

            // جلب إيميل العميل
            var user = _context.Users
                .FirstOrDefault(u => u.ID == order.UserID);

            if (user != null && !string.IsNullOrEmpty(user.Email))
            {
                SendClientNotification(
                    user.Email,
                    order.Status,
                    order.ID
                );
            }

            return RedirectToAction("RecentRequests", "Home");
        }



        public async Task<IActionResult> EditRequest(int id)
        {

            // جلب البريد من الجلسة
            string email = HttpContext.Session.GetString("UserEmail");

            if (string.IsNullOrEmpty(email))
                return RedirectToAction("Login", "Home");

            // جلب بيانات المستخدم مع التعامل مع القيم الفارغة
            var Client = await _context.Users
                .Where(u => u.Email == email)
                .Select(u => new {
                    Full_Name = u.Full_Name ?? "",
                    Email = u.Email ?? "",
                    Phone = u.Phone ?? "",
                    Ext_Num = u.Ext_Num ?? "",
                    Job_ID = u.Job_ID ?? "",
                    Affiliation_Status = u.Affiliation_Status ?? "",
                    IsIAU = u.IsIAU.HasValue ? (u.IsIAU.Value ? "True" : "False") : ""

                })
                .FirstOrDefaultAsync();

            if (Client == null)
                return RedirectToAction("Login", "Home");

            // نرسل معلومات المستخدم للواجهة فقط للعرض
            ViewBag.Full_Name = Client.Full_Name;
            ViewBag.Email = Client.Email;
            ViewBag.Phone = Client.Phone;
            ViewBag.Ext_Num = Client.Ext_Num;
            ViewBag.IsIAU = Client.IsIAU;
            ViewBag.Job_ID = Client.Job_ID;
            ViewBag.Affiliation_Status = Client.Affiliation_Status;


            var order = await _context.Orders.FindAsync(id);
            if (order == null) return NotFound();

            // التأكد أن المستخدم هو صاحب الطلب
            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null || order.UserID != userId)
                return Unauthorized();

            var model = new AdvancedManufacturingCenterFabLab.Models.Order
            {
                ID = order.ID,
                UserID = order.UserID,
                User = order.User,
                Organization_Name = order.Organization_Name,
                College = order.College,
                Department = order.Department,
                CR_Num = order.CR_Num,
                CR_File = order.CR_File,
                Tax_Num = order.Tax_Num,
                Tax_File = order.Tax_File,
                National_Address = order.National_Address,
                National_Address_File = order.National_Address_File,
                Service_Type = order.Service_Type,
                ServiceDetails = order.ServiceDetails,
                Proposed_Date = order.Proposed_Date,
                Description = order.Description,
                Files = order.Files,
                Attachments = order.Attachments,
                ReviewerStage = order.ReviewerStage,
                Price = order.Price,
                Status = order.Status,
                Reason = order.Reason,
                Invoice = order.Invoice,

            };

            LoadDropDowns(order.Service_Type, order.ServiceDetails);

            return View(model);
        }

        private void LoadDropDowns(string selectedServiceType = null, string selectedServiceDetails = null)
        {
            ViewBag.Organizations = new List<SelectListItem>
    {
        new SelectListItem { Text = "جامعة الإمام عبدالرحمن بن فيصل", Value = "جامعة الإمام عبدالرحمن بن فيصل" },
        new SelectListItem { Text = "أرامكو", Value = "أرامكو" },
        new SelectListItem { Text = "أخرى", Value = "أخرى" }
    };

            ViewBag.ServiceTypes = new List<SelectListItem>
    {
        new SelectListItem { Text = "طباعة ثلاثية الأبعاد", Value = "3d" },
        new SelectListItem { Text = "نقش ليزر", Value = "laser" },
        new SelectListItem { Text = "قطع", Value = "cut" },
        new SelectListItem { Text = "تصميم", Value = "design" }
    };

            List<string> detailsOptions = new List<string>();
            switch (selectedServiceType)
            {
                case "3d":
                    detailsOptions = new List<string> { "PLA", "ABS", "PETG", "Resin", "Nylon" };
                    break;
                case "laser":
                    detailsOptions = new List<string> { "خشب", "أكريليك", "جلد", "زجاج", "معدن" };
                    break;
                case "cut":
                    detailsOptions = new List<string> { "قص خشب", "قص أكريليك", "قص فينيل", "قص قماش" };
                    break;
                case "design":
                    detailsOptions = new List<string> { "تصميم ميكانيكي", "تصميم منتج", "تصميم شعار", "نمذجة ثلاثية الأبعاد" };
                    break;
            }

            ViewBag.ServiceDetails = detailsOptions.Select(opt => new SelectListItem
            {
                Value = opt,
                Text = opt,
                Selected = (opt == selectedServiceDetails)
            }).ToList();
        }

        [HttpPost]
        public async Task<IActionResult> EditRequest(
    AdvancedManufacturingCenterFabLab.Models.Order model,
    IFormFile NationalAddressFile,
    IFormFile CRFile,
    IFormFile TaxFile,
    List<IFormFile> FilesUploaded,
    List<IFormFile> AttachmentsUploaded,
    List<string> DesignFilesToDelete,
    List<string> AttachmentsToDelete)
        {
            var order = await _context.Orders.FindAsync(model.ID);
            if (order == null) return NotFound();

            int? userId = HttpContext.Session.GetInt32("UserID");
            if (userId == null || order.UserID != userId)
                return Unauthorized();

            // تحديث الحقول الأساسية
            order.Organization_Name = model.Organization_Name;
            order.College = model.College;
            order.Department = model.Department;
            order.Service_Type = model.Service_Type;
            order.ServiceDetails = model.ServiceDetails;
            order.Proposed_Date = model.Proposed_Date;
            order.Description = model.Description;
            order.CR_Num = model.CR_Num;
            order.Tax_Num = model.Tax_Num;
            order.National_Address = model.National_Address;

            string uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Upload");
            if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);

            string CleanFileName(string fileName)
            {
                byte[] bytes = Encoding.GetEncoding("ISO-8859-1").GetBytes(fileName);
                string utf8Name = Encoding.UTF8.GetString(bytes).Replace(" ", "_");
                foreach (char c in Path.GetInvalidFileNameChars())
                    utf8Name = utf8Name.Replace(c.ToString(), "");
                return utf8Name;
            }

            // حذف الملفات القديمة إذا طلب المستخدم
            void DeleteFiles(ref string filesStr, List<string> toDelete)
            {
                if (string.IsNullOrEmpty(filesStr) || toDelete == null) return;
                var filesList = filesStr.Split(';').ToList();
                foreach (var f in toDelete)
                {
                    if (filesList.Contains(f))
                    {
                        filesList.Remove(f);
                        var fullPath = Path.Combine(uploadPath, f);
                        if (System.IO.File.Exists(fullPath))
                            System.IO.File.Delete(fullPath);
                    }
                }
                filesStr = string.Join(";", filesList);
            }

            // 🔹 تعديل هنا فقط
            string tempFiles = order.Files;
            DeleteFiles(ref tempFiles, DesignFilesToDelete);
            order.Files = tempFiles;

            string tempAttachments = order.Attachments;
            DeleteFiles(ref tempAttachments, AttachmentsToDelete);
            order.Attachments = tempAttachments;

            // 🔹 تعديل هنا فقط: دعم حذف الملفات الفردية
            if (!string.IsNullOrEmpty(order.CR_File) && Request.Form["CRFileToDelete"] == "true")
            {
                var fullPath = Path.Combine(uploadPath, order.CR_File);
                if (System.IO.File.Exists(fullPath))
                    System.IO.File.Delete(fullPath);
                order.CR_File = null;
            }

            if (!string.IsNullOrEmpty(order.Tax_File) && Request.Form["TaxFileToDelete"] == "true")
            {
                var fullPath = Path.Combine(uploadPath, order.Tax_File);
                if (System.IO.File.Exists(fullPath))
                    System.IO.File.Delete(fullPath);
                order.Tax_File = null;
            }

            if (!string.IsNullOrEmpty(order.National_Address_File) && Request.Form["NationalAddressFileToDelete"] == "true")
            {
                var fullPath = Path.Combine(uploadPath, order.National_Address_File);
                if (System.IO.File.Exists(fullPath))
                    System.IO.File.Delete(fullPath);
                order.National_Address_File = null;
            }

            // رفع الملفات الجديدة
            if (FilesUploaded != null && FilesUploaded.Any())
            {
                List<string> newFiles = new List<string>();
                foreach (var file in FilesUploaded)
                {
                    string safeName = CleanFileName(file.FileName);
                    string fname = $"{Guid.NewGuid()}_{safeName}";
                    using var stream = new FileStream(Path.Combine(uploadPath, fname), FileMode.Create);
                    await file.CopyToAsync(stream);
                    newFiles.Add(fname);
                }

                order.Files = string.IsNullOrEmpty(order.Files)
                    ? string.Join(";", newFiles)
                    : order.Files + ";" + string.Join(";", newFiles);
            }

            if (AttachmentsUploaded != null && AttachmentsUploaded.Any())
            {
                List<string> newAttach = new List<string>();
                foreach (var file in AttachmentsUploaded)
                {
                    string safeName = CleanFileName(file.FileName);
                    string fname = $"{Guid.NewGuid()}_{safeName}";
                    using var stream = new FileStream(Path.Combine(uploadPath, fname), FileMode.Create);
                    await file.CopyToAsync(stream);
                    newAttach.Add(fname);
                }

                order.Attachments = string.IsNullOrEmpty(order.Attachments)
                    ? string.Join(";", newAttach)
                    : order.Attachments + ";" + string.Join(";", newAttach);
            }

            // تحديث CR, Tax, NationalAddress كما في كودك الحالي
            if (CRFile != null && CRFile.Length > 0)
            {
                string name = CleanFileName(CRFile.FileName);
                string fileName = $"{Guid.NewGuid()}_{name}";
                using var stream = new FileStream(Path.Combine(uploadPath, fileName), FileMode.Create);
                await CRFile.CopyToAsync(stream);
                order.CR_File = fileName;
                //order.CR_Num = model.CR_Num;
            }

            if (TaxFile != null && TaxFile.Length > 0)
            {
                string name = CleanFileName(TaxFile.FileName);
                string fileName = $"{Guid.NewGuid()}_{name}";
                using var stream = new FileStream(Path.Combine(uploadPath, fileName), FileMode.Create);
                await TaxFile.CopyToAsync(stream);
                order.Tax_File = fileName;
                //order.Tax_Num = model.Tax_Num;
            }

            if (NationalAddressFile != null && NationalAddressFile.Length > 0)
            {
                string name = CleanFileName(NationalAddressFile.FileName);
                string fileName = $"{Guid.NewGuid()}_{name}";
                using var stream = new FileStream(Path.Combine(uploadPath, fileName), FileMode.Create);
                await NationalAddressFile.CopyToAsync(stream);
                order.National_Address_File = fileName;
            }

            order.Status = "تحت المعالجة";
            order.ReviewerStage = "المشرف";


            await _context.SaveChangesAsync();
            return RedirectToAction("MyRequests", "Orders");
        }

        public IActionResult View_Application_Applicant(int id)
        {
            var order = _context.Orders
                .Include(o => o.User)
                .FirstOrDefault(o => o.ID == id);

            return View(order);
        }


        [HttpPost]
        public async Task<IActionResult> View_Application_Applicant(int orderId, string decision, string cancelReason, AdvancedManufacturingCenterFabLab.Data.Order model,
       IFormFile Transfer_File)
        {
            var order = _context.Orders.FirstOrDefault(o => o.ID == orderId);
            if (order == null)
                return NotFound();

            order.Decision = decision;
            order.Reason = decision == "cancelled" ? cancelReason : null;
            order.Status = (decision == "approved") ? "قيد التحقق من الدفع" :
                           (decision == "cancelled") ? "ملغى" : order.Status;

            string uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Upload");
            if (!Directory.Exists(uploadPath))
                Directory.CreateDirectory(uploadPath);

            string CleanFileName(string fileName)
            {
                // محاولة إصلاح الترميز إذا جاي بصيغة Latin1
                byte[] bytes = Encoding.GetEncoding("ISO-8859-1").GetBytes(fileName);
                string utf8Name = Encoding.UTF8.GetString(bytes);

                // استبدال الفراغات
                utf8Name = utf8Name.Replace(" ", "_");

                // إزالة المحارف غير الصالحة
                foreach (char c in Path.GetInvalidFileNameChars())
                {
                    utf8Name = utf8Name.Replace(c.ToString(), "");
                }

                return utf8Name;
            }

            if (Transfer_File != null && Transfer_File.Length > 0)
            {
                string safeName = CleanFileName(Transfer_File.FileName);
                string uniqueFileName = $"{Guid.NewGuid()}_{safeName}";
                string path = Path.Combine(uploadPath, uniqueFileName);
                using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
                await Transfer_File.CopyToAsync(stream);
                order.Transfer_File = uniqueFileName;

            }

            await _context.SaveChangesAsync();

            TempData["Message"] = "تم حفظ القرار بنجاح";
            // إعادة التوجيه حسب الحالة
            if (order.Status == "قيد التحقق من الدفع")
            {
                order.ReviewerStage = "المشرف";
                return RedirectToAction("MyRequests", "Orders");
            }
            else if (order.Status == "ملغى")
            {
                order.ReviewerStage = "العميل";
                // جلب إيميل العميل
                var user = _context.Users
                    .FirstOrDefault(u => u.ID == order.UserID);

                if (user != null && !string.IsNullOrEmpty(user.Email))
                {
                    SendClientNotification(
                        user.Email,
                        order.Status,
                        order.ID
                    );
                }
                return RedirectToAction("ClosedRequests", "Home");
            }

            // افتراضيًا العودة لنفس الصفحة إذا لم يكن القرار واضح
            return RedirectToAction("View_Application_Applicant", new { id = orderId });
        }

        public async Task<IActionResult> View_Application_ProductionTechnician(int id)
        {
            // التحقق من الصلاحية
            var userType = HttpContext.Session.GetString("UserType");
            if (userType != "فني إنتاج")
                return RedirectToAction("Login", "Home");
            //ايميل المراجع
            string reviewerEmail = HttpContext.Session.GetString("UserEmail");

            // جلب الطلب مع صاحب الطلب
            var order = await _context.Orders
                .Include(o => o.User)
                .FirstOrDefaultAsync(o => o.ID == id);

            if (order == null)
                return NotFound();

            if (order.User == null)
                return NotFound("الطلب غير مرتبط بأي مستخدم");

            // بيانات صاحب الطلب
            ViewBag.Full_Name = order.User.Full_Name ?? "";
            ViewBag.Email = order.User.Email ?? "";
            ViewBag.Phone = order.User.Phone ?? "";
            ViewBag.Ext_Num = order.User.Ext_Num ?? "";
            ViewBag.Job_ID = order.User.Job_ID ?? "";
            ViewBag.Affiliation_Status = order.User.Affiliation_Status ?? "";
            ViewBag.IsIAU = order.User.IsIAU.HasValue
                                ? (order.User.IsIAU.Value ? "True" : "False")
                                : "";

            return View(order);
        }

        // إضافة Action جديدة لمعالجة تحديث الحالة
        [HttpPost]
        public async Task<IActionResult> UpdateOrderStatus(int orderId, string Status)
        {
            // التحقق من تسجيل الدخول
            var userType = HttpContext.Session.GetString("UserType");
            if (userType != "فني إنتاج")
                return RedirectToAction("Login", "Home");

            // جلب المستخدم
            string email = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(email))
                return RedirectToAction("Login", "Home");

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null)
                return RedirectToAction("Login", "Home");

            // جلب الطلب
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.ID == orderId);
            if (order == null)
                return NotFound();

            // تحديث الحالة واسم المراجع والتاريخ
            order.Status = Status;
            order.ProductionTechName = user.Full_Name; // تأكد أن حقل Reviewer_Name موجود في جدول Orders
            order.ProductionDate = DateTime.Now;      // تأكد أن حقل Review_Date موجود في جدول Orders
            order.ReviewerStage = "فني إنتاج";


            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "تم تحديث حالة الطلب بنجاح";
            return RedirectToAction("RecentRequests", new { id = orderId });
        }


        public async Task<IActionResult> PrintInvoice(int id)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .FirstOrDefaultAsync(o => o.ID == id);

            if (order == null)
                return NotFound();

            return View(order);
        }

        private void SendClientNotification(
            string clientEmail,
            string status,
            int orderId,
            string serviceReviewLink = "")
        {
            string subject = "";
            string body = "";

            switch (status)
            {
                case "تحت المعالجة":
                    subject = "تم استلام طلبك";
                    body = $"تم استلام طلبك رقم <b>{orderId}</b> بنجاح، وسيتم مراجعته من قبل الفريق المختص في أقرب وقت ممكن. سنوافيك بأي تحديث.";
                    break;

                case "يحتاج إلى تعديل":
                    subject = "مطلوب تعديل على طلبك";
                    body = $"طلبك رقم <b>{orderId}</b> يحتاج إلى بعض التعديلات. يرجى الدخول إلى حسابك والاطلاع على الملاحظات ثم تحديث الطلب لإكمال المعالجة.";
                    break;

                case "بانتظار رد العميل على السعر الصادر":
                    subject = "بانتظار ردك على عرض السعر";
                    body = $"تم إرسال عرض السعر الخاص بالطلب رقم <b>{orderId}</b>. يرجى مراجعة العرض والرد عليه بالموافقة أو الرفض لاستكمال الإجراءات.";
                    break;

                case "إعادة رفع الإيصال":
                    subject = "مطلوب إعادة رفع إيصال الدفع";
                    body = $"يرجى إعادة رفع إيصال الدفع للطلب رقم <b>{orderId}</b> بشكل واضح وصحيح حتى يتمكن الفريق من التحقق منه ومتابعة الطلب.";
                    break;

                case "مدفوع":
                    subject = "تم التحقق من الدفع";
                    body = $"تم التحقق من عملية الدفع للطلب رقم <b>{orderId}</b> بنجاح. جاري الآن متابعة تنفيذ الطلب، شكرًا لتعاونك.";
                    break;

                case "إيقاف بسبب فشل الدفع":
                    subject = "إيقاف الطلب بسبب فشل الدفع";
                    body = $"تم إيقاف الطلب رقم <b>{orderId}</b> بسبب عدم إتمام عملية الدفع بنجاح.";
                    break;

                case "ملغى":
                    subject = "تم إلغاء طلبك";
                    body = $"تم إلغاء الطلب رقم <b>{orderId}</b>. نأسف لعدم إكمال الطلب، ويسعدنا تقييمك للخدمة لتحسين تجربتك معنا.";
                    break;

                case "مرفوض":
                    subject = "تم رفض طلبك";
                    body = $"نأسف لإبلاغك بأنه تم رفض الطلب رقم <b>{orderId}</b> لعدم استيفائه الشروط المطلوبة. يمكنك تقييم تجربتك معنا لمساعدتنا على التحسين.";
                    break;

                case "جاهز للتسليم":
                    subject = "طلبك جاهز للتسليم";
                    body = $"يسعدنا إبلاغك بأن الطلب رقم <b>{orderId}</b> أصبح جاهزًا للتسليم.";
                    break;

                case "منفذ":
                    subject = "تم تنفيذ طلبك بنجاح";
                    body = $"تم تنفيذ الطلب رقم <b>{orderId}</b> بنجاح. نأمل أن تكون تجربتك معنا مرضية، ويسعدنا مشاركتك تقييم الخدمة.";
                    break;
            }

            MailMessage mail = new MailMessage
            {
                From = new MailAddress("roaaalorefann@gmail.com", "خدمة عملاء منصة AEMC"),
                Subject = subject,
                IsBodyHtml = true
            };

            mail.Body = $@"
<!DOCTYPE html>
<html lang='ar'>
<head>
    <meta charset='UTF-8'>
    <style>
        body {{
            font-family: 'Tahoma', sans-serif;
            background-color: #f8f9fc;
            direction: rtl;
            text-align: right;
        }}
        .container {{
            background: #ffffff;
            padding: 25px;
            border-radius: 12px;
            max-width: 600px;
            margin: 40px auto;
            box-shadow: 0 4px 15px rgba(0,0,0,0.1);
        }}
        .title {{
            font-size: 22px;
            font-weight: bold;
            color: #2a4d69;
            margin-bottom: 15px;
        }}
        .text {{
            font-size: 15px;
            margin-bottom: 20px;
            line-height: 1.8;
            color: #333;
        }}
        .btn {{
            display: inline-block;
            padding: 12px 25px;
            background: #2a4d69;
            color: white !important;
            text-decoration: none;
            border-radius: 8px;
            font-size: 16px;
            font-weight: bold;
        }}
        .footer {{
            margin-top: 25px;
            font-size: 13px;
            color: gray;
            text-align: center;
        }}
    </style>
</head>

<body>
    <div class='container'>
        <div class='title'>{subject}</div>

        <div class='text'>
            مرحباً <b>عميلنا العزيز</b>،
            <br><br>
            {body}
        </div>

        {(string.IsNullOrEmpty(serviceReviewLink) ? "" : $@"
        <div style='text-align:center; margin: 25px 0;'>
            <a href='{serviceReviewLink}' class='btn'>تقييم الخدمة</a>
        </div>")}

        <div class='footer'>
            هذا البريد أرسل تلقائياً، الرجاء عدم الرد عليه.<br>
            © AEMC 2026
        </div>
    </div>
</body>
</html>";

            mail.To.Add(clientEmail);

            SmtpClient smtp = new SmtpClient("smtp.gmail.com", 587)
            {
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential("roaaalorefann@gmail.com", "rpvycxnpjrjgyjei"),
                EnableSsl = true,
                Timeout = 120000
            };

            try
            {
                _logger.LogInformation("محاولة إرسال إشعار الطلب إلى: " + clientEmail);
                smtp.Send(mail);
                _logger.LogInformation("تم إرسال إشعار الطلب بنجاح إلى: " + clientEmail);
            }
            catch (Exception ex)
            {
                _logger.LogError("خطأ أثناء إرسال إشعار الطلب إلى: " + clientEmail + " | " + ex);
                throw;
            }
        }


        // باقي الصفحات ...
        public IActionResult Index() => View();
        public IActionResult ResetPassword() => View();
        public IActionResult AddReviewer() => View();
        public IActionResult EditReviewer() => View();
        public IActionResult Privacy() => View();
        public IActionResult MyRequests() => View();

        //public IActionResult View_Application_TechnicalDirector() => View();
        //public IActionResult ViewRequest() => View();

        public IActionResult StatisticalReports() => View();
        //public IActionResult View_Application_AccreditationCommittee() => View();
        //public IActionResult View_Application_ProductionTechnician() => View();
        //public IActionResult View_Application_Applicant() => View();

        //public IActionResult EditRequest() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
