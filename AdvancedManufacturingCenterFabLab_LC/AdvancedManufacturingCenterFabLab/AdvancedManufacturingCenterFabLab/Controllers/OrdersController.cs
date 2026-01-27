
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AdvancedManufacturingCenterFabLab.Data;
using Microsoft.AspNetCore.Identity;
using System.Threading.Tasks;
using System.Linq;

namespace AdvancedManufacturingCenterFabLab.Controllers
{
    public class OrdersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OrdersController(ApplicationDbContext context)
        {
            _context = context;
        }


        // =====================================
        // صفحة "طلباتي" - عرض الطلبات حسب المستخدم
        // =====================================
        public async Task<IActionResult> MyRequests(int page = 1)
        {
            int pageSize = 10;

            string email = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(email))
                return RedirectToAction("Login", "Home");

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null)
                return RedirectToAction("Login", "Home");

            var query = _context.Orders
                .Where(o => o.UserID == user.ID)
                .OrderByDescending(o => o.Submit_Date);

            int totalItems = await query.CountAsync();

            var orders = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // منع null
            orders.ForEach(o =>
            {
                o.Service_Type ??= "";
                o.College ??= "";
                o.Status ??= "";
                o.Reason ??= "";
            });

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            return View("~/Views/Orders/MyRequests.cshtml", orders);
        }

        // =====================================
        // عرض تفاصيل طلب معين
        // =====================================
        public async Task<IActionResult> View(int id)
        {
            // جلب الطلب
            var order = await _context.Orders
                       .Include(o => o.User)
                       .FirstOrDefaultAsync(o => o.ID == id);

            if (order == null)
                return NotFound();

            // جلب البريد من السيشن
            string email = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(email))
                return RedirectToAction("Login", "Home");

            // جلب المستخدم
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null)
                return RedirectToAction("Login", "Home");

            // التحقق من ملكية الطلب
            if (order.UserID != user.ID)
                return Unauthorized();

            // ضمان عدم وجود null في بعض الحقول النصية
            order.Service_Type = order.Service_Type ?? "";
            order.College = order.College ?? "";
            order.Status = order.Status ?? "";
            order.Reason = order.Reason ?? "";

            return View(order);
        }
    }
}
