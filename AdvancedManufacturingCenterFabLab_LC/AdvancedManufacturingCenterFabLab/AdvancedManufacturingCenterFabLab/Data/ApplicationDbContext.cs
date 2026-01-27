using Microsoft.EntityFrameworkCore;

namespace AdvancedManufacturingCenterFabLab.Data
{
    // ========================
    // DbContext
    // ========================
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // DbSets
        public DbSet<User> Users { get; set; }
        public DbSet<Order> Orders { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // استخدام أسماء جداول آمنة (تجنب الكلمات المحجوزة)
            modelBuilder.Entity<User>().ToTable("Users");
            modelBuilder.Entity<Order>().ToTable("Order");

            // إعداد العلاقة بين الطلب والمستخدم
            modelBuilder.Entity<Order>()
                .HasOne(o => o.User)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.UserID)
                .OnDelete(DeleteBehavior.SetNull);

            // تحديد نوع العمود Price في جدول Orders
            modelBuilder.Entity<Order>()
                .Property(o => o.Price)
                .HasColumnType("decimal(18,2)");

            base.OnModelCreating(modelBuilder);
        }
    }

    // ========================
    // User Model
    // ========================
    public class User
    {
        public int ID { get; set; }
        public string User_Type { get; set; } = string.Empty;
        public string Full_Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string? Ext_Num { get; set; }
        public string Pass { get; set; } = string.Empty;
        public DateTime? CreatedAt { get; set; }
        public string? ResetToken { get; set; }
        public string? Job_ID { get; set; }
        public string? Affiliation_Status { get; set; }
        public bool? IsIAU { get; set; } // Must be bool

        public DateTime? ResetTokenExpiry { get; set; }
        //public string? Department { get; set; }
        public string? CR_Number_User { get; set; }
        public string? Tax_Number_User { get; set; }
        public string? NA_Number_User { get; set; }

        // العلاقة مع الطلبات
        public ICollection<Order>? Orders { get; set; }
    }

    // ========================
    // Order Model
    // ========================
    public class Order
    {
        public int ID { get; set; }

        // بيانات مقدم الطلب
        public int? UserID { get; set; }
        public User? User { get; set; }

        public string? Organization_Name { get; set; }
        public string? Department { get; set; }
        public string? College { get; set; }
        public string? CR_Num { get; set; }
        public string? CR_File { get; set; }
        public string? Tax_Num { get; set; }
        public string? Tax_File { get; set; }
        public string? National_Address { get; set; }
        public string? National_Address_File { get; set; }
        public string? Transfer_File { get; set; }

        // بيانات الخدمة
        public string? Service_Type { get; set; }
        public string? ServiceDetails { get; set; }
        public DateTime? Proposed_Date { get; set; }
        public string? Description { get; set; }

        // الملفات والمرفقات
        public string? Files { get; set; }
        public string? Attachments { get; set; }

        // بيانات النظام
        public DateTime? Submit_Date { get; set; }
        public string? ReviewerStage { get; set; }
        public decimal? Price { get; set; }
        public string? Status { get; set; }
        public string? Reason { get; set; }
        public string? Decision { get; set; }
        public string? Invoice { get; set; }

        // Supervisor
        public string? SupervisorName { get; set; }
        public DateTime? SupervisionDate { get; set; }

        // Production Technician
        public string? ProductionTechName { get; set; }
        public DateTime? ProductionDate { get; set; }

        // Technical Manager
        public string? TechnicalManagerName { get; set; }
        public DateTime? TechnicalDecisionDate { get; set; }

        // Accreditation Committee
        public string? AccreditationCommitteeName { get; set; }
        public DateTime? AccreditationDate { get; set; }


    }

}
