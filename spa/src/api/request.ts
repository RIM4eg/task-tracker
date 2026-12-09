import type { ProblemDetails } from './generated/models';

/**
 * Fetch wrapper used by the generated client. Resolves with the parsed JSON body (or `undefined` for empty
 * responses such as 204) and rejects with the API's problem details so mutation and query errors are typed.
 */
export async function request<T>(url: string, options: RequestInit): Promise<T> {
  const response = await fetch(url, options);
  const isJson = response.headers.get('content-type')?.includes('json') ?? false;
  const body: unknown = isJson ? await response.json() : undefined;

  if (!response.ok) {
    const problem: ProblemDetails = isJson
      ? (body as ProblemDetails)
      : { status: response.status, title: response.statusText || `Request failed (HTTP ${response.status})` };
    throw problem;
  }

  return body as T;
}
