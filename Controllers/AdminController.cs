using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using final_project.Data;
using final_project.Models;
using final_project.Models.Enums;
using final_project.ViewModels;

namespace final_project.Controllers
{
    [Authorize(Policy = "AdminOnly")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<Account> _userManager;

        public AdminController(
            ApplicationDbContext context,
            UserManager<Account> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> PendingStores()
        {
            var stores = await _context.Stores
                .Where(s => s.ApprovalStatus == StoreApprovalStatus.Pending)
                .OrderBy(s => s.Name)
                .ToListAsync();

            return View(stores);
        }

        public IActionResult Index()
        {
            return View();
        }

        public async Task<IActionResult> StoreDetails(string id)
        {
            var store = await _context.Stores
                .Include(s => s.Reviews)
                    .ThenInclude(r => r.Admin)
                .FirstOrDefaultAsync(s => s.AccountId == id);

            if (store == null)
                return NotFound();

            return View(store);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveStore(string id)
        {
            var store = await _context.Stores.FindAsync(id);

            if (store == null)
                return NotFound();

            if (store.ApprovalStatus != StoreApprovalStatus.Pending)
                return BadRequest("Only pending stores can be approved.");

            var adminId = _userManager.GetUserId(User)!;

            store.ApprovalStatus = StoreApprovalStatus.Approved;
            store.RejectionReason = null;
            store.ReviewedAt = DateTime.UtcNow;
            store.ReviewedByAccountId = adminId;

            _context.StoreReviews.Add(new StoreReview
            {
                StoreId = store.AccountId,
                AdminAccountId = adminId,
                Action = StoreReviewAction.Approved
            });

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(StoreDetails), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectStore(string id, string reason)
        {
            var store = await _context.Stores.FindAsync(id);

            if (store == null)
                return NotFound();

            if (store.ApprovalStatus != StoreApprovalStatus.Pending)
                return BadRequest("Only pending stores can be rejected.");

            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "A rejection reason is required.";
                return RedirectToAction(nameof(StoreDetails), new { id });
            }

            if (reason.Length > 1000)
            {
                TempData["Error"] = "The rejection reason cannot exceed 1000 characters.";
                return RedirectToAction(nameof(StoreDetails), new { id });
            }

            var adminId = _userManager.GetUserId(User)!;
            var trimmedReason = reason.Trim();

            store.ApprovalStatus = StoreApprovalStatus.Rejected;
            store.RejectionReason = trimmedReason;
            store.ReviewedAt = DateTime.UtcNow;
            store.ReviewedByAccountId = adminId;

            _context.StoreReviews.Add(new StoreReview
            {
                StoreId = store.AccountId,
                AdminAccountId = adminId,
                Action = StoreReviewAction.Rejected,
                Reason = trimmedReason
            });

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(StoreDetails), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SuspendStore(string id, string? reason)
        {
            var store = await _context.Stores.FindAsync(id);

            if (store == null)
                return NotFound();

            if (store.ApprovalStatus != StoreApprovalStatus.Approved)
                return BadRequest("Only approved stores can be suspended.");

            if (reason?.Length > 1000)
            {
                TempData["Error"] = "The reason cannot exceed 1000 characters.";
                return RedirectToAction(nameof(StoreDetails), new { id });
            }

            var adminId = _userManager.GetUserId(User)!;
            var trimmedReason = string.IsNullOrWhiteSpace(reason)
                ? null
                : reason.Trim();

            store.ApprovalStatus = StoreApprovalStatus.Suspended;
            store.RejectionReason = null;
            store.ReviewedAt = DateTime.UtcNow;
            store.ReviewedByAccountId = adminId;

            _context.StoreReviews.Add(new StoreReview
            {
                StoreId = store.AccountId,
                AdminAccountId = adminId,
                Action = StoreReviewAction.Suspended,
                Reason = trimmedReason
            });

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(StoreDetails), new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Categories()
        {
            var categories = await _context.Categories
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View(categories);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCategory(CategoryViewModel model)
        {
            if (!ModelState.IsValid)
                return RedirectToAction(nameof(Categories));

            var name = model.Name.Trim();

            if (await _context.Categories.AnyAsync(c => c.Name == name))
            {
                TempData["Error"] = "That category already exists.";
                return RedirectToAction(nameof(Categories));
            }

            _context.Categories.Add(new Category { Name = name });
            await _context.SaveChangesAsync();

            TempData["Success"] = "Category created.";
            return RedirectToAction(nameof(Categories));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCategory(CategoryViewModel model)
        {
            if (!ModelState.IsValid)
                return RedirectToAction(nameof(Categories));

            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == model.Id);

            if (category == null)
                return NotFound();

            var name = model.Name.Trim();

            if (await _context.Categories.AnyAsync(
                c => c.Id != model.Id && c.Name == name))
            {
                TempData["Error"] = "That category name is already in use.";
                return RedirectToAction(nameof(Categories));
            }

            category.Name = name;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Category updated.";
            return RedirectToAction(nameof(Categories));
        }

        // POST: /Admin/DeleteCategory
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null)
                return NotFound();

            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Category deleted.";
            return RedirectToAction(nameof(Categories));
        }
    }
}
