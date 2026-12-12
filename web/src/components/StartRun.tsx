import { useState } from "react";
import type { Agent } from "../types";

interface Props {
  agents: Agent[];
  onStart: (agentId: string, goal: string) => Promise<void>;
}

export function StartRun({ agents, onStart }: Props) {
  const [agentId, setAgentId] = useState("");
  const [goal, setGoal] = useState("");
  const [busy, setBusy] = useState(false);

  const chosen = agentId || agents[0]?.id || "";

  async function submit(event: React.FormEvent) {
    event.preventDefault();
    if (!chosen || !goal.trim() || busy) return;

    setBusy(true);
    try {
      await onStart(chosen, goal.trim());
      setGoal("");
    } finally {
      setBusy(false);
    }
  }

  return (
    <form className="start" onSubmit={submit}>
      <select
        value={chosen}
        onChange={(e) => setAgentId(e.target.value)}
        aria-label="Välj agent"
      >
        {agents.map((agent) => (
          <option key={agent.id} value={agent.id}>
            {agent.name}
          </option>
        ))}
      </select>

      <input
        value={goal}
        onChange={(e) => setGoal(e.target.value)}
        placeholder="Vad ska agenten göra?"
        aria-label="Mål"
      />

      <button type="submit" disabled={busy || !goal.trim()}>
        {busy ? "Startar" : "Starta körning"}
      </button>
    </form>
  );
}
