using System.ComponentModel.DataAnnotations;
using FoodDelivery.Api.Common;
using FoodDelivery.DAL.Entities;

namespace FoodDelivery.Api.Dtos;

/// <summary>Замовлення в списку.</summary>
public record OrderListItemDto(int Id, string CustomerName, string? RestaurantName,
    DateTime CreatedAt, OrderStatus Status, decimal Total);

/// <summary>Позиція замовлення.</summary>
public record OrderItemDto(int Id, int DishId, string DishName, int Quantity,
    decimal UnitPrice, decimal LineTotal);

/// <summary>Деталі замовлення з позиціями.</summary>
public record OrderDetailsDto(int Id, int CustomerId, string CustomerName, string? RestaurantName,
    string DeliveryAddress, DateTime CreatedAt, OrderStatus Status,
    List<OrderItemDto> Items, decimal Total);

/// <summary>Створення замовлення.</summary>
public class CreateOrderDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Вкажіть клієнта.")]
    public int CustomerId { get; set; }

    /// <summary>Якщо не передано, береться адреса клієнта за замовчуванням.</summary>
    [StringLength(200, MinimumLength = 5, ErrorMessage = "Адреса доставки має містити від 5 до 200 символів.")]
    public string? DeliveryAddress { get; set; }
}

/// <summary>Додавання позиції.</summary>
public class AddOrderItemDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Вкажіть страву.")]
    public int DishId { get; set; }

    [Range(1, 20, ErrorMessage = "Кількість має бути від 1 до 20.")]
    public int Quantity { get; set; }
}

/// <summary>Зміна кількості в позиції.</summary>
public class UpdateOrderItemDto
{
    [Range(1, 20, ErrorMessage = "Кількість має бути від 1 до 20.")]
    public int Quantity { get; set; }
}

/// <summary>Параметри списку замовлень (сортування за датою створення).</summary>
public class OrderQuery : PageQuery
{
    /// <summary>Статус: New, Cooking, OnTheWay, Delivered, Cancelled.</summary>
    public OrderStatus? Status { get; set; }

    /// <summary>Замовлення, у яких є страви цього ресторану.</summary>
    public int? RestaurantId { get; set; }
}
