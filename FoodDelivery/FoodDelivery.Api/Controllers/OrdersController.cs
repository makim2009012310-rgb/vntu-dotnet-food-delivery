using FoodDelivery.Api.Common;
using FoodDelivery.Api.Dtos;
using FoodDelivery.Api.Exceptions;
using FoodDelivery.DAL.Data;
using FoodDelivery.DAL.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Produces("application/json")]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _db;

    public OrdersController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/orders?status=New&restaurantId=2&desc=true&page=1&pageSize=10
    [HttpGet]
    [ProducesResponseType<PagedResult<OrderListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<OrderListItemDto>>> GetAll(
        [FromQuery] OrderQuery query, CancellationToken ct)
    {
        var orders = _db.Orders.AsNoTracking();

        if (query.Status is not null)
            orders = orders.Where(o => o.Status == query.Status);

        // ресторан замовлення визначається за його стравами
        if (query.RestaurantId is not null)
            orders = orders.Where(o => o.Items.Any(i => i.Dish.RestaurantId == query.RestaurantId));

        var sorted = query.Desc
            ? orders.OrderByDescending(o => o.CreatedAt)
            : orders.OrderBy(o => o.CreatedAt);

        return await sorted
            .ThenBy(o => o.Id)
            .Select(o => new OrderListItemDto(
                o.Id,
                o.Customer.FullName,
                o.Items.Select(i => i.Dish.Restaurant.Name).FirstOrDefault(),
                o.CreatedAt,
                o.Status,
                o.Items.Sum(i => i.UnitPrice * i.Quantity)))
            .ToPagedResultAsync(query, ct);
    }

    // GET /api/orders/5
    [HttpGet("{id:int}")]
    [ProducesResponseType<OrderDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDetailsDto>> GetById(int id, CancellationToken ct)
    {
        return await FindDetails(id, ct)
            ?? throw new NotFoundException($"Замовлення з Id = {id} не знайдено.");
    }

    // POST /api/orders
    [HttpPost]
    [ProducesResponseType<OrderDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDetailsDto>> Create(CreateOrderDto dto, CancellationToken ct)
    {
        var customer = await _db.Customers.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == dto.CustomerId, ct)
            ?? throw new NotFoundException($"Клієнта з Id = {dto.CustomerId} не знайдено.");

        var order = new Order
        {
            CustomerId = customer.Id,
            // якщо адресу не передано, беремо адресу клієнта за замовчуванням
            DeliveryAddress = dto.DeliveryAddress?.Trim() ?? customer.DefaultAddress,
            CreatedAt = DateTime.UtcNow,
            Status = OrderStatus.New
        };
        _db.Orders.Add(order);
        await _db.SaveChangesAsync(ct);

        var details = await FindDetails(order.Id, ct);
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, details);
    }

    // POST /api/orders/5/items
    [HttpPost("{id:int}/items")]
    [ProducesResponseType<OrderDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<OrderDetailsDto>> AddItem(int id, AddOrderItemDto dto, CancellationToken ct)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == id, ct)
            ?? throw new NotFoundException($"Замовлення з Id = {id} не знайдено.");
        EnsureItemsCanChange(order);

        var dish = await _db.Dishes.Include(d => d.Restaurant)
            .FirstOrDefaultAsync(d => d.Id == dto.DishId, ct)
            ?? throw new NotFoundException($"Страву з Id = {dto.DishId} не знайдено.");

        if (!dish.IsAvailable)
            throw new BusinessRuleException($"Страва '{dish.Name}' зараз недоступна.");
        if (!dish.Restaurant.IsOpen)
            throw new BusinessRuleException($"Ресторан '{dish.Restaurant.Name}' зараз зачинений.");

        // одне замовлення - один ресторан
        var otherRestaurant = await _db.OrderItems
            .Where(i => i.OrderId == id && i.Dish.RestaurantId != dish.RestaurantId)
            .Select(i => i.Dish.Restaurant.Name)
            .FirstOrDefaultAsync(ct);
        if (otherRestaurant is not null)
            throw new BusinessRuleException(
                $"Замовлення вже містить страви ресторану '{otherRestaurant}'. Страви різних ресторанів в одному замовленні не дозволені.");

        if (await _db.OrderItems.AnyAsync(i => i.OrderId == id && i.DishId == dto.DishId, ct))
            throw new ConflictException($"Страва '{dish.Name}' уже є в замовленні. Змініть кількість у позиції.");

        _db.OrderItems.Add(new OrderItem
        {
            OrderId = id,
            DishId = dish.Id,
            Quantity = dto.Quantity,
            UnitPrice = dish.Price // ціна копіюється на момент додавання
        });
        await _db.SaveChangesAsync(ct);

        var details = await FindDetails(id, ct);
        return CreatedAtAction(nameof(GetById), new { id }, details);
    }

    // PUT /api/orders/5/items/12
    [HttpPut("{id:int}/items/{lineId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateItem(int id, int lineId, UpdateOrderItemDto dto, CancellationToken ct)
    {
        var item = await FindItem(id, lineId, ct);
        EnsureItemsCanChange(item.Order);

        item.Quantity = dto.Quantity;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // DELETE /api/orders/5/items/12
    [HttpDelete("{id:int}/items/{lineId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteItem(int id, int lineId, CancellationToken ct)
    {
        var item = await FindItem(id, lineId, ct);
        EnsureItemsCanChange(item.Order);

        _db.OrderItems.Remove(item);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // POST /api/orders/5/start-cooking   New -> Cooking
    [HttpPost("{id:int}/start-cooking")]
    [ProducesResponseType<OrderDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<OrderDetailsDto>> StartCooking(int id, CancellationToken ct)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == id, ct)
            ?? throw new NotFoundException($"Замовлення з Id = {id} не знайдено.");
        EnsureTransition(order, OrderStatus.New, OrderStatus.Cooking);

        var lines = await _db.OrderItems
            .Where(i => i.OrderId == id)
            .Select(i => new { Sum = i.UnitPrice * i.Quantity, i.Dish.Restaurant.MinOrderAmount, i.Dish.Restaurant.Name })
            .ToListAsync(ct);
        if (lines.Count == 0)
            throw new BusinessRuleException("Не можна готувати порожнє замовлення.");

        var total = lines.Sum(l => l.Sum);
        if (total < lines[0].MinOrderAmount)
            throw new BusinessRuleException(
                $"Сума замовлення {total} грн менша за мінімальну для ресторану '{lines[0].Name}' ({lines[0].MinOrderAmount} грн).");

        return await SetStatus(order, OrderStatus.Cooking, ct);
    }

    // POST /api/orders/5/dispatch   Cooking -> OnTheWay
    [HttpPost("{id:int}/dispatch")]
    [ProducesResponseType<OrderDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<OrderDetailsDto>> Dispatch(int id, CancellationToken ct) =>
        Move(id, OrderStatus.Cooking, OrderStatus.OnTheWay, ct);

    // POST /api/orders/5/deliver   OnTheWay -> Delivered
    [HttpPost("{id:int}/deliver")]
    [ProducesResponseType<OrderDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<OrderDetailsDto>> Deliver(int id, CancellationToken ct) =>
        Move(id, OrderStatus.OnTheWay, OrderStatus.Delivered, ct);

    // POST /api/orders/5/cancel   New -> Cancelled
    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType<OrderDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<OrderDetailsDto>> Cancel(int id, CancellationToken ct) =>
        Move(id, OrderStatus.New, OrderStatus.Cancelled, ct);

    // ---------- допоміжні методи ----------

    private async Task<ActionResult<OrderDetailsDto>> Move(int id, OrderStatus from, OrderStatus to,
        CancellationToken ct)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == id, ct)
            ?? throw new NotFoundException($"Замовлення з Id = {id} не знайдено.");
        EnsureTransition(order, from, to);
        return await SetStatus(order, to, ct);
    }

    private async Task<ActionResult<OrderDetailsDto>> SetStatus(Order order, OrderStatus to, CancellationToken ct)
    {
        order.Status = to;
        await _db.SaveChangesAsync(ct);
        return (await FindDetails(order.Id, ct))!;
    }

    private static void EnsureTransition(Order order, OrderStatus from, OrderStatus to)
    {
        if (order.Status != from)
            throw new ConflictException(
                $"Недопустимий перехід: замовлення в статусі {order.Status}, а перейти в {to} можна лише зі статусу {from}.");
    }

    private static void EnsureItemsCanChange(Order order)
    {
        if (order.Status != OrderStatus.New)
            throw new ConflictException(
                $"Позиції можна змінювати лише в статусі New. Поточний статус: {order.Status}.");
    }

    private async Task<OrderItem> FindItem(int orderId, int lineId, CancellationToken ct)
    {
        if (!await _db.Orders.AnyAsync(o => o.Id == orderId, ct))
            throw new NotFoundException($"Замовлення з Id = {orderId} не знайдено.");

        // позицію шукаємо тільки в межах свого замовлення
        return await _db.OrderItems.Include(i => i.Order)
            .FirstOrDefaultAsync(i => i.Id == lineId && i.OrderId == orderId, ct)
            ?? throw new NotFoundException($"Позицію {lineId} у замовленні {orderId} не знайдено.");
    }

    private Task<OrderDetailsDto?> FindDetails(int id, CancellationToken ct) =>
        _db.Orders
            .AsNoTracking()
            .Where(o => o.Id == id)
            .Select(o => new OrderDetailsDto(
                o.Id,
                o.CustomerId,
                o.Customer.FullName,
                o.Items.Select(i => i.Dish.Restaurant.Name).FirstOrDefault(),
                o.DeliveryAddress,
                o.CreatedAt,
                o.Status,
                o.Items
                    .OrderBy(i => i.Id)
                    .Select(i => new OrderItemDto(i.Id, i.DishId, i.Dish.Name, i.Quantity,
                        i.UnitPrice, i.UnitPrice * i.Quantity))
                    .ToList(),
                o.Items.Sum(i => i.UnitPrice * i.Quantity)))
            .FirstOrDefaultAsync(ct);
}
