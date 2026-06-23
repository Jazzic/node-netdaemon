namespace NetDaemon.Flows.Engine.Compilation;

/// <summary>
/// Thrown when a <see cref="Model.FlowDefinition"/> fails validation during compilation.
/// </summary>
public sealed class FlowValidationException : Exception
{
    /// <summary>Creates the exception.</summary>
    public FlowValidationException()
        : this(Array.Empty<string>())
    {
    }

    /// <summary>Creates the exception with a message.</summary>
    /// <param name="message">The error message.</param>
    public FlowValidationException(string message)
        : base(message)
    {
        Errors = [message];
    }

    /// <summary>Creates the exception with a message and inner exception.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The inner exception.</param>
    public FlowValidationException(string message, Exception innerException)
        : base(message, innerException)
    {
        Errors = [message];
    }

    /// <summary>Creates the exception with the supplied validation errors.</summary>
    /// <param name="errors">The validation error messages.</param>
    public FlowValidationException(IReadOnlyList<string> errors)
        : base("Flow validation failed: " + string.Join("; ", errors ?? []))
    {
        Errors = errors ?? [];
    }

    /// <summary>The validation error messages.</summary>
    public IReadOnlyList<string> Errors { get; } = [];
}
