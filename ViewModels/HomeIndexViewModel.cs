
using System.Collections.Generic;

namespace final_project.Models.ViewModels
{
    public class HomeIndexViewModel
    {
        public string? SearchTerm { get; set; }

        // "and" or "or"
        public string CategoryMatchMode { get; set; } = "or";

        public List<PublicStoreViewModel> Stores { get; set; } = new();
        public List<CategoryFilterOptionViewModel> Categories { get; set; } = new();
    }

    public class CategoryFilterOptionViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;

        // "", "include", or "exclude"
        public string Selection { get; set; } = "";
    }
}
