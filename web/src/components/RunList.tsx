import { clock, cost, STATUS_TEXT } from "../format";
import type { RunSummary } from "../types";

interface Props {
  runs: RunSummary[];
  selectedId: string | null;
  onSelect: (id: string) => void;
}

export function RunList({ runs, selectedId, onSelect }: Props) {
  if (runs.length === 0) {
    return (
      <p className="empty">
        Inga körningar än. Välj en agent och ge den ett mål.
      </p>
    );
  }

  return (
    <ul className="runs">
      {runs.map((run) => (
        <li key={run.id}>
          <button
            className={run.id === selectedId ? "run selected" : "run"}
            onClick={() => onSelect(run.id)}
            aria-current={run.id === selectedId}
          >
            <span className="run-goal">{run.goal}</span>
            <span className="run-meta">
              <span
                className={`dot ${run.status.toLowerCase()}`}
                aria-hidden="true"
              />
              {STATUS_TEXT[run.status] ?? run.status}
              <span className="sep" aria-hidden="true" />
              {run.steps} steg
              <span className="sep" aria-hidden="true" />
              {cost(run.costUsd)}
            </span>
            <span className="run-time">{clock(run.createdAt)}</span>
          </button>
        </li>
      ))}
    </ul>
  );
}
