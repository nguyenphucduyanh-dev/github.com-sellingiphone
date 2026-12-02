using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PhoneStore.Web.Models;

namespace PhoneStore.Web.Controllers
{
    public class ProductController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ProductController> _logger;

        public ProductController(ApplicationDbContext context, ILogger<ProductController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: /Product/Index
        public async Task<IActionResult> Index(string? searchString, int? categoryId, decimal? minPrice, decimal? maxPrice)
        {
            var query = _context.Products
                .Include(p => p.Category)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                var keyword = searchString.Trim();
                query = query.Where(p =>
                    p.Name.Contains(keyword) ||
                    (p.Description != null && p.Description.Contains(keyword)));
                ViewBag.SearchString = keyword;
            }

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                query = query.Where(p => p.CategoryId == categoryId.Value);
                ViewBag.SelectedCategoryId = categoryId.Value;
            }

            if (minPrice.HasValue && minPrice.Value >= 0)
            {
                query = query.Where(p => p.Price >= minPrice.Value);
                ViewBag.MinPrice = minPrice.Value;
            }

            if (maxPrice.HasValue && maxPrice.Value >= 0)
            {
                query = query.Where(p => p.Price <= maxPrice.Value);
                ViewBag.MaxPrice = maxPrice.Value;
            }

            ViewBag.Categories = await _context.Categories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .ToListAsync();

            var products = await query
                .OrderByDescending(p => p.Id)
                .ToListAsync();

            return View(products);
        }

        // GET: /Product/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || id <= 0)
            {
                return BadRequest();
            }

            var product = await _context.Products
                .Include(p => p.Category)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id.Value);

            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // GET: /Product/Create
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            ViewBag.Categories = await _context.Categories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View(new Product { Stock = 10 });
        }

        // POST: /Product/Create
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product)
        {
            if (minPriceOrInvalid(product))
            {
                ModelState.AddModelError(nameof(Product.Price), "Giá bán không được nhỏ hơn 0.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Categories = await _context.Categories
                    .AsNoTracking()
                    .OrderBy(c => c.Name)
                    .ToListAsync();
                return View(product);
            }

            product.Name = product.Name.Trim();
            product.ImageUrl = string.IsNullOrWhiteSpace(product.ImageUrl)
                ? "https://via.placeholder.com/300x220?text=PhoneStore"
                : product.ImageUrl.Trim();

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Admin {User} đã thêm sản phẩm mới: {Name} (ID={Id})",
                User.Identity?.Name, product.Name, product.Id);

            TempData["SuccessMessage"] = $"Đã thêm sản phẩm \"{product.Name}\" thành công.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Product/Edit/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null || id <= 0)
            {
                return BadRequest();
            }

            var product = await _context.Products.FindAsync(id.Value);
            if (product == null)
            {
                return NotFound();
            }

            ViewBag.Categories = await _context.Categories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View(product);
        }

        // POST: /Product/Edit/5
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Product product)
        {
            if (id != product.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Categories = await _context.Categories
                    .AsNoTracking()
                    .OrderBy(c => c.Name)
                    .ToListAsync();
                return View(product);
            }

            var existing = await _context.Products.FindAsync(id);
            if (existing == null)
            {
                return NotFound();
            }

            existing.Name = product.Name.Trim();
            existing.Description = product.Description?.Trim();
            existing.ImageUrl = string.IsNullOrWhiteSpace(product.ImageUrl)
                ? existing.ImageUrl
                : product.ImageUrl.Trim();
            existing.Price = product.Price;
            existing.Stock = product.Stock;
            existing.CategoryId = product.CategoryId;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Admin {User} đã cập nhật sản phẩm ID={Id}",
                User.Identity?.Name, existing.Id);

            TempData["SuccessMessage"] = $"Đã cập nhật thông tin sản phẩm \"{existing.Name}\".";
            return RedirectToAction(nameof(Index));
        }

        private static bool minPriceOrInvalid(Product product) => product.Price < 0;
    }
}
