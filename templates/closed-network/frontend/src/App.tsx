import { useEffect, useState } from 'react';
import './App.css';

type Report = {
  status: string;
  checks: { name: string; status: string }[];
};

export default function App() {
  const [report, setReport] = useState<Report>();
  const [unavailable, setUnavailable] = useState(false);

  useEffect(() => {
    const controller = new AbortController();
    async function loadStatus() {
      try {
        const response = await fetch('/api/status', { signal: controller.signal });
        // ASP.NET Core returns this same JSON report with HTTP 503 on an unhealthy dependency.
        if (!response.ok && response.status !== 503) {
          throw new Error('Status request failed');
        }
        setReport(await response.json() as Report);
      } catch {
        if (!controller.signal.aborted) {
          setUnavailable(true);
        }
      }
    }

    void loadStatus();
    return () => controller.abort();
  }, []);

  return (
    <main>
      <h1>Service status</h1>
      <p role="status">{report?.status ?? (unavailable ? 'Status unavailable' : 'Checking services…')}</p>
      {report && (
        <dl>
          {report.checks.map(check => (
            <div key={check.name}>
              <dt>{check.name}</dt>
              <dd>{check.status}</dd>
            </div>
          ))}
        </dl>
      )}
    </main>
  );
}
