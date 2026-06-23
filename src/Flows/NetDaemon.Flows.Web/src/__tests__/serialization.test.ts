import { describe, expect, it } from "vitest";
import { flowToGraph, graphToFlow } from "../serialization";
import type { FlowDefinition } from "../types";

const sample: FlowDefinition = {
  id: "f",
  name: "Sample",
  enabled: true,
  schemaVersion: 1,
  flowVersion: 1,
  nodes: [
    { id: "t", type: "ha.state-trigger", enabled: true, config: { entityId: "light.x" }, position: { x: 10, y: 20 } },
    { id: "a", type: "ha.call-service", enabled: true, config: { domain: "light" }, position: { x: 200, y: 40 } },
  ],
  wires: [{ fromNode: "t", fromPort: "out", toNode: "a", toPort: "in" }],
};

describe("serialization", () => {
  it("maps a flow to graph nodes and edges", () => {
    const { nodes, edges } = flowToGraph(sample);

    expect(nodes.map((n) => n.id)).toEqual(["t", "a"]);
    expect(nodes[0].position).toEqual({ x: 10, y: 20 });
    expect(nodes[0].data.nodeType).toBe("ha.state-trigger");
    expect(edges).toHaveLength(1);
    expect(edges[0]).toMatchObject({ source: "t", target: "a", sourceHandle: "out", targetHandle: "in" });
  });

  it("round-trips graph back to a flow definition", () => {
    const { nodes, edges } = flowToGraph(sample);
    const back = graphToFlow(sample, nodes, edges);

    expect(back.nodes.map((n) => n.id)).toEqual(["t", "a"]);
    expect(back.nodes.map((n) => n.type)).toEqual(["ha.state-trigger", "ha.call-service"]);
    expect(back.nodes[0].position).toEqual({ x: 10, y: 20 });
    expect(back.nodes[0].config).toEqual({ entityId: "light.x" });
    expect(back.wires).toEqual(sample.wires);
  });

  it("preserves metadata fields like name and version", () => {
    const { nodes, edges } = flowToGraph(sample);
    const back = graphToFlow(sample, nodes, edges);

    expect(back.id).toBe("f");
    expect(back.name).toBe("Sample");
    expect(back.flowVersion).toBe(1);
  });
});
