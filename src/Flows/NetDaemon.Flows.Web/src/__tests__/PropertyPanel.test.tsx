import { describe, expect, it, vi } from "vitest";
import { render, screen, fireEvent } from "@testing-library/react";
import { PropertyPanel } from "../components/PropertyPanel";
import type { NodeDescriptor } from "../types";

const descriptor: NodeDescriptor = {
  type: "ha.state-trigger",
  category: "home-assistant",
  displayName: "State Trigger",
  color: "#fff",
  isSource: true,
  inputs: [],
  outputs: [{ id: "out" }],
  config: [
    { key: "entityId", label: "Entity", control: "entityPicker", required: true },
    { key: "toState", label: "To state", control: "select", required: false, options: ["on", "off"] },
    { key: "count", label: "Count", control: "number", required: false },
    { key: "enabledFlag", label: "Enabled", control: "toggle", required: false },
  ],
};

describe("PropertyPanel", () => {
  it("renders a control per config field driven by the manifest", () => {
    render(
      <PropertyPanel
        descriptor={descriptor}
        config={{}}
        entities={[{ entityId: "light.x" }]}
        onChange={() => {}}
      />,
    );

    expect(screen.getByText("State Trigger")).toBeInTheDocument();
    // entity picker renders a select populated from entities
    const entity = screen.getByLabelText(/Entity \*/) as HTMLSelectElement;
    expect(entity.tagName).toBe("SELECT");
    expect(screen.getByRole("option", { name: "light.x" })).toBeInTheDocument();
    // number + toggle render the right input types
    expect((screen.getByLabelText("Count") as HTMLInputElement).type).toBe("number");
    expect((screen.getByLabelText("Enabled") as HTMLInputElement).type).toBe("checkbox");
  });

  it("invokes onChange with coerced values", () => {
    const onChange = vi.fn();
    render(<PropertyPanel descriptor={descriptor} config={{}} onChange={onChange} />);

    fireEvent.change(screen.getByLabelText("Count"), { target: { value: "5" } });
    expect(onChange).toHaveBeenCalledWith("count", 5);

    fireEvent.click(screen.getByLabelText("Enabled"));
    expect(onChange).toHaveBeenCalledWith("enabledFlag", true);

    fireEvent.change(screen.getByLabelText("To state"), { target: { value: "on" } });
    expect(onChange).toHaveBeenCalledWith("toState", "on");
  });

  it("shows a message when there is no configuration", () => {
    render(
      <PropertyPanel
        descriptor={{ ...descriptor, config: [] }}
        config={{}}
        onChange={() => {}}
      />,
    );
    expect(screen.getByText("No configuration.")).toBeInTheDocument();
  });
});
