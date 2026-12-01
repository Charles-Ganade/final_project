using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using final_project.Data;
using final_project.Models;
using final_project.ViewModels;
using final_project.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace final_project.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<Account> _userManager;
        private readonly SignInManager<Account> _signInManager;
        private readonly ApplicationDbContext _context;

        public AccountController(
            UserManager<Account> userManager,
            SignInManager<Account> signInManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var account = new Account
            {
                UserName = model.Email.Trim(),
                Email = model.Email.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            var result = await _userManager.CreateAsync(
                account,
                model.Password
            );

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description
                    );
                }

                return View(model);
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var roleResult = await _userManager.AddToRoleAsync(
                    account,
                    AppRoles.Customer
                );

                if (!roleResult.Succeeded)
                {
                    await transaction.RollbackAsync();

                    foreach (var error in roleResult.Errors)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            error.Description
                        );
                    }

                    await _userManager.DeleteAsync(account);

                    return View(model);
                }

                var customer = new Customer
                {
                    AccountId = account.Id,
                    DisplayName = model.DisplayName.Trim()
                };

                _context.Customers.Add(customer);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();

                await _userManager.DeleteAsync(account);

                ModelState.AddModelError(
                    string.Empty,
                    "Registration could not be completed. Please try again."
                );

                return View(model);
            }

            await _signInManager.SignInAsync(
                account,
                isPersistent: false
            );

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginViewModel model,
            string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
                return View(model);

            var account = await _userManager.FindByEmailAsync(
                model.Email.Trim()
            );

            if (account == null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid email address or password."
                );
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                account,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: true
            );

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Your account is temporarily locked. Please try again later."
                );
                return View(model);
            }

            if (!result.Succeeded)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid email address or password."
                );
                return View(model);
            }

            if (await _userManager.IsInRoleAsync(account, AppRoles.Admin))
            {
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl);

                return RedirectToAction("Index", "Admin");
            }

            if (await _userManager.IsInRoleAsync(account, AppRoles.Store))
            {
                var store = await _context.Stores
                    .FirstOrDefaultAsync(s => s.AccountId == account.Id);

                if (store == null)
                {
                    await _signInManager.SignOutAsync();
                    ModelState.AddModelError(
                        string.Empty,
                        "No store profile is associated with this account."
                    );
                    return View(model);
                }

                if (store.ApprovalStatus != StoreApprovalStatus.Approved)
                {
                    return RedirectToAction("Index", "Store");
                }

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl);

                return RedirectToAction("Index", "Store");
            }

            if (await _userManager.IsInRoleAsync(account, AppRoles.Customer))
            {
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl);

                return RedirectToAction("Index", "Home");
            }

            await _signInManager.SignOutAsync();

            ModelState.AddModelError(
                string.Empty,
                "This account does not have an application role."
            );

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult RegisterStore()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterStore(
            StoreRegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var account = new Account
            {
                UserName = model.Email.Trim(),
                Email = model.Email.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            var result = await _userManager.CreateAsync(
                account,
                model.Password
            );

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(model);
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var roleResult = await _userManager.AddToRoleAsync(
                    account,
                    AppRoles.Store
                );

                if (!roleResult.Succeeded)
                {
                    await transaction.RollbackAsync();
                    await _userManager.DeleteAsync(account);

                    foreach (var error in roleResult.Errors)
                        ModelState.AddModelError(string.Empty, error.Description);

                    return View(model);
                }

                var store = new Store
                {
                    AccountId = account.Id,
                    Name = model.StoreName.Trim(),
                    Description = model.Description?.Trim(),
                    StallNumber = model.StallNumber,
                    ApprovalStatus = StoreApprovalStatus.Pending
                };

                _context.Stores.Add(store);

                var storeHours = Enum.GetValues<DayOfWeek>()
                    .Select(day => new StoreHour
                    {
                        StoreId = account.Id,
                        DayOfWeek = day,
                        IsClosed = true
                    });

                _context.StoreHours.AddRange(storeHours);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                await _userManager.DeleteAsync(account);

                ModelState.AddModelError(
                    string.Empty,
                    "Store registration failed. Please try again."
                );

                return View(model);
            }

            await _signInManager.SignInAsync(account, false);

            return RedirectToAction("Index", "Store");
        }
    }
}