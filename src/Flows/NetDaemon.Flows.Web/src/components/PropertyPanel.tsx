import type { CatalogEntity, ConfigFieldDescriptor, NodeDescriptor } from "../types";

export interface PropertyPanelProps {
  descriptor: NodeDescriptor;
  config: Record<string, unknown>;
  entities?: CatalogEntity[];
  onChange: (key: string, value: unknown) => void;
}

/**
 * Renders a node's configuration form generically from the manifest's config-field metadata, so
 * built-in and third-party nodes need no bespoke editor UI.
 */
export function PropertyPanel({ descriptor, config, entities, onChange }: PropertyPanelProps) {
  return (
    <div className="property-panel">
      <h3>{descriptor.displayName}</h3>
      {descriptor.config.length === 0 && <p>No configuration.</p>}
      {descriptor.config.map((field) => (
        <div className="field" key={field.key}>
          <label htmlFor={`field-${field.key}`}>
            {field.label}
            {field.required ? " *" : ""}
          </label>
          <Control
            field={field}
            value={config[field.key]}
            entities={entities}
            onChange={(value) => onChange(field.key, value)}
          />
          {field.description ? <small>{field.description}</small> : null}
        </div>
      ))}
    </div>
  );
}

interface ControlProps {
  field: ConfigFieldDescriptor;
  value: unknown;
  entities?: CatalogEntity[];
  onChange: (value: unknown) => void;
}

function Control({ field, value, entities, onChange }: ControlProps) {
  const id = `field-${field.key}`;
  const str = value == null ? "" : String(value);

  switch (field.control) {
    case "number":
      return (
        <input
          id={id}
          type="number"
          value={str}
          onChange={(e) => onChange(e.target.value === "" ? null : Number(e.target.value))}
        />
      );
    case "toggle":
      return (
        <input
          id={id}
          type="checkbox"
          checked={Boolean(value)}
          onChange={(e) => onChange(e.target.checked)}
        />
      );
    case "select":
      return (
        <select id={id} value={str} onChange={(e) => onChange(e.target.value)}>
          <option value="">(none)</option>
          {(field.options ?? []).map((opt) => (
            <option key={opt} value={opt}>
              {opt}
            </option>
          ))}
        </select>
      );
    case "entityPicker":
      return (
        <select id={id} value={str} onChange={(e) => onChange(e.target.value)}>
          <option value="">(select entity)</option>
          {(entities ?? []).map((entity) => (
            <option key={entity.entityId} value={entity.entityId}>
              {entity.entityId}
            </option>
          ))}
        </select>
      );
    case "textArea":
    case "codeEditor":
      return (
        <textarea id={id} value={str} rows={field.control === "codeEditor" ? 8 : 3}
          onChange={(e) => onChange(e.target.value)} />
      );
    case "text":
    case "servicePicker":
    default:
      return <input id={id} type="text" value={str} onChange={(e) => onChange(e.target.value)} />;
  }
}
