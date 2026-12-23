import React, { useState } from 'react';
import { DEMO_PNL } from '../../data/demoData';

export const AnalyticsPage: React.FC = () => {
  const [calendarMode, setCalendarMode] = useState<'GC + EC' | 'GC Only' | 'EC Only'>('GC + EC');

  const exportCsv = () => {
    const header = 'Branch,Revenue ETB,Gross profit,Expenses,Net profit\n';
    const rows = DEMO_PNL.map((r) => `${r.branch},${r.revenue},${r.grossProfit},${r.expenses},${r.netProfit}`).join('\n');
    const blob = new Blob([header + rows], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = 'enterprise_analytics_dec2026.csv';
    a.click();
    URL.revokeObjectURL(url);
  };

  return (
    <div className="space-y-5">
      <h1 className="text-2xl font-bold text-[#16324F]">Enterprise analytics (1–21 Dec 2026)</h1>

      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
          <div className="text-sm text-slate-500">Net sales</div>
          <div className="mt-2 text-2xl font-bold text-[#16324F]">ETB 4.38 M</div>
        </div>
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
          <div className="text-sm text-slate-500">Gross profit</div>
          <div className="mt-2 text-2xl font-bold text-[#16324F]">ETB 1.39 M</div>
        </div>
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
          <div className="text-sm text-slate-500">Net profit</div>
          <div className="mt-2 text-2xl font-bold text-[#16324F]">ETB 767 K</div>
        </div>
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
          <div className="text-sm text-slate-500">Gross margin</div>
          <div className="mt-2 text-2xl font-bold text-[#16324F]">31.7%</div>
        </div>
      </div>

      <div className="grid grid-cols-1 gap-5 lg:grid-cols-12">
        <div className="lg:col-span-8 rounded-xl border border-[#D9E2EC] bg-white p-5 overflow-x-auto">
          <table className="w-full min-w-[580px] text-left text-sm">
            <thead>
              <tr className="border-b border-[#D9E2EC] bg-[#EEF3F8] text-xs font-semibold text-[#16324F]">
                <th className="px-4 py-3 rounded-tl-lg">Branch</th>
                <th className="px-4 py-3">Revenue ETB</th>
                <th className="px-4 py-3">Gross profit</th>
                <th className="px-4 py-3">Expenses</th>
                <th className="px-4 py-3 rounded-tr-lg">Net profit</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-[#D9E2EC]">
              {DEMO_PNL.map((row) => (
                <tr
                  key={row.branch}
                  className={row.branch === 'Total' ? 'bg-slate-50 font-semibold text-[#16324F]' : 'hover:bg-slate-50'}
                >
                  <td className="px-4 py-3.5 font-medium text-[#16324F]">{row.branch}</td>
                  <td className="px-4 py-3.5 tabular-nums">{row.revenue.toLocaleString()}</td>
                  <td className="px-4 py-3.5 tabular-nums">{row.grossProfit.toLocaleString()}</td>
                  <td className="px-4 py-3.5 tabular-nums">{row.expenses.toLocaleString()}</td>
                  <td className="px-4 py-3.5 tabular-nums">{row.netProfit.toLocaleString()}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        {/* Right Filters & Export */}
        <div className="lg:col-span-4 rounded-xl border border-[#D9E2EC] bg-white p-5 flex flex-col justify-between">
          <div>
            <h2 className="text-base font-bold text-[#16324F]">Filters</h2>
            <div className="mt-4 space-y-3 text-sm text-slate-700">
              <div>Period: 1–21 Dec</div>
              <div>Branches: 3 selected</div>
              <div className="flex items-center justify-between">
                <span>Calendar:</span>
                <select
                  value={calendarMode}
                  onChange={(e) => setCalendarMode(e.target.value as 'GC + EC' | 'GC Only' | 'EC Only')}
                  className="rounded-md border border-[#D9E2EC] px-2 py-1 text-xs"
                >
                  <option>GC + EC</option>
                  <option>GC Only</option>
                  <option>EC Only</option>
                </select>
              </div>
              <div>Source: posted records</div>
            </div>
          </div>

          <div className="mt-8 space-y-2.5">
            <button
              type="button"
              onClick={() => window.print()}
              className="w-full rounded-lg bg-[#176B87] px-4 py-2.5 text-left text-sm font-semibold text-white hover:bg-[#12566D]"
            >
              Export PDF
            </button>
            <button
              type="button"
              onClick={exportCsv}
              className="w-full rounded-lg bg-[#176B87] px-4 py-2.5 text-left text-sm font-semibold text-white hover:bg-[#12566D]"
            >
              Export Excel
            </button>
          </div>
        </div>
      </div>
    </div>
  );
};
