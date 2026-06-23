import { useCallback, useEffect, useState } from "react";
import { api } from "./api";
import { FlowEditor } from "./components/FlowEditor";
import type { FlowDefinition, FlowSummary } from "./types";

export function App() {
  const [flows, setFlows] = useState<FlowSummary[]>([]);
  const [current, setCurrent] = useState<FlowDefinition | null>(null);

  const refresh = useCallback(async () => setFlows(await api.listFlows()), []);

  useEffect(() => {
    void refresh();
  }, [refresh]);

  const open = useCallback(async (id: string) => setCurrent(await api.getFlow(id)), []);

  const create = useCallback(async () => {
    const id = `flow-${Date.now().toString(36)}`;
    const flow: FlowDefinition = {
      id,
      name: "New flow",
      enabled: true,
      schemaVersion: 1,
      flowVersion: 1,
      nodes: [],
      wires: [],
    };
    await api.saveFlow(flow);
    await refresh();
    setCurrent(flow);
  }, [refresh]);

  return (
    <div className="app">
      <header className="app__header">
        <h1>NetDaemon Flows</h1>
        <select
          value={current?.id ?? ""}
          onChange={(e) => {
            if (e.target.value) void open(e.target.value);
          }}
        >
          <option value="">— select flow —</option>
          {flows.map((f) => (
            <option key={f.id} value={f.id}>
              {f.name}
            </option>
          ))}
        </select>
        <button onClick={() => void create()}>New flow</button>
      </header>

      {current ? (
        <FlowEditor key={current.id} flow={current} onSaved={() => void refresh()} />
      ) : (
        <p className="app__empty">Create or select a flow to begin.</p>
      )}
    </div>
  );
}
