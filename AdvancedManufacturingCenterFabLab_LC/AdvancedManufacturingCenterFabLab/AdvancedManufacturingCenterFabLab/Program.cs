using AdvancedManufacturingCenterFabLab.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ================================
// 1️⃣ إضافة DbContext للاتصال بقاعدة البيانات
// ================================
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ================================
// 2️⃣ إضافة MVC (Views & Controllers)
// ================================
builder.Services.AddControllersWithViews();

// ================================
// 3️⃣ إضافة Session لتخزين بيانات المستخدم بعد تسجيل الدخول
// ================================
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(1); // مدة الجلسة
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// ================================
// 4️⃣ إعدادات البيئة
// ================================
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts(); // حماية HSTS
}

// ================================
// 5️⃣ Middleware
// ================================
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// تفعيل Session قبل Authorization
app.UseSession();

app.UseAuthorization();

// ================================
// 6️⃣ خريطة التحكم (Routing)
// ================================
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// ================================
// 7️⃣ تشغيل التطبيق
// ================================
app.Run();
