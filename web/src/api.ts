import type { Agent, RunDetail, RunSummary } from "./types";

const BASE = import.meta.env.VITE_API_URL ?? "http://localhost:5161";

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(`${BASE}${path}`, {
    headers: { "Content-Type": "application/json" },
    ...init,
  });

  if (!response.ok) {
    throw new Error(`${response.status} ${response.statusText} på ${path}`);
  }

  return response.json() as Promise<T>;
}

export const api = {
  agents: () => request<Agent[]>("/api/agents"),
  runs: () => request<RunSummary[]>("/api/runs"),
  run: (id: string) => request<RunDetail>(`/api/runs/${id}`),

  startRun: (agentId: string, goal: string) =>
    request<{ id: string; status: string }>("/api/runs", {
      method: "POST",
      body: JSON.stringify({ agentId, goal }),
    }),
};
