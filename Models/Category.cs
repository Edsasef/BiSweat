using System.ComponentModel.DataAnnotations;

namespace BiSweat.Models;

public class Category
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Kategori adı zorunludur.")]
    [StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(90)]
    public string Slug { get; set; } = string.Empty;

    [StringLength(260)]
    public string Description { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
