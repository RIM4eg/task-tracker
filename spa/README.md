# Task tracker SPA

Use Node.js 22.19 or newer within the 22.x line, and npm. From this directory run:

```sh
npm ci
npm run dev
```

Open the localhost URL printed by Vite. The SPA sends same-origin `/api/` requests and Vite forwards them to the backend on `localhost:5000`. Start the backend using the instructions in the root README. The bootstrap API currently exposes only liveness, so the board reports a loading error until the project endpoints are implemented.

`npm run generate` regenerates the typed client, TanStack Query hooks, and schemas. The default input is `openapi.preview.json`, a provisional API contract. Set `TASK_TRACKER_OPENAPI` to the published backend spec path or URL to regenerate against it, then reconcile any path or schema changes with the SPA.

Run `npm run typecheck` and `npm run build` to verify the SPA. To build and run the Nginx image, use a Docker network where the backend is reachable as `platform:5000`:

```sh
docker build -t task-tracker-spa .
docker run --rm --network <backend-network> -p 127.0.0.1:8080:8080 task-tracker-spa
```
