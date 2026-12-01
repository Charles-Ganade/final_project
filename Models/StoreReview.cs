using final_project.Models.Enums;

namespace final_project.Models
{
    public class StoreReview
    {
        public long Id { get; set; }

        public string StoreId { get; set; } = string.Empty;
        public string AdminAccountId { get; set; } = string.Empty;

        public StoreReviewAction Action { get; set; }

        public string? Reason { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Store Store { get; set; } = null!;
        public Account Admin { get; set; } = null!;
    }
}