import React, { useState } from 'react';

export const SyncAuditPage: React.FC = () => {
  const [tab, setTab] = useState<'sync' | 'audit'>('sync');

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="text-2xl font-bold text-[#16324F]">Synchronization Center &amp; Audit Logs</h1>
        <div className="flex gap-1.5 rounded-lg border border-[#D9E2EC] bg-white p-1">
          <button
            type="button"
            onClick={() => setTab('sync')}
            className={`rounded-md px-3 py-1.5 text-xs font-semibold ${
              tab === 'sync' ? 'bg-[#176B87] text-white' : 'text-[#16324F]'
            }`}
          >
            Outbox &amp; Conflicts
          </button>
          <button
            type="button"
            onClick={() => setTab('audit')}
            className={`rounded-md px-3 py-1.5 text-xs font-semibold ${
              tab === 'audit' ? 'bg-[#176B87] text-white' : 'text-[#16324F]'
            }`}
          >
            Immutable Audit Logs
          </button>
        </div>
      </div>

      {tab === 'sync' ? (
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5 overflow-x-auto">
          <table className="w-full min-w-[600px] text-left text-sm">
            <thead>
              <tr className="border-b border-[#D9E2EC] bg-[#EEF3F8] text-xs font-semibold text-[#16324F]">
                <th className="px-4 py-3">Event</th>
                <th className="px-4 py-3">Entity</th>
                <th className="px-4 py-3">Status</th>
                <th className="px-4 py-3">Retries</th>
                <th className="px-4 py-3">Created</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-[#D9E2EC]">
              <tr>
                <td className="px-4 py-3">SaleCompleted</td>
                <td className="px-4 py-3 font-mono text-xs">INV-004183</td>
                <td className="px-4 py-3 text-[#16845B] font-medium">✓ Accepted</td>
                <td className="px-4 py-3">0</td>
                <td className="px-4 py-3">09:12</td>
              </tr>
              <tr>
                <td className="px-4 py-3">SaleCompleted</td>
                <td className="px-4 py-3 font-mono text-xs">INV-004184</td>
                <td className="px-4 py-3 text-[#B7791F] font-medium">Pending</td>
                <td className="px-4 py-3">0</td>
                <td className="px-4 py-3">09:20</td>
              </tr>
              <tr>
                <td className="px-4 py-3">StockAdjusted</td>
                <td className="px-4 py-3 font-mono text-xs">ADJ-0318</td>
                <td className="px-4 py-3 text-[#B42318] font-medium">Failed: validation</td>
                <td className="px-4 py-3">5</td>
                <td className="px-4 py-3">08:55</td>
              </tr>
            </tbody>
          </table>
        </div>
      ) : (
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5 overflow-x-auto">
          <table className="w-full min-w-[600px] text-left text-sm">
            <thead>
              <tr className="border-b border-[#D9E2EC] bg-[#EEF3F8] text-xs font-semibold text-[#16324F]">
                <th className="px-4 py-3">Time</th>
                <th className="px-4 py-3">User</th>
                <th className="px-4 py-3">Terminal</th>
                <th className="px-4 py-3">Action</th>
                <th className="px-4 py-3">Entity</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-[#D9E2EC]">
              <tr>
                <td className="px-4 py-3">09:05</td>
                <td className="px-4 py-3">abebe.k</td>
                <td className="px-4 py-3">TERM-01</td>
                <td className="px-4 py-3">Discount override</td>
                <td className="px-4 py-3 font-mono text-xs">INV-004180</td>
              </tr>
              <tr>
                <td className="px-4 py-3">09:31</td>
                <td className="px-4 py-3">admin</td>
                <td className="px-4 py-3">TERM-02</td>
                <td className="px-4 py-3">Price change</td>
                <td className="px-4 py-3 font-mono text-xs">SKU-PAR-500</td>
              </tr>
              <tr>
                <td className="px-4 py-3">09:40</td>
                <td className="px-4 py-3">selam.t</td>
                <td className="px-4 py-3">TERM-02</td>
                <td className="px-4 py-3">Stock adjustment</td>
                <td className="px-4 py-3 font-mono text-xs">ADJ-0318</td>
              </tr>
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
};
