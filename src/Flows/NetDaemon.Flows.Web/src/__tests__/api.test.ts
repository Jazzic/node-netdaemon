import { beforeEach, describe, expect, it, vi } from "vitest";
import { api } from "../api";
import type { FlowDefinition } from "../types";

function mockFetch(body: unknown) {
  const fetchMock = vi.fn((_url: string, _init?: RequestInit) =>
    Promise.resolve(new Response(JSON.stringify(body), { status: 200 })),
  );
  vi.stubGlobal("fetch", fetchMock);
  return fetchMock;
}

const flow: FlowDefinition = {
  id: "f1",
  name: "Flow",
  enabled: true,
  schemaVersion: 1,
  flowVersion: 1,
  nodes: [],
  wires: [],
};

describe("api", () => {
  beforeEach(() => vi.unstubAllGlobals());

  it("saveFlow issues a PUT to the flow url with the flow body", async () => {
    const fetchMock = mockFetch({ id: "f1", name: "Flow", enabled: true });

    await api.saveFlow(flow);

    expect(fetchMock).toHaveBeenCalledOnce();
    const [url, init] = fetchMock.mock.calls[0];
    expect(url).toBe("api/flows/f1");
    expect(init?.method).toBe("PUT");
    expect(JSON.parse(init?.body as string).id).toBe("f1");
  });

  it("deployFlow issues a POST to the deploy url", async () => {
    const fetchMock = mockFetch({ success: true, errors: [] });

    const result = await api.deployFlow("f1");

    expect(result.success).toBe(true);
    const [url, init] = fetchMock.mock.calls[0];
    expect(url).toBe("api/flows/f1/deploy");
    expect(init?.method).toBe("POST");
  });

  it("listFlows issues a GET to the flows url", async () => {
    const fetchMock = mockFetch([{ id: "f1", name: "Flow", enabled: true }]);

    const flows = await api.listFlows();

    expect(flows).toHaveLength(1);
    expect(fetchMock.mock.calls[0][0]).toBe("api/flows");
  });
});
