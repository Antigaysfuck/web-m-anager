namespace WarehouseManager.Core.Exceptions;

/// <summary>Запрошенный ресурс не найден (HTTP 404).</summary>
public class NotFoundException(string message) : Exception(message);
