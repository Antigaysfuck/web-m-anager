namespace WarehouseManager.Core.Exceptions;

/// <summary>Операция противоречит текущему состоянию данных (HTTP 409).</summary>
public class ConflictException(string message) : Exception(message);
