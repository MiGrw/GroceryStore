using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GroceryStore.Models;

public class User
{
    public int Id { get; set; }

    [Required, EmailAddress, StringLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Customer;

    [Required, StringLength(100), Display(Name = "Фамилия")]
    public string LastName { get; set; } = string.Empty;

    [Required, StringLength(100), Display(Name = "Имя")]
    public string FirstName { get; set; } = string.Empty;

    [StringLength(100), Display(Name = "Отчество")]
    public string? MiddleName { get; set; }

    [StringLength(30), Display(Name = "Телефон")]
    public string? Phone { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public bool IsActive { get; set; } = true;

    [NotMapped]
    public string FullName => string.Join(" ", new[] { LastName, FirstName, MiddleName }
        .Where(x => !string.IsNullOrWhiteSpace(x)));

    public Cart? Cart { get; set; }

    public ICollection<Order> Orders { get; set; } = new List<Order>();

    public ICollection<StockReceipt> StockReceipts { get; set; } = new List<StockReceipt>();

    public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();

    public ICollection<Review> Reviews { get; set; } = new List<Review>();
}
