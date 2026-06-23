namespace NetDaemon.Flows.Abstractions;

/// <summary>
/// A small status indicator a node can publish to the editor (the colored dot + text shown under a
/// node in Node-RED). Pushed to the editor over the realtime channel.
/// </summary>
/// <param name="Color">A status color, for example <c>"green"</c>, <c>"red"</c>, <c>"yellow"</c>, <c>"blue"</c>, <c>"grey"</c>.</param>
/// <param name="Text">A short status text.</param>
/// <param name="Shape">An optional shape hint, for example <c>"dot"</c> or <c>"ring"</c>.</param>
public sealed record NodeStatus(string Color, string Text, string? Shape = null);
