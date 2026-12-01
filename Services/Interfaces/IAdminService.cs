using final_project.Models;

namespace final_project.Services
{
    public interface IAdminService
    {
        Task<List<Store>> GetPendingStoresAsync();

        Task<Store?> GetStoreDetailsAsync(string id);

        Task<AdminOperationResult> ApproveStoreAsync(
            string id,
            string adminAccountId);

        Task<AdminOperationResult> RejectStoreAsync(
            string id,
            string reason,
            string adminAccountId);

        Task<AdminOperationResult> SuspendStoreAsync(
            string id,
            string? reason,
            string adminAccountId);

        Task<List<Category>> GetCategoriesAsync();

        Task<AdminOperationResult> CreateCategoryAsync(string name);

        Task<AdminOperationResult> EditCategoryAsync(int id, string name);

        Task<AdminOperationResult> DeleteCategoryAsync(int id);
    }
}
