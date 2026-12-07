namespace EventManagement.Application.Common;

/// <summary>Base class for expected, user-facing errors. Mapped to HTTP status codes by the API.</summary>
public class AppException(string message) : Exception(message);

public class NotFoundException(string message) : AppException(message);

public class ForbiddenException(string message = "You do not have permission to perform this action.") : AppException(message);

public class ConflictException(string message) : AppException(message);

public class BusinessRuleException(string message) : AppException(message);

public class AuthenticationFailedException(string message = "Invalid email or password.") : AppException(message);

public class ConcurrencyConflictException() : AppException("The record was modified by another request. Please try again.");
