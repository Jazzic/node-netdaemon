// Mirrors the backend node manifest and flow definition DTOs.

export type NodeControl =
  | "text"
  | "textArea"
  | "number"
  | "toggle"
  | "select"
  | "entityPicker"
  | "servicePicker"
  | "codeEditor";

export interface ConfigFieldDescriptor {
  key: string;
  label: string;
  control: NodeControl;
  required: boolean;
  description?: string | null;
  options?: string[] | null;
}

export interface PortDescriptor {
  id: string;
  label?: string | null;
}

export interface NodeDescriptor {
  type: string;
  category: string;
  displayName: string;
  color: string;
  icon?: string | null;
  description?: string | null;
  isSource: boolean;
  inputs: PortDescriptor[];
  outputs: PortDescriptor[];
  config: ConfigFieldDescriptor[];
}

export interface NodePosition {
  x: number;
  y: number;
}

export interface NodeInstance {
  id: string;
  type: string;
  name?: string | null;
  enabled: boolean;
  config?: Record<string, unknown> | null;
  position?: NodePosition | null;
}

export interface Wire {
  fromNode: string;
  fromPort: string;
  toNode: string;
  toPort: string;
}

export interface FlowDefinition {
  id: string;
  name: string;
  enabled: boolean;
  schemaVersion: number;
  flowVersion: number;
  nodes: NodeInstance[];
  wires: Wire[];
}

export interface FlowSummary {
  id: string;
  name: string;
  enabled: boolean;
}

export interface DeployResult {
  success: boolean;
  errors: string[];
}

export interface CatalogEntity {
  entityId: string;
  state?: string | null;
  area?: string | null;
}
