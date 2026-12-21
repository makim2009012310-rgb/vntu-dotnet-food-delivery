using System.ComponentModel.DataAnnotations;

namespace FoodDelivery.Api.Dtos;

/// <summary>Ресторан у відповіді API.</summary>
public record RestaurantDto(int Id, string Name, string Address, decimal MinOrderAmount, bool IsOpen);

/// <summary>Дані для створення або зміни ресторану.</summary>
public class SaveRestaurantDto
{
    [Required(ErrorMessage = "Назва ресторану обов'язкова.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Назва ресторану має містити від 2 до 100 символів.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Адреса обов'язкова.")]
    [StringLength(200, MinimumLength = 5, ErrorMessage = "Адреса має містити від 5 до 200 символів.")]
    public string Address { get; set; } = string.Empty;

    [Range(0, double.MaxValue, ErrorMessage = "Мінімальна сума замовлення не може бути від'ємною.")]
    public decimal MinOrderAmount { get; set; }

    public bool IsOpen { get; set; } = true;
}
