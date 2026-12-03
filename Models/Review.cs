using System.ComponentModel.DataAnnotations;

namespace GroceryStore.Models;

public class Review
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public Product? Product { get; set; }

    public int UserId { get; set; }

    public User? User { get; set; }

    [Range(1, 5)]
    public int Rating { get; set; }

    [Required, StringLength(1000)]
    public string Text { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public bool IsHidden { get; set; }
}
