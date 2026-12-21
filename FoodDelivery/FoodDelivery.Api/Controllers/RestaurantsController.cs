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
[Route("api/restaurants")]
[Produces("application/json")]
public class RestaurantsController : ControllerBase
{
    private readonly AppDbContext _db;

    public RestaurantsController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/restaurants
    [HttpGet]
    [ProducesResponseType<List<RestaurantDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<RestaurantDto>>> GetAll(CancellationToken ct)
    {
        return await _db.Restaurants
            .AsNoTracking()
            .OrderBy(r => r.Id)
            .Select(r => new RestaurantDto(r.Id, r.Name, r.Address, r.MinOrderAmount, r.IsOpen))
            .ToListAsync(ct);
    }

    // GET /api/restaurants/5
    [HttpGet("{id:int}")]
    [ProducesResponseType<RestaurantDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RestaurantDto>> GetById(int id, CancellationToken ct)
    {
        return await _db.Restaurants
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new RestaurantDto(r.Id, r.Name, r.Address, r.MinOrderAmount, r.IsOpen))
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException($"Ресторан з Id = {id} не знайдено.");
    }

    // GET /api/restaurants/5/dishes
    [HttpGet("{id:int}/dishes")]
    [ProducesResponseType<List<DishListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<DishListItemDto>>> GetDishes(int id, CancellationToken ct)
    {
        if (!await _db.Restaurants.AnyAsync(r => r.Id == id, ct))
            throw new NotFoundException($"Ресторан з Id = {id} не знайдено.");

        return await _db.Dishes
            .AsNoTracking()
            .Where(d => d.RestaurantId == id)
            .OrderBy(d => d.Id)
            .Select(d => new DishListItemDto(d.Id, d.Name, d.Restaurant.Name, d.Price, d.WeightGrams, d.IsAvailable))
            .ToListAsync(ct);
    }

    // POST /api/restaurants
    [HttpPost]
    [ProducesResponseType<RestaurantDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RestaurantDto>> Create(SaveRestaurantDto dto, CancellationToken ct)
    {
        await EnsureNameIsFree(dto.Name.Trim(), null, ct);

        var restaurant = new Restaurant();
        restaurant.Apply(dto);
        _db.Restaurants.Add(restaurant);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = restaurant.Id }, restaurant.ToDto());
    }

    // PUT /api/restaurants/5
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, SaveRestaurantDto dto, CancellationToken ct)
    {
        var restaurant = await _db.Restaurants.FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException($"Ресторан з Id = {id} не знайдено.");

        await EnsureNameIsFree(dto.Name.Trim(), id, ct);

        restaurant.Apply(dto);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // DELETE /api/restaurants/5
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var restaurant = await _db.Restaurants.FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException($"Ресторан з Id = {id} не знайдено.");

        if (await _db.Dishes.AnyAsync(d => d.RestaurantId == id, ct))
            throw new ConflictException("Ресторан має страви. Спочатку видаліть їх.");

        _db.Restaurants.Remove(restaurant);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private async Task EnsureNameIsFree(string name, int? exceptId, CancellationToken ct)
    {
        if (await _db.Restaurants.AnyAsync(r => r.Name == name && r.Id != exceptId, ct))
            throw new ConflictException($"Ресторан з назвою '{name}' уже існує.");
    }
}
