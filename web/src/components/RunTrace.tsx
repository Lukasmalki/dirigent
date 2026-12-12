import { cost, duration, STATUS_TEXT, tokens } from "../format";
import type { RunDetail } from "../types";

interface Props {
  run: RunDetail;
}

export function RunTrace({ run }: Props) {
  // Alla staplar mäts mot det längsta steget, så bredden betyder verklig tid
  const slowest = Math.max(
    1,
    ...run.steps.map(
      (s) =>
        s.durationMs + s.toolCalls.reduce((sum, t) => sum + t.durationMs, 0),
    ),
  );

  const answer = [...run.steps]
    .reverse()
    .find((s) => s.assistantText)?.assistantText;

  return (
    <article className="trace">
      <header className="trace-head">
        <h2>{run.goal}</h2>

        <dl className="facts">
          <div>
            <dt>Status</dt>
            <dd>
              <span
                className={`dot ${run.status.toLowerCase()}`}
                aria-hidden="true"
              />
              {STATUS_TEXT[run.status] ?? run.status}
            </dd>
          </div>
          <div>
            <dt>Steg</dt>
            <dd className="num">{run.steps.length}</dd>
          </div>
          <div>
            <dt>Tokens in</dt>
            <dd className="num">{tokens(run.inputTokens)}</dd>
          </div>
          <div>
            <dt>Tokens ut</dt>
            <dd className="num">{tokens(run.outputTokens)}</dd>
          </div>
          <div>
            <dt>Kostnad</dt>
            <dd className="num">{cost(run.costUsd)}</dd>
          </div>
          <div>
            <dt>Försök</dt>
            <dd className="num">{run.attempts}</dd>
          </div>
        </dl>

        {run.error && <p className="error">{run.error}</p>}
      </header>

      <ol className="steps">
        {run.steps.map((step) => {
          const toolMs = step.toolCalls.reduce(
            (sum, t) => sum + t.durationMs,
            0,
          );

          return (
            <li key={step.number} className="step">
              <div className="step-bar">
                <span className="step-no num">{step.number}</span>

                <span
                  className="bar"
                  title={`Modell ${duration(step.durationMs)}, verktyg ${duration(toolMs)}`}
                >
                  <span
                    className="bar-model"
                    style={{ width: `${(step.durationMs / slowest) * 100}%` }}
                  />
                  <span
                    className="bar-tool"
                    style={{ width: `${(toolMs / slowest) * 100}%` }}
                  />
                </span>

                <span className="step-time num">
                  {duration(step.durationMs + toolMs)}
                </span>
              </div>

              {step.toolCalls.length > 0 && (
                <ul className="calls">
                  {step.toolCalls.map((call, i) => (
                    <li
                      key={i}
                      className={call.isError ? "call failed" : "call"}
                    >
                      <details>
                        <summary>
                          <code>{call.toolName}</code>
                          <span className="call-args">{call.inputJson}</span>
                          <span className="call-time num">
                            {duration(call.durationMs)}
                          </span>
                        </summary>
                        <pre>{call.outputText ?? "(inget svar)"}</pre>
                      </details>
                    </li>
                  ))}
                </ul>
              )}

              {step.stopReason && step.stopReason !== "tool_use" && (
                <p className="stop">Avslutades med {step.stopReason}</p>
              )}
            </li>
          );
        })}
      </ol>

      {answer && (
        <section className="answer">
          <h3>Svar</h3>
          <p>{answer}</p>
        </section>
      )}
    </article>
  );
}
