using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using final_project.Data;
using final_project.Models;
using final_project.ViewModels;
using final_project.Models.Enums;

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
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginViewModel model,
            string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var account = await _userManager.FindByEmailAsync(
                model.Email.Trim()
            );

            if (account == null ||
                !await _userManager.IsInRoleAsync(account, AppRoles.Customer))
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

            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(returnUrl) &&
                    Url.IsLocalUrl(returnUrl))
                {
                    return LocalRedirect(returnUrl);
                }

                return RedirectToAction("Index", "Home");
            }

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Your account is temporarily locked. Please try again later."
                );
            }
            else
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid email address or password."
                );
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction("Index", "Home");
        }
    }
}