import { useCallback, useEffect, useState } from "react";
import { api } from "./api";
import { RunList } from "./components/RunList";
import { RunTrace } from "./components/RunTrace";
import { StartRun } from "./components/StartRun";
import type { Agent, RunDetail, RunSummary } from "./types";
import "./styles.css";

export default function App() {
  const [agents, setAgents] = useState<Agent[]>([]);
  const [runs, setRuns] = useState<RunSummary[]>([]);
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [detail, setDetail] = useState<RunDetail | null>(null);
  const [error, setError] = useState<string | null>(null);

  // Försök igen tills agenterna kommit in. Startar du webben före API:t
  // är första anropet dömt, och då ska listan inte förbli tom för alltid.
  useEffect(() => {
    if (agents.length > 0) return;

    let cancelled = false;

    const attempt = () =>
      api
        .agents()
        .then((list) => {
          if (!cancelled) setAgents(list);
        })
        .catch(() => {
          /* nästa försök om tre sekunder */
        });

    attempt();
    const timer = setInterval(attempt, 3000);

    return () => {
      cancelled = true;
      clearInterval(timer);
    };
  }, [agents.length]);

  const loadRuns = useCallback(async () => {
    try {
      setRuns(await api.runs());
      setError(null);
    } catch {
      setError("Når inte API:et. Kör det på localhost:5161?");
    }
  }, []);

  useEffect(() => {
    loadRuns();
    const timer = setInterval(loadRuns, 3000);
    return () => clearInterval(timer);
  }, [loadRuns]);

  // Den valda körningen uppdateras oftare, men bara medan den rör på sig
  useEffect(() => {
    if (!selectedId) {
      setDetail(null);
      return;
    }

    let cancelled = false;

    async function poll() {
      try {
        const run = await api.run(selectedId!);
        if (!cancelled) setDetail(run);
        return run.status === "Pending" || run.status === "Running";
      } catch {
        return false;
      }
    }

    poll();
    const timer = setInterval(async () => {
      const stillMoving = await poll();
      if (!stillMoving) clearInterval(timer);
    }, 2000);

    return () => {
      cancelled = true;
      clearInterval(timer);
    };
  }, [selectedId]);

  async function startRun(agentId: string, goal: string) {
    const started = await api.startRun(agentId, goal);
    await loadRuns();
    setSelectedId(started.id);
  }

  return (
    <div className="app">
      <header className="top">
        <h1>Dirigent</h1>
        <StartRun agents={agents} onStart={startRun} />
      </header>

      {error && <p className="banner">{error}</p>}

      <div className="split">
        <nav className="rail" aria-label="Körningar">
          <RunList
            runs={runs}
            selectedId={selectedId}
            onSelect={setSelectedId}
          />
        </nav>

        <main className="panel">
          {detail ? (
            <RunTrace run={detail} />
          ) : (
            <p className="empty">
              Välj en körning till vänster för att se vad agenten gjorde.
            </p>
          )}
        </main>
      </div>
    </div>
  );
}
