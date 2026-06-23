namespace NetDaemon.Flows.Server;

/// <summary>A lightweight summary of a flow for list views.</summary>
/// <param name="Id">The flow id.</param>
/// <param name="Name">The flow name.</param>
/// <param name="Enabled">Whether the flow is enabled.</param>
public sealed record FlowSummaryDto(string Id, string Name, bool Enabled);

/// <summary>The result of a deploy request.</summary>
/// <param name="Success">Whether the deploy succeeded.</param>
/// <param name="Errors">Validation errors, if any.</param>
public sealed record DeployResultDto(bool Success, IReadOnlyList<string> Errors);

/// <summary>A Home Assistant entity for the editor's entity picker.</summary>
/// <param name="EntityId">The entity id.</param>
/// <param name="State">The current state, if known.</param>
/// <param name="Area">The area name, if known.</param>
public sealed record CatalogEntityDto(string EntityId, string? State, string? Area);
