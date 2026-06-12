using HealthyFoodOrdering.Data;
using HealthyFoodOrdering.Models;
using HealthyFoodOrdering.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;

namespace HealthyFoodOrdering.Controllers
{
    public class CheckoutController : Controller
    {
        private readonly IConfiguration _config;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CheckoutController(
            ApplicationDbContext context,
            IConfiguration config,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _config = config;
            _userManager = userManager;
        }

        [Authorize]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var defaultAddress = await _context.Addresses
                .AsNoTracking()
                .Where(x => x.UserId == user.Id)
                .OrderByDescending(x => x.IsDefault)
                .ThenByDescending(x => x.Id)
                .FirstOrDefaultAsync();

            var model = new CheckoutVM
            {
                ReceiverName = defaultAddress?.ReceiverName
                    ?? user.FullName
                    ?? "",
                Phone = defaultAddress?.Phone
                    ?? user.PhoneNumber
                    ?? "",
                Address = BuildAddress(defaultAddress),
                Street = defaultAddress?.Street ?? "",
                Ward = defaultAddress?.Ward ?? "",
                District = defaultAddress?.District ?? "",
                Province = defaultAddress?.Province ?? "",
                AddressType = NormalizeAddressType(defaultAddress?.AddressType),
                PaymentMethod = "COD"
            };

            return View(model);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(CheckoutVM model)
        {
            if (!ModelState.IsValid)
            {
                return View("Index", model);
            }

            var session = HttpContext.Session.GetString("Cart");

            if (string.IsNullOrEmpty(session))
            {
                return RedirectToAction(
                    "Index",
                    "Cart"
                );
            }

            var cart =
                JsonSerializer.Deserialize<List<CartItem>>(session)
                ?? new List<CartItem>();

            decimal total =
                cart.Sum(x => x.Price * x.Quantity);

            if (User.Identity?.IsAuthenticated != true)
            {
                return RedirectToAction("Login", "Account");
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

            model.Address = BuildAddress(
                model.Street,
                model.Ward,
                model.District,
                model.Province);

            var order = new Order
            {
                UserId = userId,

                ReceiverName = model.ReceiverName,

                Phone = model.Phone,

                Address = model.Address,

                PaymentMethod = model.PaymentMethod,

                TotalAmount = total,

                Status =
                    model.PaymentMethod == "QR"
                    ? OrderStatus.WaitingPayment
                    : OrderStatus.Pending,

                OrderDate = DateTime.Now
            };

            _context.Orders.Add(order);

            _context.SaveChanges();

            var defaultAddress = await _context.Addresses
                .FirstOrDefaultAsync(x => x.UserId == userId && x.IsDefault);

            if (defaultAddress == null)
            {
                defaultAddress = new Address
                {
                    UserId = userId,
                    IsDefault = true
                };
                _context.Addresses.Add(defaultAddress);
            }

            defaultAddress.ReceiverName = model.ReceiverName;
            defaultAddress.Phone = model.Phone;
            defaultAddress.Street = model.Street;
            defaultAddress.Ward = model.Ward;
            defaultAddress.District = model.District;
            defaultAddress.Province = model.Province;
            defaultAddress.AddressType = NormalizeAddressType(model.AddressType);

            foreach (var item in cart)
            {
                _context.OrderDetails.Add(
                    new OrderDetail
                    {
                        OrderId = order.Id,

                        ProductId =
                            item.Type == "Product"
                            ? item.ProductId
                            : null,

                        ComboId =
                            item.Type == "Combo"
                            ? item.ComboId
                            : null,

                        Quantity = item.Quantity,

                        Price = item.Price
                    });
            }

            _context.SaveChanges();

            HttpContext.Session.Remove("Cart");

            if (model.PaymentMethod == "QR")
            {
                return RedirectToAction("QRPayment", new { id = order.Id });
            }

            return RedirectToAction("Success", new { id = order.Id });
        }

        private static string BuildAddress(Address? address)
        {
            if (address == null)
            {
                return "";
            }

            var parts = new[]
            {
                address.Street,
                address.Ward,
                address.District,
                address.Province
            };

            return string.Join(", ", parts.Where(x => !string.IsNullOrWhiteSpace(x)));
        }

        private static string BuildAddress(
            string? street,
            string? ward,
            string? district,
            string? province)
        {
            var parts = new[]
            {
                street,
                ward,
                district,
                province
            };

            return string.Join(", ", parts.Where(x => !string.IsNullOrWhiteSpace(x)));
        }

        private static string NormalizeAddressType(string? addressType)
        {
            return addressType == "Công ty" ? "Công ty" : "Nhà riêng";
        }

        [Authorize]
        public IActionResult QRPayment(int id)
        {
            var order = _context.Orders.Find(id);

            if (order == null)
                return RedirectToAction("Index", "Home");

            if (!IsCurrentUserOrder(order))
                return Forbid();

            if (order.PaymentMethod != "QR")
                return RedirectToAction("Success", new { id = order.Id });

            ViewBag.BankCode =
                _config["VietQR:BankCode"];

            ViewBag.AccountNumber =
                _config["VietQR:AccountNumber"];

            ViewBag.AccountName =
                _config["VietQR:AccountName"];

            ViewBag.BankName =
                _config["VietQR:BankName"];

            return View(order);
        }

        [Authorize]
        public IActionResult Success(int id)
        {
            var order = _context.Orders
                .Include(o => o.OrderDetails)
                    .ThenInclude(d => d.Product)
                .Include(o => o.OrderDetails)
                    .ThenInclude(d => d.Combo)
                .FirstOrDefault(o => o.Id == id);

            if (order == null)
            {
                // Nếu không tìm thấy id đơn hàng cụ thể, điều hướng về trang chủ
                return RedirectToAction("Index", "Home");
            }

            if (!IsCurrentUserOrder(order))
                return Forbid();

            return View(order);
        }
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ConfirmTransfer(int id)
        {
            var order =
                _context.Orders.Find(id);

            if (order == null)
                return NotFound();

            if (!IsCurrentUserOrder(order))
                return Forbid();

            if (order.PaymentMethod != "QR")
            {
                TempData["Error"] = "Chỉ xác nhận chuyển khoản cho đơn thanh toán QR.";
                return RedirectToAction(
                    "Success",
                    new { id }
                );
            }

            if (order.Status != OrderStatus.WaitingPayment)
            {
                TempData["Error"] = "Chỉ xác nhận chuyển khoản khi đơn hàng đang chờ thanh toán.";
                return RedirectToAction(
                    "Success",
                    new { id }
                );
            }

            order.Status =
                OrderStatus.WaitingConfirm;

            _context.SaveChanges();

            return RedirectToAction(
                "Success",
                new { id }
            );
        }

        private bool IsCurrentUserOrder(Order order)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return !string.IsNullOrWhiteSpace(userId)
                && order.UserId == userId;
        }
    }
}
