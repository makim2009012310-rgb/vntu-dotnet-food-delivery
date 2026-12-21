using System.ComponentModel.DataAnnotations;
using FoodDelivery.Api.Common;

namespace FoodDelivery.Api.Dtos;

/// <summary>Страва в списку.</summary>
public record DishListItemDto(int Id, string Name, string RestaurantName,
    decimal Price, int WeightGrams, bool IsAvailable);

/// <summary>Повна інформація про страву з назвою ресторану.</summary>
public record DishDetailsDto(int Id, int RestaurantId, string RestaurantName, string Name,
    string? Description, decimal Price, int WeightGrams, bool IsAvailable);

/// <summary>Дані для створення або зміни страви.</summary>
public class SaveDishDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Вкажіть ресторан.")]
    public int RestaurantId { get; set; }

    [Required(ErrorMessage = "Назва страви обов'язкова.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Назва страви має містити від 2 до 100 символів.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Опис не довший за 500 символів.")]
    public string? Description { get; set; }

    [Range(0.01, 100000, ErrorMessage = "Ціна має бути більшою за 0.")]
    public decimal Price { get; set; }

    [Range(1, 5000, ErrorMessage = "Вага має бути від 1 до 5000 г.")]
    public int WeightGrams { get; set; }

    public bool IsAvailable { get; set; } = true;
}

/// <summary>Параметри списку страв.</summary>
public class DishQuery : PageQuery
{
    /// <summary>Тільки страви цього ресторану.</summary>
    public int? RestaurantId { get; set; }

    /// <summary>Пошук за назвою без урахування регістру.</summary>
    public string? Search { get; set; }

    /// <summary>Тільки доступні страви.</summary>
    public bool OnlyAvailable { get; set; }

    /// <summary>Поле сортування: name або price.</summary>
    [RegularExpression("^(?i)(name|price)$", ErrorMessage = "sortBy може бути лише name або price.")]
    public string? SortBy { get; set; }
}
