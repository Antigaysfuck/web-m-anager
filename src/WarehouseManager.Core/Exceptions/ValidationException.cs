namespace WarehouseManager.Core.Exceptions;

/// <summary>Нарушены бизнес-правила входных данных (HTTP 400).</summary>
public class ValidationException(string message) : Exception(message);
