using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PhoneStore.Data;
using PhoneStore.Models;

namespace PhoneStore.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrderController : ControllerBase
    {
        private readonly AppDbContext _context;

        public OrderController(AppDbContext context)
        {
            _context = context;
        }

        // DTO nhận dữ liệu JSON từ trang Checkout.html
        public class CheckoutRequestDto
        {
            public string ReceiverName { get; set; } = string.Empty;
            public string ReceiverPhone { get; set; } = string.Empty;
            public string ShippingAddress { get; set; } = string.Empty;
            public string? Note { get; set; }
            public List<CheckoutItemDto> Items { get; set; } = new();
        }

        public class CheckoutItemDto
        {
            public int ProductId { get; set; }
            public int Quantity { get; set; }
        }

        // POST: /api/order/checkout
        [HttpPost("checkout")]
        public async Task<IActionResult> Checkout([FromBody] CheckoutRequestDto request)
        {
            if (request.Items == null || !request.Items.Any())
                return BadRequest(new { message = "Giỏ hàng đang trống." });

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                decimal totalAmount = 0;
                var orderDetails = new List<OrderDetail>();

                foreach (var item in request.Items)
                {
                    var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == item.ProductId);
                    if (product == null)
                        return BadRequest(new { message = $"Sản phẩm ID {item.ProductId} không tồn tại." });

                    if (product.Stock < item.Quantity)
                        return BadRequest(new { message = $"Sản phẩm '{product.Name}' chỉ còn {product.Stock} máy trong kho." });

                    // Trừ tồn kho
                    product.Stock -= item.Quantity;

                    totalAmount += product.Price * item.Quantity;
                    orderDetails.Add(new OrderDetail
                    {
                        ProductId = product.Id,
                        Quantity = item.Quantity,
                        UnitPrice = product.Price
                    });
                }

                var order = new Order
                {
                    OrderDate = DateTime.Now,
                    ReceiverName = request.ReceiverName,
                    ReceiverPhone = request.ReceiverPhone,
                    ShippingAddress = request.ShippingAddress,
                    Note = request.Note,
                    Status = 0, // 0: Chờ xử lý
                    TotalAmount = totalAmount,
                    OrderDetails = orderDetails
                };

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new
                {
                    message = "Đặt hàng thành công!",
                    orderId = order.Id,
                    totalAmount = order.TotalAmount
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new { message = "Lỗi xử lý đơn hàng: " + ex.Message });
            }
        }
    }
}
