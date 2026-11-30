namespace BreakdwonMachine.Exceptions;

public sealed class ValidationException(string message) : Exception(message);