using HealthyFoodOrdering.Data;
using HealthyFoodOrdering.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace HealthyFoodOrdering.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class OrderController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OrderController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var orders = _context.Orders
                .Include(x => x.User)
                .OrderByDescending(x => x.OrderDate)
                .ToList();

            return View(orders);
        }

        public IActionResult Details(int id)
        {
            var order = _context.Orders
                .Include(x => x.User)
                .Include(x => x.OrderDetails)
                    .ThenInclude(x => x.Product)
                .Include(x => x.OrderDetails)
                    .ThenInclude(x => x.Combo)
                .FirstOrDefault(x => x.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        public IActionResult UpdateStatus(int id)
        {
            var order = _context.Orders
                .Include(x => x.User)
                .FirstOrDefault(x => x.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            if (order.Status == OrderStatus.WaitingPayment)
            {
                TempData["Error"] = "Đơn hàng đang chờ khách thanh toán, chưa thể cập nhật quy trình xử lý.";
                return RedirectToAction(nameof(Index));
            }

            if (order.Status == OrderStatus.WaitingConfirm)
            {
                TempData["Error"] = "Đơn hàng đang chờ xác nhận thanh toán. Vui lòng dùng nút xác nhận thanh toán.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.NextStatus = OrderStatus.GetNextStatus(order.Status, order.PaymentMethod);

            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateStatus(int id, string status)
        {
            var order = _context.Orders.Find(id);

            if (order == null)
            {
                return NotFound();
            }

            if (order.Status == OrderStatus.WaitingPayment)
            {
                TempData["Error"] = "Đơn hàng đang chờ khách thanh toán, chưa thể cập nhật quy trình xử lý.";
                return RedirectToAction(nameof(Index));
            }

            if (order.Status == OrderStatus.WaitingConfirm)
            {
                TempData["Error"] = "Đơn hàng đang chờ xác nhận thanh toán. Vui lòng dùng nút xác nhận thanh toán.";
                return RedirectToAction(nameof(Index));
            }

            if (!OrderStatus.CanMoveToNext(order.Status, status, order.PaymentMethod))
            {
                TempData["Error"] = "Trạng thái đơn hàng không hợp lệ.";
                return RedirectToAction(nameof(UpdateStatus), new { id });
            }

            order.Status = status;
            _context.SaveChanges();

            TempData["Success"] = $"Đã chuyển đơn hàng #{id} sang {OrderStatus.GetDisplayName(status, order.PaymentMethod)}.";
            return RedirectToAction(nameof(Index));
        }

        public IActionResult ConfirmPayment(int id)
        {
            var order = _context.Orders.Find(id);

            if (order == null)
                return NotFound();

            if (order.Status != OrderStatus.WaitingConfirm)
            {
                TempData["Error"] = "Chỉ có thể xác nhận thanh toán với đơn đang chờ xác nhận thanh toán.";
                return RedirectToAction(nameof(Index));
            }

            order.Status = OrderStatus.Paid;

            _context.SaveChanges();

            TempData["Success"] =
                $"Đã xác nhận thanh toán đơn hàng #{id}";

            return RedirectToAction(nameof(Index));
        }

    }
}
