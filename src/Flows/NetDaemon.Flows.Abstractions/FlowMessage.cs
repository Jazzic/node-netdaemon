namespace NetDaemon.Flows.Abstractions;

/// <summary>
/// The message envelope that flows between nodes, analogous to a Node-RED <c>msg</c> object.
/// Instances are immutable; use <see cref="WithPayload"/> or a <c>with</c> expression to derive
/// a modified copy.
/// </summary>
public sealed record FlowMessage
{
    private static readonly IReadOnlyDictionary<string, object?> EmptyMeta =
        new Dictionary<string, object?>();

    /// <summary>
    /// Creates a new <see cref="FlowMessage"/>.
    /// </summary>
    /// <param name="payload">The message payload.</param>
    /// <param name="topic">An optional topic, used for routing/filtering.</param>
    /// <param name="meta">Optional metadata travelling with the message.</param>
    /// <param name="correlationId">
    /// An optional correlation id used to trace a single message as it fans out through the flow.
    /// When omitted a new id is generated.
    /// </param>
    public FlowMessage(
        object? payload = null,
        string? topic = null,
        IReadOnlyDictionary<string, object?>? meta = null,
        Guid? correlationId = null)
    {
        Payload = payload;
        Topic = topic;
        Meta = meta ?? EmptyMeta;
        CorrelationId = correlationId ?? Guid.NewGuid();
    }

    /// <summary>The message payload. May be any object or <c>null</c>.</summary>
    public object? Payload { get; init; }

    /// <summary>An optional topic, used for routing/filtering.</summary>
    public string? Topic { get; init; }

    /// <summary>Metadata travelling with the message. Never <c>null</c>.</summary>
    public IReadOnlyDictionary<string, object?> Meta { get; init; }

    /// <summary>
    /// A correlation id used to trace a single message as it fans out through the flow.
    /// Preserved across derived copies created with <c>with</c> unless explicitly changed.
    /// </summary>
    public Guid CorrelationId { get; init; }

    /// <summary>
    /// Returns the payload cast to <typeparamref name="T"/>, or <c>default</c> if the payload
    /// is not of that type.
    /// </summary>
    /// <typeparam name="T">The expected payload type.</typeparam>
    public T? PayloadAs<T>() => Payload is T value ? value : default;

    /// <summary>
    /// Returns a copy of this message with the supplied payload, preserving the correlation id.
    /// </summary>
    /// <param name="payload">The new payload.</param>
    public FlowMessage WithPayload(object? payload) => this with { Payload = payload };
}
