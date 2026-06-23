import { useCallback, useEffect, useMemo, useState } from "react";
import {
  addEdge,
  Background,
  Controls,
  ReactFlow,
  useEdgesState,
  useNodesState,
  type Connection,
  type Edge,
  type Node,
} from "@xyflow/react";
import "@xyflow/react/dist/style.css";
import { api } from "../api";
import { flowToGraph, graphToFlow, type GraphEdge, type GraphNode } from "../serialization";
import type { CatalogEntity, FlowDefinition, NodeDescriptor } from "../types";
import { FlowNodeView, type FlowNodeViewData } from "./FlowNodeView";
import { PropertyPanel } from "./PropertyPanel";

type AppNode = Node<FlowNodeViewData>;

const nodeTypes = { flowNode: FlowNodeView };

export interface FlowEditorProps {
  flow: FlowDefinition;
  onSaved?: (flow: FlowDefinition) => void;
}

export function FlowEditor({ flow, onSaved }: FlowEditorProps) {
  const [manifest, setManifest] = useState<NodeDescriptor[]>([]);
  const [entities, setEntities] = useState<CatalogEntity[]>([]);
  const [nodes, setNodes, onNodesChange] = useNodesState<AppNode>([]);
  const [edges, setEdges, onEdgesChange] = useEdgesState<Edge>([]);
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [status, setStatus] = useState<string>("");

  const descriptorsByType = useMemo(
    () => new Map(manifest.map((d) => [d.type, d] as const)),
    [manifest],
  );

  useEffect(() => {
    void Promise.all([api.manifest(), api.entities()]).then(([m, e]) => {
      setManifest(m);
      setEntities(e);
    });
  }, []);

  useEffect(() => {
    const graph = flowToGraph(flow);
    setNodes(
      graph.nodes.map((n) => ({
        ...n,
        data: { ...n.data, descriptor: descriptorsByType.get(n.data.nodeType) },
      })) as AppNode[],
    );
    setEdges(graph.edges as Edge[]);
  }, [flow, descriptorsByType, setNodes, setEdges]);

  const onConnect = useCallback(
    (connection: Connection) => setEdges((eds) => addEdge(connection, eds)),
    [setEdges],
  );

  const addNode = useCallback(
    (descriptor: NodeDescriptor) => {
      const id = `${descriptor.type}-${Date.now().toString(36)}`;
      const newNode: AppNode = {
        id,
        type: "flowNode",
        position: { x: 80 + Math.random() * 240, y: 80 + Math.random() * 240 },
        data: { nodeType: descriptor.type, config: {}, enabled: true, descriptor },
      };
      setNodes((nds) => [...nds, newNode]);
    },
    [setNodes],
  );

  const updateConfig = useCallback(
    (key: string, value: unknown) => {
      if (!selectedId) return;
      setNodes((nds) =>
        nds.map((n) =>
          n.id === selectedId
            ? { ...n, data: { ...n.data, config: { ...n.data.config, [key]: value } } }
            : n,
        ),
      );
    },
    [selectedId, setNodes],
  );

  const currentFlow = useCallback((): FlowDefinition => {
    const graphNodes: GraphNode[] = nodes.map((n) => ({
      id: n.id,
      type: "flowNode",
      position: n.position,
      data: n.data,
    }));
    const graphEdges: GraphEdge[] = edges.map((e) => ({
      id: e.id,
      source: e.source,
      target: e.target,
      sourceHandle: e.sourceHandle,
      targetHandle: e.targetHandle,
    }));
    return graphToFlow(flow, graphNodes, graphEdges);
  }, [nodes, edges, flow]);

  const save = useCallback(async () => {
    const toSave = currentFlow();
    await api.saveFlow(toSave);
    setStatus("Saved");
    onSaved?.(toSave);
  }, [currentFlow, onSaved]);

  const deploy = useCallback(async () => {
    await api.saveFlow(currentFlow());
    const result = await api.deployFlow(flow.id);
    setStatus(result.success ? "Deployed" : `Deploy failed: ${result.errors.join(", ")}`);
  }, [currentFlow, flow.id]);

  const selected = nodes.find((n) => n.id === selectedId);
  const selectedDescriptor = selected ? descriptorsByType.get(selected.data.nodeType) : undefined;

  return (
    <div className="editor">
      <aside className="palette">
        <h3>Nodes</h3>
        {manifest.map((d) => (
          <button key={d.type} className="palette__item" style={{ borderLeftColor: d.color }}
            onClick={() => addNode(d)}>
            {d.displayName}
          </button>
        ))}
      </aside>

      <div className="canvas">
        <div className="toolbar">
          <strong>{flow.name}</strong>
          <button onClick={() => void save()}>Save</button>
          <button onClick={() => void deploy()}>Deploy</button>
          <span className="status">{status}</span>
        </div>
        <div className="canvas__flow">
          <ReactFlow
            nodes={nodes}
            edges={edges}
            nodeTypes={nodeTypes}
            onNodesChange={onNodesChange}
            onEdgesChange={onEdgesChange}
            onConnect={onConnect}
            onNodeClick={(_, n) => setSelectedId(n.id)}
            onPaneClick={() => setSelectedId(null)}
            fitView
          >
            <Background />
            <Controls />
          </ReactFlow>
        </div>
      </div>

      <aside className="inspector">
        {selected && selectedDescriptor ? (
          <PropertyPanel
            descriptor={selectedDescriptor}
            config={selected.data.config}
            entities={entities}
            onChange={updateConfig}
          />
        ) : (
          <p>Select a node to edit its configuration.</p>
        )}
      </aside>
    </div>
  );
}
