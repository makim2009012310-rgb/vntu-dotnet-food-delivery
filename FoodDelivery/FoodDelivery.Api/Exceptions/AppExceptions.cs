namespace FoodDelivery.Api.Exceptions;

/// <summary>Запису за адресою або за id з тіла запиту не існує (404).</summary>
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}

/// <summary>Запит суперечить поточному стану даних (409).</summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}

/// <summary>Дані коректні, але порушено правило предметної області (422).</summary>
public class BusinessRuleException : Exception
{
    public BusinessRuleException(string message) : base(message) { }
}
