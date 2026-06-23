import type {
  CatalogEntity,
  DeployResult,
  FlowDefinition,
  FlowSummary,
  NodeDescriptor,
} from "./types";

// Relative URLs resolve against <base href>, so the same build works behind an ingress path prefix.
const base = "api/";

async function http<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(base + path, {
    headers: { "Content-Type": "application/json" },
    ...init,
  });
  if (!response.ok && response.status !== 400) {
    throw new Error(`${init?.method ?? "GET"} ${path} failed: ${response.status}`);
  }
  const text = await response.text();
  return (text ? JSON.parse(text) : undefined) as T;
}

export const api = {
  listFlows: () => http<FlowSummary[]>("flows"),
  getFlow: (id: string) => http<FlowDefinition>(`flows/${encodeURIComponent(id)}`),
  saveFlow: (flow: FlowDefinition) =>
    http<FlowSummary>(`flows/${encodeURIComponent(flow.id)}`, {
      method: "PUT",
      body: JSON.stringify(flow),
    }),
  deleteFlow: (id: string) =>
    http<void>(`flows/${encodeURIComponent(id)}`, { method: "DELETE" }),
  deployFlow: (id: string) =>
    http<DeployResult>(`flows/${encodeURIComponent(id)}/deploy`, { method: "POST" }),
  deployAll: () => http<DeployResult>("deploy", { method: "POST" }),
  manifest: () => http<NodeDescriptor[]>("nodes/manifest"),
  entities: () => http<CatalogEntity[]>("catalog/entities"),
};
