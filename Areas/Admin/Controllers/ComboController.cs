using HealthyFoodOrdering.Data;
using HealthyFoodOrdering.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace HealthyFoodOrdering.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ComboController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public ComboController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // Danh sách Combo cho Admin
        public IActionResult Index() => View(_context.NutritionCombos
            .Include(x => x.ComboDetails)
            .OrderByDescending(x => x.CreatedDate)
            .ToList());

        // Trang tạo mới
        public IActionResult Create()
        {
            ViewBag.Products = _context.Products
                .Where(x => x.IsActive)
                .OrderBy(x => x.Name)
                .ToList();
            return View();
        }

        // POST: Tạo mới
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(NutritionCombo combo, List<int>? selectedProducts, IFormFile? imageFile)
        {
            selectedProducts ??= new List<int>();
            var selected = _context.Products
                .Where(p => selectedProducts.Contains(p.Id))
                .ToList();

            if (!selected.Any())
            {
                ModelState.AddModelError("", "Vui lòng chọn ít nhất một sản phẩm cho combo.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Products = _context.Products
                    .Where(x => x.IsActive)
                    .OrderBy(x => x.Name)
                    .ToList();

                return View(combo);
            }

            // Tính toán tự động
            combo.TotalCalories = selected.Sum(p => p.Calories);
            combo.TotalProtein = selected.Sum(p => p.Protein);
            combo.TotalCarbs = selected.Sum(p => p.Carbs);
            combo.TotalFat = selected.Sum(p => p.Fat);
            combo.TotalPrice = selected.Sum(p => p.Price);
            combo.CreatedDate = DateTime.Now;
            var uploadedImage = await SaveComboImageAsync(imageFile);
            if (!ModelState.IsValid)
            {
                ViewBag.Products = _context.Products
                    .Where(x => x.IsActive)
                    .OrderBy(x => x.Name)
                    .ToList();

                return View(combo);
            }

            combo.ImageUrl = !string.IsNullOrEmpty(uploadedImage)
                ? uploadedImage
                : NormalizeImagePath(combo.ImageUrl);
            combo.Thumbnail = NormalizeImagePath(combo.Thumbnail);

            _context.NutritionCombos.Add(combo);
            await _context.SaveChangesAsync();

            // Lưu chi tiết Combo
            foreach (var productId in selectedProducts)
            {
                _context.ComboDetails.Add(new ComboDetail { ComboId = combo.Id, ProductId = productId });
            }
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        public IActionResult Edit(int id)
        {
            var combo = _context.NutritionCombos
                .Include(c => c.ComboDetails)
                .FirstOrDefault(c => c.Id == id);

            if (combo == null)
                return NotFound();

            ViewBag.Products = _context.Products
                .OrderBy(x => x.Name)
                .ToList();

            return View(combo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(NutritionCombo combo, List<int>? selectedProducts, IFormFile? imageFile)
        {
            selectedProducts ??= new List<int>();

            var existing = _context.NutritionCombos
                .Include(c => c.ComboDetails)
                .FirstOrDefault(c => c.Id == combo.Id);

            if (existing == null)
                return NotFound();

            var products = _context.Products
                .Where(p => selectedProducts.Contains(p.Id))
                .ToList();

            if (!products.Any())
            {
                ModelState.AddModelError("", "Vui lòng chọn ít nhất một sản phẩm cho combo.");
            }

            if (!ModelState.IsValid)
            {
                combo.ComboDetails = existing.ComboDetails;
                ViewBag.Products = _context.Products
                    .OrderBy(x => x.Name)
                    .ToList();

                return View(combo);
            }

            existing.ComboName = combo.ComboName;
            existing.Description = combo.Description;
            var uploadedImage = await SaveComboImageAsync(imageFile);
            if (!ModelState.IsValid)
            {
                combo.ComboDetails = existing.ComboDetails;
                ViewBag.Products = _context.Products
                    .OrderBy(x => x.Name)
                    .ToList();

                return View(combo);
            }

            existing.ImageUrl = !string.IsNullOrEmpty(uploadedImage)
                ? uploadedImage
                : NormalizeImagePath(combo.ImageUrl);
            existing.Thumbnail = NormalizeImagePath(combo.Thumbnail);
            existing.GoalType = combo.GoalType;
            existing.Featured = combo.Featured;
            existing.DiscountPercent = combo.DiscountPercent;
            existing.IsActive = combo.IsActive;

            existing.TotalCalories = products.Sum(x => x.Calories);
            existing.TotalProtein = products.Sum(x => x.Protein);
            existing.TotalCarbs = products.Sum(x => x.Carbs);
            existing.TotalFat = products.Sum(x => x.Fat);
            existing.TotalPrice = products.Sum(x => x.Price);

            _context.ComboDetails.RemoveRange(existing.ComboDetails);

            foreach (var pid in selectedProducts)
            {
                existing.ComboDetails.Add(
                    new ComboDetail
                    {
                        ComboId = existing.Id,
                        ProductId = pid
                    });
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // Xóa (Delete)
        public IActionResult Delete(int id)
        {
            var combo = _context.NutritionCombos
                .Include(x => x.ComboDetails)
                    .ThenInclude(x => x.Product)
                .FirstOrDefault(x => x.Id == id);
            if (combo == null) return NotFound();
            return View(combo);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            var combo = _context.NutritionCombos
                .Include(x => x.ComboDetails)
                .FirstOrDefault(x => x.Id == id);
            if (combo != null)
            {
                _context.ComboDetails.RemoveRange(combo.ComboDetails);
                _context.NutritionCombos.Remove(combo);
                _context.SaveChanges();
            }
            return RedirectToAction(nameof(Index));
        }

        private static string NormalizeImagePath(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return string.Empty;
            }

            path = path.Trim().Replace("\\", "/");
            return path.StartsWith("/") ? path : "/" + path.TrimStart('/');
        }

        private async Task<string> SaveComboImageAsync(IFormFile? imageFile)
        {
            if (imageFile == null || imageFile.Length == 0)
            {
                return string.Empty;
            }

            var allowed = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
            var ext = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
            if (!allowed.Contains(ext))
            {
                ModelState.AddModelError("ImageUrl", "Chỉ hỗ trợ ảnh JPG, PNG, GIF hoặc WEBP.");
                return string.Empty;
            }

            var folder = Path.Combine(_env.WebRootPath, "uploads", "combos");
            Directory.CreateDirectory(folder);

            var fileName = $"{Guid.NewGuid():N}{ext}";
            var path = Path.Combine(folder, fileName);

            await using var stream = new FileStream(path, FileMode.Create);
            await imageFile.CopyToAsync(stream);

            return "/uploads/combos/" + fileName;
        }
    }
}
