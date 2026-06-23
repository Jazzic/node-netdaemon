namespace NetDaemon.Flows.Engine.Compilation;

/// <summary>Thrown when an inline function-node C# snippet fails to compile.</summary>
public sealed class FunctionCompilationException : Exception
{
    /// <summary>Creates the exception.</summary>
    public FunctionCompilationException() : this([])
    {
    }

    /// <summary>Creates the exception with a message.</summary>
    /// <param name="message">The error message.</param>
    public FunctionCompilationException(string message) : base(message)
    {
        Diagnostics = [message];
    }

    /// <summary>Creates the exception with a message and inner exception.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The inner exception.</param>
    public FunctionCompilationException(string message, Exception innerException) : base(message, innerException)
    {
        Diagnostics = [message];
    }

    /// <summary>Creates the exception with the supplied compiler diagnostics.</summary>
    /// <param name="diagnostics">The compiler diagnostic messages.</param>
    public FunctionCompilationException(IReadOnlyList<string> diagnostics)
        : base("Function compilation failed: " + string.Join("; ", diagnostics ?? []))
    {
        Diagnostics = diagnostics ?? [];
    }

    /// <summary>The compiler diagnostic messages.</summary>
    public IReadOnlyList<string> Diagnostics { get; } = [];
}
