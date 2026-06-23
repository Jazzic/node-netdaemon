import { Handle, Position, type NodeProps } from "@xyflow/react";
import type { NodeDescriptor } from "../types";

export interface FlowNodeViewData {
  nodeType: string;
  label?: string;
  config: Record<string, unknown>;
  enabled: boolean;
  descriptor?: NodeDescriptor;
  [key: string]: unknown;
}

/** Custom React Flow node that renders ports (handles) from the node descriptor. */
export function FlowNodeView({ data, selected }: NodeProps) {
  const node = data as FlowNodeViewData;
  const descriptor = node.descriptor;
  const inputs = descriptor?.inputs ?? [];
  const outputs = descriptor?.outputs ?? [];
  const color = descriptor?.color ?? "#a6bbcf";

  return (
    <div
      className="flow-node"
      style={{
        borderColor: selected ? "#1971c2" : "#999",
        background: node.enabled === false ? "#eee" : "#fff",
        opacity: node.enabled === false ? 0.6 : 1,
      }}
    >
      <div className="flow-node__bar" style={{ background: color }} />
      <div className="flow-node__title">{node.label || descriptor?.displayName || node.nodeType}</div>

      {inputs.map((port, i) => (
        <Handle
          key={`in-${port.id}`}
          id={port.id}
          type="target"
          position={Position.Left}
          style={{ top: 28 + i * 16 }}
        />
      ))}
      {outputs.map((port, i) => (
        <Handle
          key={`out-${port.id}`}
          id={port.id}
          type="source"
          position={Position.Right}
          style={{ top: 28 + i * 16 }}
        />
      ))}
    </div>
  );
}
