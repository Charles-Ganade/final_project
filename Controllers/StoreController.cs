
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

        public async Task<IActionResult> Index()
        {
            var accountId = GetAccountId();

            var store = await _context.Stores
                .FirstOrDefaultAsync(s => s.AccountId == accountId);

            if (store == null)
                return NotFound();

            return View(store);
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
    }
}
