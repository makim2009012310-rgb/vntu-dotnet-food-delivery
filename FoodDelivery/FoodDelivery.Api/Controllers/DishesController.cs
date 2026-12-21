using FoodDelivery.Api.Common;
using FoodDelivery.Api.Dtos;
using FoodDelivery.Api.Exceptions;
using FoodDelivery.Api.Mapping;
using FoodDelivery.DAL.Data;
using FoodDelivery.DAL.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Route("api/dishes")]
[Produces("application/json")]
public class DishesController : ControllerBase
{
    private readonly AppDbContext _db;

    public DishesController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/dishes?restaurantId=2&search=піца&onlyAvailable=true&sortBy=price&desc=true&page=1&pageSize=10
    [HttpGet]
    [ProducesResponseType<PagedResult<DishListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<DishListItemDto>>> GetAll(
        [FromQuery] DishQuery query, CancellationToken ct)
    {
        // 1. Фільтри
        var dishes = _db.Dishes.AsNoTracking();

        if (query.RestaurantId is not null)
            dishes = dishes.Where(d => d.RestaurantId == query.RestaurantId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            dishes = dishes.Where(d => d.Name.ToLower().Contains(search));
        }

        if (query.OnlyAvailable)
            dishes = dishes.Where(d => d.IsAvailable);

        // 2. Сортування (завжди з ThenBy(Id) для стабільного порядку)
        var sorted = query.SortBy?.ToLower() switch
        {
            "price" => query.Desc ? dishes.OrderByDescending(d => d.Price) : dishes.OrderBy(d => d.Price),
            _ => query.Desc ? dishes.OrderByDescending(d => d.Name) : dishes.OrderBy(d => d.Name)
        };

        // 3. Проєкція в DTO і пагінація
        return await sorted
            .ThenBy(d => d.Id)
            .Select(d => new DishListItemDto(d.Id, d.Name, d.Restaurant.Name,
                d.Price, d.WeightGrams, d.IsAvailable))
            .ToPagedResultAsync(query, ct);
    }

    // GET /api/dishes/5
    [HttpGet("{id:int}")]
    [ProducesResponseType<DishDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DishDetailsDto>> GetById(int id, CancellationToken ct)
    {
        return await FindDetails(id, ct)
            ?? throw new NotFoundException($"Страву з Id = {id} не знайдено.");
    }

    // POST /api/dishes
    [HttpPost]
    [ProducesResponseType<DishDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DishDetailsDto>> Create(SaveDishDto dto, CancellationToken ct)
    {
        await EnsureRestaurantExists(dto.RestaurantId, ct);
        await EnsureNameIsFree(dto.RestaurantId, dto.Name.Trim(), null, ct);

        var dish = new Dish();
        dish.Apply(dto);
        _db.Dishes.Add(dish);
        await _db.SaveChangesAsync(ct);

        var details = await FindDetails(dish.Id, ct);
        return CreatedAtAction(nameof(GetById), new { id = dish.Id }, details);
    }

    // PUT /api/dishes/5
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, SaveDishDto dto, CancellationToken ct)
    {
        var dish = await _db.Dishes.FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new NotFoundException($"Страву з Id = {id} не знайдено.");

        await EnsureRestaurantExists(dto.RestaurantId, ct);
        await EnsureNameIsFree(dto.RestaurantId, dto.Name.Trim(), id, ct);

        dish.Apply(dto);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // DELETE /api/dishes/5
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var dish = await _db.Dishes.FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new NotFoundException($"Страву з Id = {id} не знайдено.");

        if (await _db.OrderItems.AnyAsync(i => i.DishId == id, ct))
            throw new ConflictException("Страва вже використовується в замовленнях.");

        _db.Dishes.Remove(dish);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private Task<DishDetailsDto?> FindDetails(int id, CancellationToken ct) =>
        _db.Dishes
            .AsNoTracking()
            .Where(d => d.Id == id)
            .Select(d => new DishDetailsDto(d.Id, d.RestaurantId, d.Restaurant.Name, d.Name,
                d.Description, d.Price, d.WeightGrams, d.IsAvailable))
            .FirstOrDefaultAsync(ct);

    private async Task EnsureRestaurantExists(int restaurantId, CancellationToken ct)
    {
        if (!await _db.Restaurants.AnyAsync(r => r.Id == restaurantId, ct))
            throw new NotFoundException($"Ресторан з Id = {restaurantId} не знайдено.");
    }

    private async Task EnsureNameIsFree(int restaurantId, string name, int? exceptId, CancellationToken ct)
    {
        // назва страви унікальна в межах одного ресторану
        if (await _db.Dishes.AnyAsync(d => d.RestaurantId == restaurantId && d.Name == name && d.Id != exceptId, ct))
            throw new ConflictException($"У ресторані {restaurantId} вже є страва '{name}'.");
    }
}
