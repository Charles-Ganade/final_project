using System.ComponentModel.DataAnnotations;

namespace final_project.ViewModels
{
    public class StoreProfileViewModel
    {
        [Required]
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Description { get; set; }

        [Url]
        [StringLength(2048)]
        public string? CoverImageUrl { get; set; }

        public int? StallNumber { get; set; }
    }
}