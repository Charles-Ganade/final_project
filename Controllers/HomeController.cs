
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using final_project.Data;
using final_project.Models;
using final_project.Models.Enums;
using final_project.Models.ViewModels;

namespace final_project.Controllers
{
    public class HomeController : Controller
    {
        private readonly UserManager<Account> _userManager;
        private readonly ApplicationDbContext _context;

        public HomeController(
            UserManager<Account> userManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            if (User.Identity?.IsAuthenticated != true)
                return View();

            var account = await _userManager.GetUserAsync(User);

            if (account == null)
                return View();

            if (await _userManager.IsInRoleAsync(account, AppRoles.Admin))
                return RedirectToAction("Index", "Admin");

            if (await _userManager.IsInRoleAsync(account, AppRoles.Store))
            {
                var store = await _context.Stores
                    .FirstOrDefaultAsync(s => s.AccountId == account.Id);

                if (store == null)
                    return View();

                if (store.ApprovalStatus == StoreApprovalStatus.Approved)
                    return RedirectToAction("Index", "Store");

                return RedirectToAction("RegistrationStatus", "Store");
            }

            var searchTerm = Request.Query["search"].ToString().Trim();

            var categorySelections = Request.Query["categoryFilters"]
                .Select(value => value.ToString())
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value =>
                {
                    var parts = value.Split(':');

                    if (parts.Length != 2 ||
                        !int.TryParse(parts[1], out var id) ||
                        id <= 0)
                    {
                        return null;
                    }

                    var selection = parts[0].ToLowerInvariant();

                    if (selection != "include" && selection != "exclude")
                        return null;

                    return new
                    {
                        CategoryId = id,
                        Selection = selection
                    };
                })
                .Where(x => x != null)
                .GroupBy(x => x!.CategoryId)
                .Select(g => g.First()!)
                .ToList();

            var matchMode = Request.Query["categoryMatchMode"].ToString()
                .ToLowerInvariant();

            if (matchMode != "and" && matchMode != "or")
                matchMode = "or";

            var includedCategoryIds = categorySelections
                .Where(x => x!.Selection == "include")
                .Select(x => x!.CategoryId)
                .ToList();

            var excludedCategoryIds = categorySelections
                .Where(x => x!.Selection == "exclude")
                .Select(x => x!.CategoryId)
                .ToList();

            var query = _context.Stores
                .AsNoTracking()
                .Where(s => s.ApprovalStatus == StoreApprovalStatus.Approved);

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                query = query.Where(s =>
                    s.Name.Contains(searchTerm) ||
                    (s.Description != null && s.Description.Contains(searchTerm)) ||
                    s.Items.Any(i =>
                        i.IsAvailable && i.Name.Contains(searchTerm)));
            }

            // Included categories: AND or OR matching.
            if (includedCategoryIds.Count > 0)
            {
                if (matchMode == "and")
                {
                    query = query.Where(s =>
                        s.StoreCategories.Count(sc =>
                            includedCategoryIds.Contains(sc.CategoryId))
                        == includedCategoryIds.Count);
                }
                else
                {
                    query = query.Where(s =>
                        s.StoreCategories.Any(sc =>
                            includedCategoryIds.Contains(sc.CategoryId)));
                }
            }

            // Excluded categories always remove matching stores.
            if (excludedCategoryIds.Count > 0)
            {
                query = query.Where(s =>
                    !s.StoreCategories.Any(sc =>
                        excludedCategoryIds.Contains(sc.CategoryId)));
            }

            var stores = await query
                .Include(s => s.StoreCategories)
                    .ThenInclude(sc => sc.Category)
                .Include(s => s.Ratings)
                .OrderBy(s => s.Name)
                .ToListAsync();

            var allCategories = await _context.Categories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .ToListAsync();

            var model = new HomeIndexViewModel
            {
                SearchTerm = searchTerm,
                CategoryMatchMode = matchMode,

                Categories = allCategories.Select(category =>
                {
                    var selection = categorySelections
                        .FirstOrDefault(x => x!.CategoryId == category.Id);

                    return new CategoryFilterOptionViewModel
                    {
                        Id = category.Id,
                        Name = category.Name,
                        Selection = selection?.Selection ?? ""
                    };
                }).ToList(),

                Stores = stores.Select(s => new PublicStoreViewModel
                {
                    Id = s.AccountId,
                    Name = s.Name,
                    Description = s.Description,
                    CoverImageUrl = s.CoverImageUrl,
                    StallNumber = s.StallNumber,
                    AverageRating = s.Ratings.Any()
                        ? s.Ratings.Average(r => (double)r.Score)
                        : 0,
                    RatingCount = s.Ratings.Count,
                    Categories = s.StoreCategories
                        .Select(sc => sc.Category.Name)
                        .ToList()
                }).ToList()
            };

