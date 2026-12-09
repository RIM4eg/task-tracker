export async function request<T>(url: string, options: RequestInit): Promise<T> {
  const response = await fetch(url, options);
  if (!response.ok) {
    throw new Error(`Request failed (HTTP ${response.status})`);
  }
  return response.json() as Promise<T>;
}
