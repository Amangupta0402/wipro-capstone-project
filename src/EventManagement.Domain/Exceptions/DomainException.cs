namespace EventManagement.Domain.Exceptions;

/// <summary>Thrown when a business invariant of the domain model is violated.</summary>
public class DomainException(string message) : Exception(message);
