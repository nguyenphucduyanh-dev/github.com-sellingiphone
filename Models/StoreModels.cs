using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PhoneStore.Web.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên danh mục / hãng sản xuất là bắt buộc")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(250)]
        public string? Description { get; set; }

        public ICollection<Product> Products { get; set; } = new List<Product>();
    }

    public class Product
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên điện thoại là bắt buộc")]
        [StringLength(180)]
        public string Name { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Description { get; set; }

        [StringLength(500)]
        public string ImageUrl { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,0)")]
        [Range(0, double.MaxValue, ErrorMessage = "Giá bán phải lớn hơn hoặc bằng 0")]
        public decimal Price { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Số lượng tồn kho không thể âm")]
        public int Stock { get; set; }

        [Display(Name = "Hãng sản xuất")]
        public int CategoryId { get; set; }

        public Category? Category { get; set; }

        public ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    }

    public class User
    {
        public int Id { get; set; }

        [Required, StringLength(120)]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress, StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required, StringLength(200)]
        public string Password { get; set; } = string.Empty;

        [Required, StringLength(30)]
        public string Role { get; set; } = "Customer"; // "Admin" hoặc "Customer"

        [StringLength(20)]
        public string? PhoneNumber { get; set; }

        [StringLength(250)]
        public string? DefaultAddress { get; set; }

        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }

    public class Order
    {
        public int Id { get; set; }

        public int UserId { get; set; }
        public User? User { get; set; }

        public DateTime OrderDate { get; set; } = DateTime.Now;

        [Required, StringLength(120)]
        public string ReceiverName { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string ReceiverPhone { get; set; } = string.Empty;

        [Required, StringLength(300)]
        public string ShippingAddress { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Note { get; set; }

        [Column(TypeName = "decimal(18,0)")]
        public decimal TotalAmount { get; set; }

        // 0: Chờ xử lý | 1: Đang giao hàng | 2: Đã hoàn thành | -1: Đã hủy
        public int Status { get; set; } = 0;

        public ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    }

    public class OrderDetail
    {
        public int Id { get; set; }

        public int OrderId { get; set; }
        public Order? Order { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        public int Quantity { get; set; }

        [Column(TypeName = "decimal(18,0)")]
        public decimal UnitPrice { get; set; }
    }

    public class CartItem
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Quantity { get; set; }

        public decimal TotalPrice => Price * Quantity;
    }

    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<User> Users => Set<User>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderDetail> OrderDetails => Set<OrderDetail>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Category>()
                .HasMany(c => c.Products)
                .WithOne(p => p.Category)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<User>()
                .HasMany(u => u.Orders)
                .WithOne(o => o.User)
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Order>()
                .HasMany(o => o.OrderDetails)
                .WithOne(od => od.Order)
                .HasForeignKey(od => od.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Product>()
                .HasMany(p => p.OrderDetails)
                .WithOne(od => od.Product)
                .HasForeignKey(od => od.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Category>().HasData(
                new Category { Id = 1, Name = "Apple", Description = "iPhone chính hãng" },
                new Category { Id = 2, Name = "Samsung", Description = "Galaxy flagship và tầm trung" },
                new Category { Id = 3, Name = "Xiaomi", Description = "Smartphone cấu hình cao giá tốt" }
            );

            modelBuilder.Entity<User>().HasData(
                new User
                {
                    Id = 1,
                    FullName = "Quản Trị Viên",
                    Email = "admin@phonestore.local",
                    Password = "Admin@123",
                    Role = "Admin",
                    PhoneNumber = "0900000001",
                    DefaultAddress = "123 Đường Công Nghệ, Quận 1, TP.HCM"
                },
                new User
                {
                    Id = 2,
                    FullName = "Khách Hàng Mẫu",
                    Email = "customer@phonestore.local",
                    Password = "User@123",
                    Role = "Customer",
                    PhoneNumber = "0900000002",
                    DefaultAddress = "456 Nguyễn Huệ, Quận 1, TP.HCM"
                }
            );

            modelBuilder.Entity<Product>().HasData(
                new Product
                {
                    Id = 1,
                    Name = "iPhone 16 Pro Max 256GB",
                    Description = "Chip A18 Pro, khung Titanium, màn hình Super Retina XDR 6.9 inch",
                    ImageUrl = "",
                    Price = 34990000m,
                    Stock = 15,
                    CategoryId = 1
                },
                new Product
                {
                    Id = 2,
                    Name = "Samsung Galaxy S25 Ultra 512GB",
                    Description = "Tích hợp bút S-Pen, camera 200MP, màn hình Dynamic AMOLED 2X",
                    ImageUrl = "",
                    Price = 31990000m,
                    Stock = 12,
                    CategoryId = 2
                },
                new Product
                {
                    Id = 3,
                    Name = "Xiaomi 14T Pro 512GB",
                    Description = "Camera Leica chuyên nghiệp, sạc nhanh HyperCharge, hiệu năng mạnh mẽ",
                    ImageUrl = "",
                    Price = 16990000m,
                    Stock = 20,
                    CategoryId = 3
                }
            );
        }
    }
}
