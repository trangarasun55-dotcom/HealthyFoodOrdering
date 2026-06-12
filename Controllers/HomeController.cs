using HealthyFoodOrdering.Data;
using HealthyFoodOrdering.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace HealthyFoodOrdering.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }
        public IActionResult Index()
        {
            ViewBag.Categories = _context.Categories.Where(c => c.IsActive).ToList();
 
            ViewBag.PopularProducts = _context.Products
                .Include(p => p.Category)
                .Where(p => p.IsActive)
                .Take(4)
                .ToList();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Contact(string fullName, string email, string phone, string subject, string message)
        {
            if (string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(message))
            {
                TempData["ContactError"] = "Vui lòng nhập họ tên, email và nội dung liên hệ.";
                return Redirect("/Home/Index#contact");
            }

            TempData["ContactSuccess"] = "Cảm ơn bạn đã liên hệ. Nhà hàng sẽ phản hồi trong thời gian sớm nhất.";
            return Redirect("/Home/Index#contact");
        }

        public IActionResult Privacy() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
