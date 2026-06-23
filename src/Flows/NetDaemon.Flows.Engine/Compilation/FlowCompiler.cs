using System.Reactive.Disposables;
using System.Reactive.Subjects;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NetDaemon.Flows.Abstractions;
using NetDaemon.Flows.Engine.Diagnostics;
using NetDaemon.Flows.Engine.Internal;
using NetDaemon.Flows.Engine.Model;
using NetDaemon.Flows.Engine.Nodes;

namespace NetDaemon.Flows.Engine.Compilation;

/// <summary>
/// Default reactive <see cref="IFlowCompiler"/>. Each node input port becomes a relay
/// <see cref="Subject{T}"/>; each node's output observables are subscribed once (which both pumps the
/// node's pipeline and routes emitted messages to every wired downstream input). Using relays to
/// connect ports decouples build order from graph topology.
/// </summary>
public sealed class FlowCompiler : IFlowCompiler
{
    private readonly INodeRegistry _registry;
    private readonly ILogger<FlowCompiler> _logger;
    private readonly IFlowDiagnostics? _diagnostics;
    private readonly ISubflowResolver? _subflowResolver;

    /// <summary>Creates the compiler.</summary>
    /// <param name="registry">The node registry used to resolve node types and ports.</param>
    /// <param name="logger">A logger.</param>
    /// <param name="diagnostics">Optional diagnostics bus for per-node message tracing.</param>
    /// <param name="subflowResolver">Optional resolver used to expand sub-flow instances before compiling.</param>
    public FlowCompiler(
        INodeRegistry registry,
        ILogger<FlowCompiler> logger,
        IFlowDiagnostics? diagnostics = null,
        ISubflowResolver? subflowResolver = null)
    {
        _registry = registry;
        _logger = logger;
        _diagnostics = diagnostics;
        _subflowResolver = subflowResolver;
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Validate(FlowDefinition flow)
    {
        ArgumentNullException.ThrowIfNull(flow);
        var errors = new List<string>();

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in flow.Nodes)
        {
            if (string.IsNullOrWhiteSpace(node.Id))
            {
                errors.Add("A node has an empty id");
                continue;
            }

            if (!ids.Add(node.Id))
                errors.Add($"Duplicate node id '{node.Id}'");

            if (_registry.GetDescriptor(node.Type) is null)
                errors.Add($"Unknown node type '{node.Type}' on node '{node.Id}'");
        }

        var byId = flow.Nodes.Where(n => !string.IsNullOrWhiteSpace(n.Id))
            .GroupBy(n => n.Id, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

        foreach (var wire in flow.Wires)
        {
            ValidateWireEndpoint(byId, wire.FromNode, wire.FromPort, isOutput: true, errors);
            ValidateWireEndpoint(byId, wire.ToNode, wire.ToPort, isOutput: false, errors);
        }

        return errors;
    }

    private void ValidateWireEndpoint(
        IReadOnlyDictionary<string, NodeInstance> byId,
        string nodeId,
        string portId,
        bool isOutput,
        List<string> errors)
    {
        if (!byId.TryGetValue(nodeId, out var node))
        {
            errors.Add($"Wire references unknown node '{nodeId}'");
            return;
        }

        var descriptor = _registry.GetDescriptor(node.Type);
        if (descriptor is null) return; // already reported as unknown type

        var ports = isOutput ? descriptor.Outputs : descriptor.Inputs;
        if (ports.All(p => p.Id != portId))
            errors.Add($"Wire references unknown {(isOutput ? "output" : "input")} port '{portId}' on node '{nodeId}'");
    }

    /// <inheritdoc />
    public IDisposable Compile(
        FlowDefinition flow,
        IServiceProvider serviceProvider,
        Action<string, NodeStatus>? statusCallback = null)
    {
        ArgumentNullException.ThrowIfNull(flow);
        ArgumentNullException.ThrowIfNull(serviceProvider);

        if (SubflowExpander.HasSubflows(flow))
        {
            if (_subflowResolver is null)
                throw new FlowValidationException(["Flow contains sub-flows but no sub-flow resolver is configured"]);
            flow = SubflowExpander.Expand(flow, _subflowResolver);
        }

        var errors = Validate(flow);
        if (errors.Count > 0) throw new FlowValidationException(errors);

        var disposables = new CompositeDisposable();
        var loggerFactory = serviceProvider.GetService<ILoggerFactory>();

        var nodeInputs = new Dictionary<string, Dictionary<string, Subject<FlowMessage>>>(StringComparer.Ordinal);
        var nodeOutputs = new Dictionary<string, Dictionary<string, IObservable<FlowMessage>>>(StringComparer.Ordinal);
        var sourceNodeIds = new HashSet<string>(StringComparer.Ordinal);

        // 1. Instantiate and build every enabled node (lazy: no subscriptions yet).
        foreach (var node in flow.Nodes.Where(n => n.Enabled))
        {
            var type = _registry.ResolveNodeType(node.Type)!;
            var descriptor = _registry.GetDescriptor(node.Type)!;
            var instance = ActivatorUtilities.CreateInstance(serviceProvider, type);

            var inputs = new Dictionary<string, Subject<FlowMessage>>(StringComparer.Ordinal);
            foreach (var port in descriptor.Inputs)
            {
                var subject = new Subject<FlowMessage>();
                inputs[port.Id] = subject;
                disposables.Add(subject);
            }
            nodeInputs[node.Id] = inputs;

            var nodeLogger = loggerFactory?.CreateLogger($"Flow.{flow.Id}.{node.Type}.{node.Id}")
                             ?? (ILogger)NullLogger.Instance;
            var ctx = new NodeBuildContext(serviceProvider, nodeLogger, flow.Id, node.Id, node.Config, statusCallback);

            IReadOnlyList<IObservable<FlowMessage>> outputs;
            if (instance is IFlowSourceNode source)
            {
                sourceNodeIds.Add(node.Id);
                outputs = source.Produce(ctx);
            }
            else if (instance is IFlowNode processing)
            {
                var inputObservables = descriptor.Inputs
                    .Select(p => (IObservable<FlowMessage>)inputs[p.Id]).ToList();
                outputs = processing.Build(ctx, inputObservables);
            }
            else
            {
                throw new FlowValidationException(
                    [$"Node type '{node.Type}' must implement {nameof(IFlowNode)} or {nameof(IFlowSourceNode)}"]);
            }

            if (outputs.Count != descriptor.Outputs.Count)
                throw new FlowValidationException(
                    [$"Node '{node.Id}' ({node.Type}) returned {outputs.Count} output streams but declares {descriptor.Outputs.Count} output ports"]);

            var outputMap = new Dictionary<string, IObservable<FlowMessage>>(StringComparer.Ordinal);
            for (var i = 0; i < descriptor.Outputs.Count; i++)
                outputMap[descriptor.Outputs[i].Id] = outputs[i];
            nodeOutputs[node.Id] = outputMap;

            if (instance is IDisposable disposable)
                disposables.Add(disposable);
        }

        // 2. Build routing table: output port -> downstream input relays.
        var routes = new Dictionary<(string Node, string Port), List<Subject<FlowMessage>>>();
        foreach (var wire in flow.Wires)
        {
            if (!nodeOutputs.ContainsKey(wire.FromNode)) continue;        // disabled / missing source
            if (!nodeInputs.TryGetValue(wire.ToNode, out var toInputs)) continue;
            if (!toInputs.TryGetValue(wire.ToPort, out var targetSubject)) continue;

            var key = (wire.FromNode, wire.FromPort);
            if (!routes.TryGetValue(key, out var list))
            {
                list = [];
                routes[key] = list;
            }
            list.Add(targetSubject);
        }

        // 3. Subscribe every output once. Subscribe processing nodes before sources so downstream
        //    chains are live before a source that emits on subscribe fires.
        SubscribeOutputs(nodeOutputs.Where(n => !sourceNodeIds.Contains(n.Key)), routes, flow, disposables);
        SubscribeOutputs(nodeOutputs.Where(n => sourceNodeIds.Contains(n.Key)), routes, flow, disposables);

        _logger.LogInformation("Compiled flow {FlowId} ({NodeCount} nodes, {WireCount} wires)",
            flow.Id, flow.Nodes.Count, flow.Wires.Count);

        return disposables;
    }

    private void SubscribeOutputs(
        IEnumerable<KeyValuePair<string, Dictionary<string, IObservable<FlowMessage>>>> nodes,
        IReadOnlyDictionary<(string Node, string Port), List<Subject<FlowMessage>>> routes,
        FlowDefinition flow,
        CompositeDisposable disposables)
    {
        foreach (var (nodeId, outputs) in nodes)
        {
            foreach (var (portId, observable) in outputs)
            {
                var targets = routes.GetValueOrDefault((nodeId, portId)) ?? [];
                var subscription = observable.Subscribe(
                    onNext: message =>
                    {
                        if (_diagnostics is not null && _diagnostics.IsTraced(flow.Id, nodeId))
                            _diagnostics.PublishTrace(new NodeTrace(
                                flow.Id, nodeId, portId, message.Payload?.ToString(), message.Topic));

                        foreach (var target in targets)
                            target.OnNext(message);
                    },
                    onError: ex => _logger.LogError(ex,
                        "Unhandled error in flow {FlowId} node {NodeId} port {PortId}", flow.Id, nodeId, portId));
                disposables.Add(subscription);
            }
        }
    }
}
