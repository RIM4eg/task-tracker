import { defineConfig } from 'orval';

export default defineConfig({
  tracker: {
    input: process.env.TASK_TRACKER_OPENAPI ?? './openapi.json',
    output: {
      target: 'src/api/generated/tracker.ts',
      schemas: 'src/api/generated/models',
      client: 'react-query',
      httpClient: 'fetch',
      clean: true,
      override: {
        fetch: { includeHttpResponseReturnType: false },
        mutator: { path: 'src/api/request.ts', name: 'request' },
      },
    },
  },
});
