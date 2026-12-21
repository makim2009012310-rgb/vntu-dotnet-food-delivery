using FoodDelivery.Api.Dtos;
using FoodDelivery.DAL.Entities;

namespace FoodDelivery.Api.Mapping;

/// <summary>Ручний мапінг Entity -> DTO і DTO -> Entity.</summary>
public static class MappingExtensions
{
    public static RestaurantDto ToDto(this Restaurant r) =>
        new(r.Id, r.Name, r.Address, r.MinOrderAmount, r.IsOpen);

    public static void Apply(this Restaurant r, SaveRestaurantDto dto)
    {
        r.Name = dto.Name.Trim();
        r.Address = dto.Address.Trim();
        r.MinOrderAmount = dto.MinOrderAmount;
        r.IsOpen = dto.IsOpen;
    }

    public static void Apply(this Dish d, SaveDishDto dto)
    {
        d.RestaurantId = dto.RestaurantId;
        d.Name = dto.Name.Trim();
        d.Description = dto.Description;
        d.Price = dto.Price;
        d.WeightGrams = dto.WeightGrams;
        d.IsAvailable = dto.IsAvailable;
    }
}
