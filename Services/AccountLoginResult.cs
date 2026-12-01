using final_project.Models.Enums;

namespace final_project.Services
{
    public enum AccountLoginStatus
    {
        Succeeded,
        InvalidCredentials,
        LockedOut,
        StoreProfileMissing,
        RoleMissing
    }

    public enum AccountKind
    {
        Admin,
        Store,
        Customer
    }

    public sealed record AccountLoginResult(
        AccountLoginStatus Status,
        AccountKind? AccountKind = null,
        StoreApprovalStatus? StoreApprovalStatus = null);
}