            return View(model);
        }

        [AllowAnonymous]
        public async Task<IActionResult> StoreDetails(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var store = await _context.Stores
                .AsNoTracking()
                .Where(s =>
                    s.AccountId == id &&
                    s.ApprovalStatus == StoreApprovalStatus.Approved)
                .Include(s => s.StoreCategories)
                    .ThenInclude(sc => sc.Category)
                .Include(s => s.Items)
                .Include(s => s.StoreHours)
                .Include(s => s.Ratings)
                .ThenInclude(r => r.Customer)
                .FirstOrDefaultAsync();

            if (store == null)
                return NotFound();

            StoreRating? myRating = null;

            if (User.Identity?.IsAuthenticated == true)
            {
                var account = await _userManager.GetUserAsync(User);

                if (account != null &&
                    await _userManager.IsInRoleAsync(account, AppRoles.Customer))
                {
                    myRating = store.Ratings
                        .FirstOrDefault(r => r.CustomerId == account.Id);
                }
            }

            var model = new PublicStoreDetailsViewModel
            {
                Id = store.AccountId,
                Name = store.Name,
                Description = store.Description,
                CoverImageUrl = store.CoverImageUrl,
                StallNumber = store.StallNumber,
                AverageRating = store.Ratings.Any()
                    ? store.Ratings.Average(r => (double)r.Score)
                    : 0,
                RatingCount = store.Ratings.Count,

                Categories = store.StoreCategories
                    .Select(sc => sc.Category.Name)
                    .ToList(),

                Items = store.Items
                    .Where(i => i.IsAvailable)
                    .OrderBy(i => i.Name)
                    .Select(i => new PublicItemViewModel
                    {
                        Id = i.Id,
                        Name = i.Name,
                        Description = i.Description,
                        Price = i.Price,
                        ImageUrl = i.ImageUrl
                    })
                    .ToList(),

                Hours = store.StoreHours
                    .OrderBy(h => h.DayOfWeek)
                    .Select(h => new PublicStoreHourViewModel
                    {
                        DayOfWeek = h.DayOfWeek,
                        IsClosed = h.IsClosed,
                        OpenTime = h.OpenTime,
                        CloseTime = h.CloseTime
                    })
                    .ToList(),
                
                Ratings = store.Ratings
                    .OrderByDescending(r => r.CreatedAt)
                    .Select(r => new PublicRatingViewModel
                    {
                        CustomerName = r.Customer.DisplayName,
                        Score = r.Score,
                        Comment = r.Comment,
                        CreatedAt = r.CreatedAt,
                        UpdatedAt = r.UpdatedAt
                    })
                    .ToList(),

                MyRating = myRating == null
                    ? null
                    : new StoreRatingViewModel
                    {
                        Score = myRating.Score,
                        Comment = myRating.Comment
                    }
            };

            return View(model);
        }

        [Authorize(Policy = "CustomerOnly")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveRating(
            string id,
            StoreRatingViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["RatingError"] =
                    "Please provide a valid rating between 1 and 5, with a comment no longer than 1000 characters.";

                return RedirectToAction(nameof(StoreDetails), new { id });
            }

            var accountId = _userManager.GetUserId(User);

            if (accountId == null)
                return Challenge();

            var store = await _context.Stores
                .FirstOrDefaultAsync(s =>
                    s.AccountId == id &&
                    s.ApprovalStatus == StoreApprovalStatus.Approved);

            if (store == null)
                return NotFound();

            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.AccountId == accountId);

            if (customer == null)
                return Forbid();

            var existingRating = await _context.StoreRatings
                .FirstOrDefaultAsync(r =>
                    r.StoreId == store.AccountId &&
                    r.CustomerId == customer.AccountId);

            if (existingRating == null)
            {
                var rating = new StoreRating
                {
                    StoreId = store.AccountId,
                    CustomerId = customer.AccountId,
                    Score = model.Score,
                    Comment = string.IsNullOrWhiteSpace(model.Comment)
                        ? null
                        : model.Comment.Trim(),
                    CreatedAt = DateTime.UtcNow
                };

                _context.StoreRatings.Add(rating);
            }
            else
            {
                existingRating.Score = model.Score;
                existingRating.Comment = string.IsNullOrWhiteSpace(model.Comment)
                    ? null
                    : model.Comment.Trim();

                existingRating.UpdatedAt = DateTime.UtcNow;
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                TempData["RatingError"] =
                    "Your rating could not be saved. Please try again.";
            }

            return RedirectToAction(nameof(StoreDetails), new { id });
        }
    }
}
