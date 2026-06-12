using HealthyFoodOrdering.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using HealthyFoodOrdering.Models;

namespace HealthyFoodOrdering.Controllers
{
    public class OrderController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OrderController(ApplicationDbContext context)
        {
            _context = context;
        }

        [Authorize]
        public IActionResult MyOrders()
        {
            var userId =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier
                );

            var orders = _context.Orders
                .Include(x => x.OrderDetails)
                    .ThenInclude(x => x.Product)
                .Include(x => x.OrderDetails)
                    .ThenInclude(x => x.Combo)
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.OrderDate)
                .ToList();

            return View(orders);
        }

        [Authorize]
        public IActionResult Details(int id)
        {
            var userId =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            var order = _context.Orders
                .Include(x => x.OrderDetails)
                    .ThenInclude(x => x.Product)
                .Include(x => x.OrderDetails)
                    .ThenInclude(x => x.Combo)
                .FirstOrDefault(x =>
                    x.Id == id &&
                    x.UserId == userId);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        [Authorize]
        public IActionResult Cancel(int id)
        {
            var userId =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            var order = _context.Orders
                .FirstOrDefault(x =>
                    x.Id == id &&
                    x.UserId == userId);

            if (order == null)
            {
                return NotFound();
            }

            var canCancel =
                order.Status == OrderStatus.Pending ||
                (order.PaymentMethod == "QR" &&
                 (order.Status == OrderStatus.WaitingPayment ||
                  order.Status == OrderStatus.WaitingConfirm));

            if (!canCancel)
            {
                TempData["Error"] =
                    "Đơn hàng không thể hủy.";

                return RedirectToAction(nameof(MyOrders));
            }

            order.Status = OrderStatus.Cancelled;

            _context.SaveChanges();

            TempData["Success"] =
                "Đã hủy đơn hàng.";

            return RedirectToAction(nameof(MyOrders));
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ConfirmCodPayment(int id)
        {
            var userId =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            var order = _context.Orders
                .FirstOrDefault(x =>
                    x.Id == id &&
                    x.UserId == userId);

            if (order == null)
            {
                return NotFound();
            }

            if (order.PaymentMethod != "COD")
            {
                TempData["Error"] =
                    "Chỉ xác nhận thanh toán tại nơi nhận cho đơn COD.";

                return RedirectToAction(nameof(Details), new { id });
            }

            if (order.Status != OrderStatus.WaitingPayment)
            {
                TempData["Error"] =
                    "Chỉ xác nhận khi đơn hàng đang chờ khách thanh toán.";

                return RedirectToAction(nameof(Details), new { id });
            }

            order.Status = OrderStatus.WaitingConfirm;

            _context.SaveChanges();

            TempData["Success"] =
                "Đã ghi nhận bạn đã thanh toán. Đơn hàng đang chờ cửa hàng xác nhận.";

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
