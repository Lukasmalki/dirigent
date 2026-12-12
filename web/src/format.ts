/** Växelkurs för att visa kostnad i kronor. Grov, men begriplig. */
const USD_TO_SEK = 10;

export function duration(ms: number): string {
  if (ms < 1000) return `${ms} ms`;
  return `${(ms / 1000).toLocaleString("sv-SE", { maximumFractionDigits: 1 })} s`;
}

export function cost(usd: number): string {
  const ore = usd * USD_TO_SEK * 100;
  if (ore < 100)
    return `${ore.toLocaleString("sv-SE", { maximumFractionDigits: 1 })} öre`;
  return `${(ore / 100).toLocaleString("sv-SE", { maximumFractionDigits: 2 })} kr`;
}

export function tokens(count: number): string {
  return count.toLocaleString("sv-SE");
}

export function clock(iso: string | null): string {
  if (!iso) return "–";
  return new Date(iso).toLocaleString("sv-SE", {
    day: "numeric",
    month: "short",
    hour: "2-digit",
    minute: "2-digit",
  });
}

export const STATUS_TEXT: Record<string, string> = {
  Pending: "Väntar i kö",
  Running: "Kör",
  Completed: "Klar",
  Failed: "Misslyckades",
  Stopped: "Stoppad",
};
