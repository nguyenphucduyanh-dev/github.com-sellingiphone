using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PhoneStore.Web.Helpers;
using PhoneStore.Web.Models;

namespace PhoneStore.Web.Controllers
{
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CartController> _logger;
        private const string CartSessionKey = "PhoneStore_Cart_Session";

        public CartController(ApplicationDbContext context, ILogger<CartController> logger)
        {
            _context = context;
            _logger = logger;
        }

        private List<CartItem> GetCart()
        {
            return HttpContext.Session.GetObject<List<CartItem>>(CartSessionKey) ?? new List<CartItem>();
        }

        private void SaveCart(List<CartItem> cart)
        {
            HttpContext.Session.SetObject(CartSessionKey, cart);
        }

        // GET: /Cart/Index
        public IActionResult Index()
        {
            var cart = GetCart();
            ViewBag.TotalAmount = cart.Sum(item => item.TotalPrice);
            ViewBag.TotalQuantity = cart.Sum(item => item.Quantity);
            return View(cart);
        }

        // POST: /Cart/AddToCart
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart(int productId, int quantity = 1)
        {
            if (quantity <= 0)
            {
                quantity = 1;
            }

            var product = await _context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == productId);

            if (product == null)
            {
                TempData["ErrorMessage"] = "Sản phẩm không tồn tại trong hệ thống.";
                return RedirectToAction("Index", "Product");
            }

            if (product.Stock <= 0)
            {
                TempData["ErrorMessage"] = $"Sản phẩm \"{product.Name}\" hiện đã hết hàng.";
                return RedirectToAction("Index", "Product");
            }

            var cart = GetCart();
            var existingItem = cart.FirstOrDefault(c => c.ProductId == productId);

            var desiredTotal = (existingItem?.Quantity ?? 0) + quantity;
            if (desiredTotal > product.Stock)
            {
                TempData["ErrorMessage"] = $"Số lượng vượt quá tồn kho hiện tại ({product.Stock} máy).";
                return RedirectToAction(nameof(Index));
            }

            if (existingItem == null)
            {
                cart.Add(new CartItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    ImageUrl = product.ImageUrl,
                    Price = product.Price,
                    Quantity = quantity
                });
            }
            else
            {
                existingItem.Quantity += quantity;
                existingItem.Price = product.Price;
                existingItem.ProductName = product.Name;
            }

            SaveCart(cart);
            _logger.LogInformation("Đã thêm {Qty} sản phẩm ID={ProductId} vào giỏ hàng", quantity, productId);

            TempData["SuccessMessage"] = $"Đã thêm \"{product.Name}\" vào giỏ hàng.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/UpdateQuantity
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuantity(int productId, int quantity)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductId == productId);

            if (item == null)
            {
                return RedirectToAction(nameof(Index));
            }

            if (quantity <= 0)
            {
                cart.Remove(item);
                SaveCart(cart);
                TempData["SuccessMessage"] = $"Đã xóa \"{item.ProductName}\" khỏi giỏ hàng.";
                return RedirectToAction(nameof(Index));
            }

            var product = await _context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == productId);

            if (product == null || quantity > product.Stock)
            {
                TempData["ErrorMessage"] = $"Số lượng tối đa có thể đặt cho \"{item.ProductName}\" là {product?.Stock ?? 0}.";
                return RedirectToAction(nameof(Index));
            }

            item.Quantity = quantity;
            item.Price = product.Price;
            SaveCart(cart);

            TempData["SuccessMessage"] = $"Đã cập nhật số lượng \"{item.ProductName}\" thành {quantity}.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Cart/Remove/5
        public IActionResult Remove(int id)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductId == id);
            if (item != null)
            {
                cart.Remove(item);
                SaveCart(cart);
                TempData["SuccessMessage"] = $"Đã xóa \"{item.ProductName}\" khỏi giỏ hàng.";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/Clear
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Clear()
        {
            HttpContext.Session.Remove(CartSessionKey);
            TempData["SuccessMessage"] = "Đã làm trống giỏ hàng.";
            return RedirectToAction(nameof(Index));
        }
    }
}
