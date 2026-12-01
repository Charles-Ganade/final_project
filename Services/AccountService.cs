using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using final_project.Data;
using final_project.Models;
using final_project.Models.Enums;

namespace final_project.Services
{
    public class AccountService : IAccountService
    {
        private readonly UserManager<Account> _userManager;
        private readonly SignInManager<Account> _signInManager;
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AccountService> _logger;

        public AccountService(
            UserManager<Account> userManager,
            SignInManager<Account> signInManager,
            ApplicationDbContext context,
            ILogger<AccountService> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
            _logger = logger;
        }

        public Task<IdentityResult> RegisterCustomerAsync(
            string email,
            string password,
            string displayName)
        {
            var trimmedDisplayName = displayName.Trim();

            return RegisterAccountAsync(
                email,
                password,
                AppRoles.Customer,
                accountId => _context.Customers.Add(new Customer
                {
                    AccountId = accountId,
                    DisplayName = trimmedDisplayName
                }),
                "Registration could not be completed. Please try again.");
        }

        public Task<IdentityResult> RegisterStoreAsync(
            string email,
            string password,
            string storeName,
            string? description,
            int? stallNumber)
        {
            var trimmedStoreName = storeName.Trim();
            var trimmedDescription = description?.Trim();

            return RegisterAccountAsync(
                email,
                password,
                AppRoles.Store,
                accountId =>
                {
                    _context.Stores.Add(new Store
                    {
                        AccountId = accountId,
                        Name = trimmedStoreName,
                        Description = trimmedDescription,
                        StallNumber = stallNumber,
                        ApprovalStatus = StoreApprovalStatus.Pending
                    });

                    _context.StoreHours.AddRange(
                        Enum.GetValues<DayOfWeek>().Select(day => new StoreHour
                        {
                            StoreId = accountId,
                            DayOfWeek = day,
                            IsClosed = true
                        }));
                },
                "Store registration failed. Please try again.");
        }

        public async Task<AccountLoginResult> LoginAsync(
            string email,
            string password,
            bool rememberMe)
        {
            var account = await _userManager.FindByEmailAsync(email.Trim());

            if (account == null)
                return new AccountLoginResult(AccountLoginStatus.InvalidCredentials);

            var signInResult = await _signInManager.PasswordSignInAsync(
                account,
                password,
                rememberMe,
                lockoutOnFailure: true);

            if (signInResult.IsLockedOut)
                return new AccountLoginResult(AccountLoginStatus.LockedOut);

            if (!signInResult.Succeeded)
                return new AccountLoginResult(AccountLoginStatus.InvalidCredentials);

            if (await _userManager.IsInRoleAsync(account, AppRoles.Admin))
            {
                return new AccountLoginResult(
                    AccountLoginStatus.Succeeded,
                    AccountKind.Admin);
            }

            if (await _userManager.IsInRoleAsync(account, AppRoles.Store))
            {
                var store = await _context.Stores
                    .FirstOrDefaultAsync(s => s.AccountId == account.Id);

                if (store == null)
                {
                    await _signInManager.SignOutAsync();
                    return new AccountLoginResult(AccountLoginStatus.StoreProfileMissing);
                }

                return new AccountLoginResult(
                    AccountLoginStatus.Succeeded,
                    AccountKind.Store,
                    store.ApprovalStatus);
            }

            if (await _userManager.IsInRoleAsync(account, AppRoles.Customer))
            {
                return new AccountLoginResult(
                    AccountLoginStatus.Succeeded,
                    AccountKind.Customer);
            }

            await _signInManager.SignOutAsync();
            return new AccountLoginResult(AccountLoginStatus.RoleMissing);
        }

        public Task LogoutAsync()
        {
            return _signInManager.SignOutAsync();
        }

        private async Task<IdentityResult> RegisterAccountAsync(
            string email,
            string password,
            string role,
            Action<string> addProfile,
            string databaseFailureMessage)
        {
            var normalizedEmail = email.Trim();
            var account = new Account
            {
                UserName = normalizedEmail,
                Email = normalizedEmail,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(account, password);

            if (!createResult.Succeeded)
                return createResult;

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var roleResult = await _userManager.AddToRoleAsync(account, role);

                if (!roleResult.Succeeded)
                {
                    await transaction.RollbackAsync();
                    _context.ChangeTracker.Clear();
                    await DeleteAccountAsync(account, role);
                    return roleResult;
                }

                addProfile(account.Id);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (DbUpdateException exception)
            {
                await transaction.RollbackAsync();
                _context.ChangeTracker.Clear();
                await DeleteAccountAsync(account, role);

                _logger.LogError(
                    exception,
                    "Database failure while registering an account with the {Role} role.",
                    role);

                return IdentityResult.Failed(new IdentityError
                {
                    Description = databaseFailureMessage
                });
            }

            await _signInManager.SignInAsync(account, isPersistent: false);
            return IdentityResult.Success;
        }

        private async Task DeleteAccountAsync(Account account, string role)
        {
            var deleteResult = await _userManager.DeleteAsync(account);

            if (!deleteResult.Succeeded)
            {
                _logger.LogError(
                    "Failed to clean up an account after {Role} registration failed: {Errors}",
                    role,
                    string.Join("; ", deleteResult.Errors.Select(e => e.Description)));
            }
        }
    }
}
