namespace AcademicRisk.Application.Common;

/// <summary>Returned to the client as HTTP 404.</summary>
public class NotFoundException(string message) : Exception(message);

/// <summary>Returned to the client as HTTP 400.</summary>
public class InvalidRequestException(string message) : Exception(message);

/// <summary>Returned to the client as HTTP 409.</summary>
public class ConflictException(string message) : Exception(message);

/// <summary>Returned to the client as HTTP 503.</summary>
public class MlServiceException(string message, Exception? inner = null) : Exception(message, inner);
