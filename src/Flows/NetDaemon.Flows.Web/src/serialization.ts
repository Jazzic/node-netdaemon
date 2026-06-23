import type { FlowDefinition } from "./types";

// A subset of React Flow's Node/Edge shapes — kept local so serialization is unit-testable
// without importing the React Flow runtime.
export interface GraphNodeData {
  nodeType: string;
  config: Record<string, unknown>;
  label?: string;
  enabled: boolean;
  [key: string]: unknown;
}

export interface GraphNode {
  id: string;
  type: string;
  position: { x: number; y: number };
  data: GraphNodeData;
}

export interface GraphEdge {
  id: string;
  source: string;
  target: string;
  sourceHandle?: string | null;
  targetHandle?: string | null;
}

/** Converts a stored flow definition into React Flow nodes and edges. */
export function flowToGraph(flow: FlowDefinition): { nodes: GraphNode[]; edges: GraphEdge[] } {
  const nodes: GraphNode[] = flow.nodes.map((n) => ({
    id: n.id,
    type: "flowNode",
    position: { x: n.position?.x ?? 0, y: n.position?.y ?? 0 },
    data: {
      nodeType: n.type,
      config: (n.config as Record<string, unknown>) ?? {},
      label: n.name ?? undefined,
      enabled: n.enabled,
    },
  }));

  const edges: GraphEdge[] = flow.wires.map((w, i) => ({
    id: `e${i}_${w.fromNode}_${w.fromPort}_${w.toNode}_${w.toPort}`,
    source: w.fromNode,
    target: w.toNode,
    sourceHandle: w.fromPort,
    targetHandle: w.toPort,
  }));

  return { nodes, edges };
}

/** Converts React Flow nodes/edges back into a flow definition, preserving non-graph metadata. */
export function graphToFlow(
  base: FlowDefinition,
  nodes: GraphNode[],
  edges: GraphEdge[],
): FlowDefinition {
  return {
    ...base,
    nodes: nodes.map((n) => ({
      id: n.id,
      type: n.data.nodeType,
      name: n.data.label ?? null,
      enabled: n.data.enabled ?? true,
      config: n.data.config ?? {},
      position: { x: n.position.x, y: n.position.y },
    })),
    wires: edges.map((e) => ({
      fromNode: e.source,
      fromPort: e.sourceHandle ?? "out",
      toNode: e.target,
      toPort: e.targetHandle ?? "in",
    })),
  };
}
