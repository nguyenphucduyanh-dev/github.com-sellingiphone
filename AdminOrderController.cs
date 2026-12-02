using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PhoneStore.Web.Models;

namespace PhoneStore.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminOrderController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AdminOrderController> _logger;

        public AdminOrderController(ApplicationDbContext context, ILogger<AdminOrderController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: /AdminOrder/Index
        public async Task<IActionResult> Index(int? status)
        {
            var query = _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderDetails)
                .AsNoTracking()
                .AsQueryable();

            if (status.HasValue)
            {
                query = query.Where(o => o.Status == status.Value);
                ViewBag.SelectedStatus = status.Value;
            }

            var orders = await query
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        // GET: /AdminOrder/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        // POST: /AdminOrder/UpdateStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int orderId, int newStatus)
        {
            var validStatuses = new HashSet<int> { 0, 1, 2, -1 };
            if (!validStatuses.Contains(newStatus))
            {
                TempData["ErrorMessage"] = "Trạng thái đơn hàng không hợp lệ.";
                return RedirectToAction(nameof(Details), new { id = orderId });
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var order = await _context.Orders
                    .Include(o => o.OrderDetails)
                    .FirstOrDefaultAsync(o => o.Id == orderId);

                if (order == null)
                {
                    return NotFound();
                }

                if (order.Status == 2 || order.Status == -1)
                {
                    TempData["ErrorMessage"] = "Đơn hàng đã ở trạng thái kết thúc, không thể thay đổi.";
                    return RedirectToAction(nameof(Details), new { id = orderId });
                }

                // Nếu chuyển sang Đã hủy (-1) từ trạng thái chưa hủy, tự động hoàn trả tồn kho
                if (newStatus == -1 && order.Status != -1)
                {
                    foreach (var detail in order.OrderDetails)
                    {
                        var product = await _context.Products.FindAsync(detail.ProductId);
                        if (product != null)
                        {
                            product.Stock += detail.Quantity;
                            _context.Products.Update(product);
                        }
                    }
                }

                order.Status = newStatus;
                _context.Orders.Update(order);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                _logger.LogInformation(
                    "Admin {Admin} cập nhật trạng thái đơn #{OrderId} thành {Status}",
                    User.Identity?.Name, orderId, newStatus);

                TempData["SuccessMessage"] = $"Đã cập nhật trạng thái đơn hàng #{orderId} thành công.";
                return RedirectToAction(nameof(Details), new { id = orderId });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Lỗi khi cập nhật trạng thái đơn hàng #{OrderId}", orderId);
                TempData["ErrorMessage"] = "Có lỗi xảy ra khi cập nhật trạng thái đơn hàng.";
                return RedirectToAction(nameof(Details), new { id = orderId });
            }
        }
    }
}
