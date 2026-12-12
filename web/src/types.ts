export type RunStatus =
  | "Pending"
  | "Running"
  | "Completed"
  | "Failed"
  | "Stopped";

export interface Agent {
  id: string;
  name: string;
  model: string;
  maxSteps: number;
  maxTokens: number;
  toolNames: string[];
}

export interface RunSummary {
  id: string;
  goal: string;
  status: RunStatus;
  createdAt: string;
  costUsd: number;
  workerId: string | null;
  attempts: number;
  steps: number;
}

export interface ToolCall {
  toolName: string;
  inputJson: string;
  outputText: string | null;
  isError: boolean;
  durationMs: number;
}

export interface RunStep {
  number: number;
  assistantText: string | null;
  stopReason: string | null;
  inputTokens: number;
  outputTokens: number;
  durationMs: number;
  toolCalls: ToolCall[];
}

export interface RunDetail {
  id: string;
  goal: string;
  status: RunStatus;
  createdAt: string;
  startedAt: string | null;
  completedAt: string | null;
  workerId: string | null;
  attempts: number;
  inputTokens: number;
  outputTokens: number;
  costUsd: number;
  error: string | null;
  steps: RunStep[];
}
