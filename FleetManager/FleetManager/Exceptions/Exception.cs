namespace FleetManager.Exceptions;

public class BusinessRuleException(string message) : Exception(message);

public class NotFoundException(string message) : Exception(message);