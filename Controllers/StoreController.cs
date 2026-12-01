
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using final_project.Data;
using final_project.Models;
using final_project.ViewModels;

namespace final_project.Controllers
{
    [Authorize(Policy = "StoreOnly")]
    public class StoreController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<Account> _userManager;

        public StoreController(
            ApplicationDbContext context,
            UserManager<Account> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private string GetAccountId()
        {
            return _userManager.GetUserId(User)!;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var accountId = GetAccountId();

            var store = await _context.Stores
                .Include(s => s.Items)
                .Include(s => s.StoreCategories)
                .FirstOrDefaultAsync(s => s.AccountId == accountId);

            if (store == null)
                return NotFound();

            var hours = await _context.StoreHours
                .Where(h => h.StoreId == accountId)
                .ToListAsync();

            var model = new StoreIndexViewModel
            {
                Store = store,
                AvailableCategories = await _context.Categories
                    .OrderBy(c => c.Name)
                    .ToListAsync(),

                SelectedCategoryIds = store.StoreCategories
                    .Select(sc => sc.CategoryId)
                    .ToList(),

                Hours = Enum.GetValues<DayOfWeek>()
                    .Select(day =>
                    {
                        var existing = hours.FirstOrDefault(
                            h => h.DayOfWeek == day
                        );

                        return new StoreHourViewModel
                        {
                            DayOfWeek = day,
                            IsClosed = existing?.IsClosed ?? true,
                            OpenTime = existing?.OpenTime,
                            CloseTime = existing?.CloseTime
                        };
                    })
                    .ToList()
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> EditProfile()
        {
            var accountId = GetAccountId();

            var store = await _context.Stores
                .FirstOrDefaultAsync(s => s.AccountId == accountId);

            if (store == null)
                return NotFound();

            var model = new StoreProfileViewModel
            {
                Name = store.Name,
                Description = store.Description,
                CoverImageUrl = store.CoverImageUrl,
                StallNumber = store.StallNumber
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(
            StoreProfileViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var accountId = GetAccountId();

            var store = await _context.Stores
                .FirstOrDefaultAsync(s => s.AccountId == accountId);

            if (store == null)
                return NotFound();

            store.Name = model.Name.Trim();
            store.Description = model.Description?.Trim();
            store.CoverImageUrl = model.CoverImageUrl?.Trim();
            store.StallNumber = model.StallNumber;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Store profile updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> RegistrationStatus()
        {
            var accountId = GetAccountId();

            var store = await _context.Stores
                .FirstOrDefaultAsync(s => s.AccountId == accountId);

            if (store == null)
                return NotFound();

            return View(store);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateItem(
            [Bind(Prefix = "NewItem")] StoreItemViewModel item)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState
                    .Where(x => x.Value?.Errors.Count > 0)
                    .SelectMany(x => x.Value!.Errors.Select(e =>
                        $"{x.Key}: {e.ErrorMessage}"));

                TempData["Error"] = string.Join(" | ", errors);

                return RedirectToAction(nameof(Index));
            }

            var accountId = GetAccountId();

            var store = await _context.Stores
                .FirstOrDefaultAsync(s => s.AccountId == accountId);

            if (store == null)
                return NotFound();

            _context.Items.Add(new Item
            {
                StoreId = accountId,
                Name = item.Name.Trim(),
                Description = item.Description?.Trim(),
                Price = item.Price,
                ImageUrl = item.ImageUrl?.Trim(),
                IsAvailable = item.IsAvailable
            });

            await _context.SaveChangesAsync();

            TempData["Success"] = "Item created successfully.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditItem(long id, StoreItemViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please check the item details and price.";
                return RedirectToAction(nameof(Index));
            }

            var accountId = GetAccountId();

            var item = await _context.Items
                .FirstOrDefaultAsync(i =>
                    i.Id == id &&
                    i.StoreId == accountId);

            if (item == null)
                return NotFound();

            item.Name = model.Name.Trim();
            item.Description = model.Description?.Trim();
            item.Price = model.Price;
            item.ImageUrl = model.ImageUrl?.Trim();
            item.IsAvailable = model.IsAvailable;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Item updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteItem(long id)
        {
            var accountId = GetAccountId();

            var item = await _context.Items
                .FirstOrDefaultAsync(i =>
                    i.Id == id &&
                    i.StoreId == accountId);

            if (item == null)
                return NotFound();

            _context.Items.Remove(item);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Item deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleItemAvailability(long id)
        {
            var accountId = GetAccountId();

            var item = await _context.Items
                .FirstOrDefaultAsync(i =>
                    i.Id == id &&
                    i.StoreId == accountId);

            if (item == null)
                return NotFound();

            item.IsAvailable = !item.IsAvailable;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCategories(
            List<int> selectedCategoryIds)
        {
            var accountId = GetAccountId();

            var store = await _context.Stores
                .Include(s => s.StoreCategories)
                .FirstOrDefaultAsync(s => s.AccountId == accountId);

            if (store == null)
                return NotFound();

            var categoryIds = selectedCategoryIds.Distinct().ToList();

            var validCategoryCount = await _context.Categories
                .CountAsync(c => categoryIds.Contains(c.Id));

            if (validCategoryCount != categoryIds.Count)
            {
                TempData["Error"] = "One or more selected categories are invalid.";
                return RedirectToAction(nameof(Index));
            }

            _context.StoreCategories.RemoveRange(store.StoreCategories);

            foreach (var categoryId in categoryIds)
            {
                _context.StoreCategories.Add(new StoreCategory
                {
                    StoreId = accountId,
                    CategoryId = categoryId
                });
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Store categories updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateHours(
            List<StoreHourViewModel> hours)
        {
            var accountId = GetAccountId();

            if (hours == null ||
                hours.Count != 7 ||
                hours.Any(h => !Enum.IsDefined(typeof(DayOfWeek), h.DayOfWeek)) ||
                hours.Select(h => h.DayOfWeek).Distinct().Count() != 7)
            {
                TempData["Error"] = "Invalid operating hours submitted.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var hour in hours)
            {
                if (!hour.IsClosed &&
                    (!hour.OpenTime.HasValue ||
                    !hour.CloseTime.HasValue ||
                    hour.CloseTime.Value <= hour.OpenTime.Value))
                {
                    TempData["Error"] =
                        $"Invalid opening or closing time for {hour.DayOfWeek}.";

                    return RedirectToAction(nameof(Index));
                }
            }

            var store = await _context.Stores
                .FirstOrDefaultAsync(s => s.AccountId == accountId);

            if (store == null)
                return NotFound();

            var existingHours = await _context.StoreHours
                .Where(h => h.StoreId == accountId)
                .ToListAsync();

            foreach (var submitted in hours)
            {
                var existing = existingHours.FirstOrDefault(
                    h => h.DayOfWeek == submitted.DayOfWeek
                );

                if (existing == null)
                {
                    existing = new StoreHour
                    {
                        StoreId = accountId,
                        DayOfWeek = submitted.DayOfWeek
                    };

                    _context.StoreHours.Add(existing);
                }

                existing.IsClosed = submitted.IsClosed;

                if (submitted.IsClosed)
                {
                    existing.OpenTime = null;
                    existing.CloseTime = null;
                }
                else
                {
                    existing.OpenTime = submitted.OpenTime;
                    existing.CloseTime = submitted.CloseTime;
                }
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Operating hours updated.";
            return RedirectToAction(nameof(Index));
        }
    }
}
