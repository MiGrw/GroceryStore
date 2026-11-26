using System.ComponentModel.DataAnnotations;

namespace GroceryStore.Models;

public class Category
{
    public int Id { get; set; }

    [Required, StringLength(100), Display(Name = "Название")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500), Display(Name = "Описание")]
    public string? Description { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
