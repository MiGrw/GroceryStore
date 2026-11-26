using System.Globalization;

namespace GroceryStore.Models;

public static class Format
{
    private static readonly CultureInfo Ru = new("ru-RU");

    public static string Money(decimal value) => value.ToString("N2", Ru) + " ₽";

    public static string Date(DateTime value) => value.ToString("dd.MM.yyyy HH:mm", Ru);

    public static string ShortDate(DateTime value) => value.ToString("dd.MM.yyyy", Ru);
}
