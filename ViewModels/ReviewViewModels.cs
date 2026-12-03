using System.ComponentModel.DataAnnotations;

namespace GroceryStore.ViewModels;

public class ReviewFormViewModel
{
    public int ProductId { get; set; }

    [Range(1, 5, ErrorMessage = "Оценка должна быть от 1 до 5")]
    [Display(Name = "Оценка")]
    public int Rating { get; set; } = 5;

    [Required(ErrorMessage = "Введите текст отзыва")]
    [StringLength(1000, MinimumLength = 10, ErrorMessage = "Отзыв должен быть от 10 до 1000 символов")]
    [Display(Name = "Отзыв")]
    public string Text { get; set; } = string.Empty;
}
