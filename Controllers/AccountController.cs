using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using final_project.Models.Enums;
using final_project.Services;
using final_project.ViewModels;

namespace final_project.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAccountService _accountService;

        public AccountController(IAccountService accountService)
        {
            _accountService = accountService;
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = await _accountService.RegisterCustomerAsync(
                model.Email,
                model.Password,
                model.DisplayName);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(model);
            }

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

            var result = await _accountService.LoginAsync(
                model.Email,
                model.Password,
                model.RememberMe);

            if (result.Status != AccountLoginStatus.Succeeded)
            {
                var errorMessage = result.Status switch
                {
                    AccountLoginStatus.InvalidCredentials =>
                        "Invalid email address or password.",
                    AccountLoginStatus.LockedOut =>
                        "Your account is temporarily locked. Please try again later.",
                    AccountLoginStatus.StoreProfileMissing =>
                        "No store profile is associated with this account.",
                    AccountLoginStatus.RoleMissing =>
                        "This account does not have an application role.",
                    _ => throw new InvalidOperationException(
                        "Account service returned an unsupported login result.")
                };

                ModelState.AddModelError(string.Empty, errorMessage);
                return View(model);
            }

            if (result.AccountKind == AccountKind.Admin)
            {
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl);

                return RedirectToAction("Index", "Admin");
            }

            if (result.AccountKind == AccountKind.Store)
            {
                if (result.StoreApprovalStatus == StoreApprovalStatus.Approved &&
                    !string.IsNullOrEmpty(returnUrl) &&
                    Url.IsLocalUrl(returnUrl))
                {
                    return LocalRedirect(returnUrl);
                }

                return RedirectToAction("Index", "Store");
            }

            if (result.AccountKind == AccountKind.Customer)
            {
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl);

                return RedirectToAction("Index", "Home");
            }

            throw new InvalidOperationException(
                "Account service returned a successful login without an account kind.");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _accountService.LogoutAsync();
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult RegisterStore()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", User.IsInRole("Store") ? "Store" : "Home");

            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterStore(StoreRegisterViewModel model)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", User.IsInRole("Store") ? "Store" : "Home");

            if (!ModelState.IsValid)
                return View(model);

            var result = await _accountService.RegisterStoreAsync(
                model.Email,
                model.Password,
                model.StoreName,
                model.Description,
                model.StallNumber);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(model);
            }

            return RedirectToAction("Index", "Store");
        }
    }
}