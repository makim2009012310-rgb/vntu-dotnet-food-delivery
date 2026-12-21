# FoodDelivery API — практична робота №6

Івонік Максим Вячеславович, група 3ПІ-24б, ВНТУ. Варіант 4 — сервіс доставки їжі.

REST API на ASP.NET Core (.NET 10) з EF Core і SQLite. Ресторани, страви й замовлення:
CRUD, фільтрація, пошук, сортування, пагінація, валідація DTO, помилки у форматі ProblemDetails,
переходи статусів замовлення New → Cooking → OnTheWay → Delivered та скасування.
Документація й перевірка запитів — Scalar.

## Структура

- `FoodDelivery/FoodDelivery.DAL` — сутності та `AppDbContext` (з кіту викладача).
- `FoodDelivery/FoodDelivery.Api` — контролери, DTO, мапінг, обробка помилок.
  - `Controllers/RestaurantsController.cs` — `/api/restaurants`
  - `Controllers/DishesController.cs` — `/api/dishes`
  - `Controllers/OrdersController.cs` — `/api/orders`, позиції замовлення, зміна статусу
  - `Infrastructure/AppExceptionHandler.cs` — єдиний формат помилок

## Запуск

1. Поклади `app.db` з кіту у `FoodDelivery/FoodDelivery.Api/` (база не зберігається в репозиторії).
2. `step1_build.bat` — збирання.
3. `step2_run.bat` — запуск, далі відкрий http://localhost:5081/scalar
