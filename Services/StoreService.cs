using Microsoft.EntityFrameworkCore;
using final_project.Data;
using final_project.Models;
using final_project.ViewModels;

namespace final_project.Services
{
    public class StoreService : IStoreService
    {
        private readonly ApplicationDbContext _context;

        public StoreService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<StoreIndexViewModel?> GetIndexViewModelAsync(
            string accountId)
        {
            var store = await _context.Stores
                .Include(store => store.Items)
                .Include(store => store.StoreCategories)
                .FirstOrDefaultAsync(store => store.AccountId == accountId);

            if (store == null)
                return null;

            var hours = await _context.StoreHours
                .Where(hour => hour.StoreId == accountId)
                .ToListAsync();

            return new StoreIndexViewModel
            {
                Store = store,
                AvailableCategories = await _context.Categories
                    .OrderBy(category => category.Name)
                    .ToListAsync(),
                SelectedCategoryIds = store.StoreCategories
                    .Select(category => category.CategoryId)
                    .ToList(),
                Hours = Enum.GetValues<DayOfWeek>()
                    .Select(day =>
                    {
                        var existing = hours.FirstOrDefault(
                            hour => hour.DayOfWeek == day);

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
        }

        public async Task<StoreProfileViewModel?> GetProfileViewModelAsync(
            string accountId)
        {
            var store = await _context.Stores
                .FirstOrDefaultAsync(store => store.AccountId == accountId);

            if (store == null)
                return null;

            return new StoreProfileViewModel
            {
                Name = store.Name,
                Description = store.Description,
                CoverImageUrl = store.CoverImageUrl,
                StallNumber = store.StallNumber
            };
        }

        public Task<Store?> GetRegistrationStatusAsync(string accountId)
        {
            return _context.Stores
                .FirstOrDefaultAsync(store => store.AccountId == accountId);
        }

        public async Task<StoreOperationResult> UpdateProfileAsync(
            string accountId,
            StoreProfileViewModel model)
        {
            var store = await _context.Stores
                .FirstOrDefaultAsync(store => store.AccountId == accountId);

            if (store == null)
                return new StoreOperationResult(StoreOperationStatus.NotFound);

            store.Name = model.Name.Trim();
            store.Description = model.Description?.Trim();
            store.CoverImageUrl = model.CoverImageUrl?.Trim();
            store.StallNumber = model.StallNumber;

            await _context.SaveChangesAsync();
            return new StoreOperationResult(StoreOperationStatus.Succeeded);
        }

        public async Task<StoreOperationResult> CreateItemAsync(
            string accountId,
            StoreItemViewModel item)
        {
            var storeExists = await _context.Stores
                .AnyAsync(store => store.AccountId == accountId);

            if (!storeExists)
                return new StoreOperationResult(StoreOperationStatus.NotFound);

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
            return new StoreOperationResult(StoreOperationStatus.Succeeded);
        }

        public async Task<StoreOperationResult> EditItemAsync(
            string accountId,
            long id,
            StoreItemViewModel model)
        {
            var item = await _context.Items
                .FirstOrDefaultAsync(item =>
                    item.Id == id &&
                    item.StoreId == accountId);

            if (item == null)
                return new StoreOperationResult(StoreOperationStatus.NotFound);

            item.Name = model.Name.Trim();
            item.Description = model.Description?.Trim();
            item.Price = model.Price;
            item.ImageUrl = model.ImageUrl?.Trim();
            item.IsAvailable = model.IsAvailable;

            await _context.SaveChangesAsync();
            return new StoreOperationResult(StoreOperationStatus.Succeeded);
        }

        public async Task<StoreOperationResult> DeleteItemAsync(
            string accountId,
            long id)
        {
            var item = await _context.Items
                .FirstOrDefaultAsync(item =>
                    item.Id == id &&
                    item.StoreId == accountId);

            if (item == null)
                return new StoreOperationResult(StoreOperationStatus.NotFound);

            _context.Items.Remove(item);
            await _context.SaveChangesAsync();
            return new StoreOperationResult(StoreOperationStatus.Succeeded);
        }

        public async Task<StoreOperationResult> ToggleItemAvailabilityAsync(
            string accountId,
            long id)
        {
            var item = await _context.Items
                .FirstOrDefaultAsync(item =>
                    item.Id == id &&
                    item.StoreId == accountId);

            if (item == null)
                return new StoreOperationResult(StoreOperationStatus.NotFound);

            item.IsAvailable = !item.IsAvailable;
            await _context.SaveChangesAsync();
            return new StoreOperationResult(StoreOperationStatus.Succeeded);
        }

        public async Task<StoreOperationResult> UpdateCategoriesAsync(
            string accountId,
            List<int> selectedCategoryIds)
        {
            var store = await _context.Stores
                .Include(store => store.StoreCategories)
                .FirstOrDefaultAsync(store => store.AccountId == accountId);

            if (store == null)
                return new StoreOperationResult(StoreOperationStatus.NotFound);

            var categoryIds = selectedCategoryIds.Distinct().ToList();

            var validCategoryCount = await _context.Categories
                .CountAsync(category => categoryIds.Contains(category.Id));

            if (validCategoryCount != categoryIds.Count)
            {
                return new StoreOperationResult(
                    StoreOperationStatus.InvalidCategories);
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
            return new StoreOperationResult(StoreOperationStatus.Succeeded);
        }

        public async Task<StoreOperationResult> UpdateHoursAsync(
            string accountId,
            List<StoreHourViewModel>? hours)
        {
            if (hours == null ||
                hours.Count != 7 ||
                hours.Any(hour =>
                    !Enum.IsDefined(typeof(DayOfWeek), hour.DayOfWeek)) ||
                hours.Select(hour => hour.DayOfWeek).Distinct().Count() != 7)
            {
                return new StoreOperationResult(StoreOperationStatus.InvalidHours);
            }

            foreach (var hour in hours)
            {
                if (!hour.IsClosed &&
                    (!hour.OpenTime.HasValue ||
                    !hour.CloseTime.HasValue ||
                    hour.CloseTime.Value <= hour.OpenTime.Value))
                {
                    return new StoreOperationResult(
                        StoreOperationStatus.InvalidHour,
                        hour.DayOfWeek);
                }
            }

            var storeExists = await _context.Stores
                .AnyAsync(store => store.AccountId == accountId);

            if (!storeExists)
                return new StoreOperationResult(StoreOperationStatus.NotFound);

            var existingHours = await _context.StoreHours
                .Where(hour => hour.StoreId == accountId)
                .ToListAsync();

            foreach (var submitted in hours)
            {
                var existing = existingHours.FirstOrDefault(
                    hour => hour.DayOfWeek == submitted.DayOfWeek);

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
            return new StoreOperationResult(StoreOperationStatus.Succeeded);
        }
    }
}
