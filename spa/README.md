# Task tracker SPA

Use Node.js 22.19 or newer within the 22.x line, and npm. From this directory run:

```sh
npm ci
npm run dev
```

Open <http://localhost:8080>; the dev server always uses port 8080 and fails to start if the port is taken. The SPA sends same-origin `/api/` requests and Vite forwards them to the backend on `localhost:5000`. Start the backend using the instructions in the root README. The SPA covers the endpoints the backend implements: projects (list, create, edit, delete), each project's task board (create, edit, delete, assign, change status), the users in each project (add, remove), and users (list, create, and the projects each one works in).

`npm run generate` regenerates the typed client, TanStack Query hooks, and schemas from `openapi.json`, a copy of the backend's OpenAPI document. After changing the API, refresh the copy from the running backend and regenerate:

```sh
curl -o openapi.json http://localhost:5000/openapi/v1.json
npm run generate
```

Set `TASK_TRACKER_OPENAPI` to another spec path or URL to generate from it instead.

Run `npm run typecheck` and `npm run build` to verify the SPA. The production image builds the SPA and serves it with Nginx, which forwards `/api/` requests to the backend as `platform:5000` and accepts uploads up to the API's 25 MB limit. The root `docker compose up` runs it at <http://localhost:8080>, the same port as the dev server, so only one of them can run at a time.
