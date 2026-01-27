//namespace AdvancedManufacturingCenterFabLab.Controllers
//{
//    public class ReviewersController
//    {
//    }
//}

using AdvancedManufacturingCenterFabLab.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AdvancedManufacturingCenterFabLab.Controllers
{
    public class ReviewersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReviewersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: تعديل مراجع
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var reviewer = await _context.Users.FindAsync(id);
            if (reviewer == null) return NotFound();

            // إعداد قائمة User_Type
            ViewBag.UserTypes = new SelectList(
                new List<string> { "مشرف", "مدير فني", "فني إنتاج", "لجنة الاعتماد", "مدقق إداري" },
                reviewer.User_Type
            );

            return View(reviewer);
        }

        // POST: حفظ تعديل مراجع
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(User model)
        {
            // إزالة التحقق عن كلمة المرور لأنها ليست مطلوبة عند التعديل
            ModelState.Remove("Pass");

            // إعادة تعبئة القائمة عند الحاجة
            ViewBag.UserTypes = new SelectList(
                new List<string> { "مشرف", "مدير فني", "فني إنتاج", "لجنة الاعتماد", "مدقق إداري" },
                model.User_Type
            );

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var existing = await _context.Users.FindAsync(model.ID);
            if (existing == null) return NotFound();

            existing.Full_Name = model.Full_Name;
            existing.User_Type = model.User_Type;
            //existing.Department = model.Department;
            existing.Phone = model.Phone;
            existing.Ext_Num = model.Ext_Num;
            existing.Email = model.Email;

            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }


        public async Task<IActionResult> Index(int page = 1)
        {
            int pageSize = 5;

            string email = HttpContext.Session.GetString("UserEmail");
            string userRole = HttpContext.Session.GetString("UserType");

            if (string.IsNullOrEmpty(email))
                return RedirectToAction("Login");

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);

            ViewBag.UserName = user?.Full_Name ?? "المستخدم";
            ViewBag.UserRole = userRole;

            var query = _context.Users
                .Where(u => u.User_Type != "Client")
                .OrderBy(u => u.ID);

            int totalItems = await query.CountAsync();

            var reviewers = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            return View(reviewers);
        }


        // ⭐ صفحة إنشاء مراجع جديد
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // ⭐ حفظ مراجع جديد
        [HttpPost]
        public async Task<IActionResult> Create(User model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // ⭐ التحقق من عدم تكرار البريد الإلكتروني
            bool emailExists = await _context.Users
                .AnyAsync(u => u.Email == model.Email);

            if (emailExists)
            {
                ModelState.AddModelError("Email", "البريد الإلكتروني مستخدم مسبقًا.");
                return View(model);
            }

            // ⭐ تشفير كلمة المرور قبل الحفظ
            model.Pass = ComputeSha256Hash(model.Pass);
            model.CreatedAt = DateTime.Now;

            _context.Users.Add(model);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        // دالة مساعدة لتشفير النص باستخدام SHA256
        private string ComputeSha256Hash(string rawData)
        {
            using (SHA256 sha256Hash = SHA256.Create())
            {
                byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(rawData));

                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }


        // ⭐ حذف مراجع
        public async Task<IActionResult> Delete(int id)
        {
            var reviewer = await _context.Users.FindAsync(id);

            if (reviewer == null)
                return NotFound();

            _context.Users.Remove(reviewer);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }
    }
}
