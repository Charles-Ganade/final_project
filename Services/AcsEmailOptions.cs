

using System.ComponentModel.DataAnnotations;

namespace final_project.Services
{
    public class AcsEmailOptions
{
    public const string SectionName = "Acs";

    [Required] public string ConnectionString { get; set; } = "";
    [Required] public string SenderAddress { get; set; } = "";
}
}