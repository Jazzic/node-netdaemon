# NetDaemon Flows — Web editor

React + React Flow editor for the NetDaemon Flows low-code engine.

## Development

```bash
npm install
npm run dev      # Vite dev server (proxies /api and /hubs to http://localhost:5000)
npm run test     # Vitest unit tests
npm run build    # type-check + produce dist/ (served by NetDaemon.Flows.Server as wwwroot)
```

The editor talks to the backend over relative URLs (`api/...`, `hubs/...`) resolved against
`<base href>`, so the same build works behind a Home Assistant ingress path prefix.

- `src/api.ts` — REST client
- `src/serialization.ts` — React Flow graph ⇄ `FlowDefinition`
- `src/components/PropertyPanel.tsx` — manifest-driven property panel
- `src/components/FlowEditor.tsx` — the canvas
