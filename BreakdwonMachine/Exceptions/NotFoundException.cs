namespace BreakdwonMachine.Exceptions;

public sealed class NotFoundException(string message) : Exception(message);