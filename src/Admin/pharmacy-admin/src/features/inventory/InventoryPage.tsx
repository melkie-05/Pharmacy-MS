import React, { useState } from 'react';
import { AlertTriangle, X } from 'lucide-react';
import { DEMO_TRANSFERS, TransferRecord } from '../../data/demoData';

export const InventoryPage: React.FC = () => {
  const [transfers, setTransfers] = useState<TransferRecord[]>(DEMO_TRANSFERS);
  const [selected, setSelected] = useState<TransferRecord>(DEMO_TRANSFERS[1]); // TR-0088
  const [newOpen, setNewOpen] = useState(false);
  const [fromTo, setFromTo] = useState('Central → Bole');
  const [requestedBy, setRequestedBy] = useState('Dawit S.');

  const approveTransfer = () => {
    setTransfers((prev) =>
      prev.map((t) => (t.id === selected.id ? { ...t, status: 'In transit' } : t))
    );
    setSelected((prev) => ({ ...prev, status: 'In transit' }));
  };

  const createTransfer = (e: React.FormEvent) => {
    e.preventDefault();
    const nextNum = 89 + transfers.length;
    const created: TransferRecord = {
      id: `TR-00${nextNum}`,
      fromTo,
      lines: 2,
      requestedBy: requestedBy || 'Admin',
      status: 'Pending approval',
      items: [
        { name: 'Amoxicillin 500', qty: 400 },
        { name: 'Paracetamol 500', qty: 1000 }
      ],
      stockNote: 'Source stock: sufficient'
    };
    setTransfers((prev) => [created, ...prev]);
    setSelected(created);
    setNewOpen(false);
  };

  const inTransitCount = transfers.filter((t) => t.status === 'In transit').length;

  return (
    <div className="space-y-5">
      <h1 className="text-2xl font-bold text-[#16324F]">Central inventory and transfers</h1>

      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
          <div className="text-sm text-slate-500">Chain stock value</div>
          <div className="mt-2 text-2xl font-bold text-[#16324F]">ETB 9.62 M</div>
        </div>
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
          <div className="text-sm text-slate-500">Stock-out SKUs</div>
          <div className="mt-2 text-2xl font-bold text-[#16324F]">17</div>
        </div>
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
          <div className="text-sm text-slate-500">In transit</div>
          <div className="mt-2 text-2xl font-bold text-[#16324F]">{inTransitCount}</div>
        </div>
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
          <div className="text-sm text-slate-500">Near expiry batches</div>
          <div className="mt-2 text-2xl font-bold text-[#16324F]">39</div>
        </div>
      </div>

      <div className="grid grid-cols-1 gap-5 lg:grid-cols-12">
        <div className="lg:col-span-8 rounded-xl border border-[#D9E2EC] bg-white p-5 overflow-x-auto">
          <table className="w-full min-w-[580px] text-left text-sm">
            <thead>
              <tr className="border-b border-[#D9E2EC] bg-[#EEF3F8] text-xs font-semibold text-[#16324F]">
                <th className="px-4 py-3 rounded-tl-lg">Transfer</th>
                <th className="px-4 py-3">From → To</th>
                <th className="px-4 py-3">Lines</th>
                <th className="px-4 py-3">Requested by</th>
                <th className="px-4 py-3 rounded-tr-lg">Status</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-[#D9E2EC]">
              {transfers.map((tr) => {
                const isSelected = selected.id === tr.id;
                return (
                  <tr
                    key={tr.id}
                    onClick={() => setSelected(tr)}
                    className={`cursor-pointer ${isSelected ? 'bg-[#E6F4F8]' : 'hover:bg-slate-50'}`}
                  >
                    <td className="px-4 py-3.5 font-mono text-xs font-semibold text-[#16324F]">{tr.id}</td>
                    <td className="px-4 py-3.5">{tr.fromTo}</td>
                    <td className="px-4 py-3.5 tabular-nums">{tr.lines}</td>
                    <td className="px-4 py-3.5">{tr.requestedBy}</td>
                    <td className="px-4 py-3.5">
                      {tr.status === 'Pending approval' ? (
                        <span className="inline-flex items-center gap-1 font-medium text-[#B7791F]">
                          <AlertTriangle className="h-3.5 w-3.5" /> {tr.status}
                        </span>
                      ) : (
                        <span>{tr.status}</span>
                      )}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>

        {/* Right Inspector */}
        <div className="lg:col-span-4 rounded-xl border border-[#D9E2EC] bg-white p-5 flex flex-col justify-between">
          <div>
            <h2 className="text-base font-bold text-[#16324F]">{selected.id}</h2>
            <div className="mt-4 space-y-2.5 text-sm text-slate-700">
              {selected.items.map((it) => (
                <div key={it.name}>
                  {it.name}: {it.qty.toLocaleString()}
                </div>
              ))}
              <div className="pt-1 text-slate-600">{selected.stockNote}</div>
            </div>
          </div>

          <div className="mt-8 space-y-2.5">
            <button
              type="button"
              onClick={() => setNewOpen(true)}
              className="w-full rounded-lg bg-[#176B87] px-4 py-2.5 text-left text-sm font-semibold text-white hover:bg-[#12566D]"
            >
              New transfer
            </button>
            <button
              type="button"
              onClick={approveTransfer}
              className="w-full rounded-lg bg-[#176B87] px-4 py-2.5 text-left text-sm font-semibold text-white hover:bg-[#12566D]"
            >
              Approve transfer
            </button>
          </div>
        </div>
      </div>

      {newOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4">
          <form onSubmit={createTransfer} className="w-full max-w-md rounded-xl border border-[#D9E2EC] bg-white p-6 shadow-xl space-y-4">
            <div className="flex items-center justify-between border-b border-[#D9E2EC] pb-3">
              <h3 className="text-lg font-bold text-[#16324F]">Request Stock Transfer</h3>
              <button type="button" onClick={() => setNewOpen(false)} className="text-slate-500">
                <X className="h-5 w-5" />
              </button>
            </div>
            <div>
              <label className="mb-1 block text-xs font-semibold text-slate-600">Route (From → To)</label>
              <select value={fromTo} onChange={(e) => setFromTo(e.target.value)} className="w-full rounded-lg border border-[#D9E2EC] px-3 py-2 text-sm">
                <option>Central → Bole</option>
                <option>Central → Piassa</option>
                <option>Central → Adama</option>
                <option>Central → Hawassa</option>
              </select>
            </div>
            <div>
              <label className="mb-1 block text-xs font-semibold text-slate-600">Requested By</label>
              <input type="text" value={requestedBy} onChange={(e) => setRequestedBy(e.target.value)} className="w-full rounded-lg border border-[#D9E2EC] px-3 py-2 text-sm" />
            </div>
            <button type="submit" className="w-full rounded-lg bg-[#176B87] px-4 py-2 text-sm font-semibold text-white">
              Submit Transfer Request
            </button>
          </form>
        </div>
      )}
    </div>
  );
};
