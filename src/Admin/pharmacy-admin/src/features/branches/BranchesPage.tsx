import React, { useState } from 'react';
import { AlertTriangle, X } from 'lucide-react';
import { BranchSummary, DEMO_BRANCHES } from '../../data/demoData';

export const BranchesPage: React.FC = () => {
  const [branches, setBranches] = useState<BranchSummary[]>(DEMO_BRANCHES);
  const [selected, setSelected] = useState<BranchSummary>(DEMO_BRANCHES[1]); // BR-02 Piassa default like SRS
  const [addModalOpen, setAddModalOpen] = useState(false);
  const [newName, setNewName] = useState('');
  const [newCity, setNewCity] = useState('Addis Ababa');
  const [newManager, setNewManager] = useState('');

  const registerDevice = () => {
    setBranches((prev) =>
      prev.map((b) => (b.id === selected.id ? { ...b, devices: b.devices + 1 } : b))
    );
    setSelected((prev) => ({ ...prev, devices: prev.devices + 1 }));
  };

  const addBranch = (e: React.FormEvent) => {
    e.preventDefault();
    if (!newName.trim()) return;
    const code = `BR-0${branches.filter((b) => b.code.startsWith('BR-')).length + 1}`;
    const created: BranchSummary = {
      id: code.toLowerCase(),
      code,
      name: newName.trim(),
      city: newCity.trim() || 'Addis Ababa',
      manager: newManager.trim() || 'Assigned Manager',
      devices: 1,
      registerCount: 1,
      taxProfile: 'VAT',
      licenceExpiry: '31 Dec 2027',
      salesEtb: 0,
      marginPct: 0,
      cashStatus: 'Open',
      lastSync: 'Just now',
      backlog: 0
    };
    setBranches((prev) => [...prev, created]);
    setSelected(created);
    setNewName('');
    setNewManager('');
    setAddModalOpen(false);
  };

  const branchCount = branches.filter((b) => b.code.startsWith('BR-')).length;
  const whCount = branches.filter((b) => b.code.startsWith('WH-')).length;
  const totalDevices = branches.reduce((s, b) => s + b.devices, 0);
  const staleCount = branches.filter((b) => b.syncStale).length;

  return (
    <div className="space-y-5">
      <h1 className="text-2xl font-bold text-[#16324F]">Branch management</h1>

      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
          <div className="text-sm text-slate-500">Branches</div>
          <div className="mt-2 text-2xl font-bold text-[#16324F]">{branchCount}</div>
        </div>
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
          <div className="text-sm text-slate-500">Warehouses</div>
          <div className="mt-2 text-2xl font-bold text-[#16324F]">{whCount}</div>
        </div>
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
          <div className="text-sm text-slate-500">Devices</div>
          <div className="mt-2 text-2xl font-bold text-[#16324F]">{totalDevices}</div>
        </div>
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
          <div className="text-sm text-slate-500">Stale sync</div>
          <div className="mt-2 text-2xl font-bold text-[#16324F]">{staleCount}</div>
        </div>
      </div>

      <div className="grid grid-cols-1 gap-5 lg:grid-cols-12">
        <div className="lg:col-span-8 rounded-xl border border-[#D9E2EC] bg-white p-5 overflow-x-auto">
          <table className="w-full min-w-[580px] text-left text-sm">
            <thead>
              <tr className="border-b border-[#D9E2EC] bg-[#EEF3F8] text-xs font-semibold text-[#16324F]">
                <th className="px-4 py-3 rounded-tl-lg">Branch</th>
                <th className="px-4 py-3">City</th>
                <th className="px-4 py-3">Manager</th>
                <th className="px-4 py-3">Devices</th>
                <th className="px-4 py-3 rounded-tr-lg">Licence expiry</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-[#D9E2EC]">
              {branches.map((b) => {
                const isSelected = selected.id === b.id;
                return (
                  <tr
                    key={b.id}
                    onClick={() => setSelected(b)}
                    className={`cursor-pointer ${isSelected ? 'bg-[#E6F4F8]' : 'hover:bg-slate-50'}`}
                  >
                    <td className="px-4 py-3.5 font-medium text-[#16324F]">{b.name}</td>
                    <td className="px-4 py-3.5">{b.city}</td>
                    <td className="px-4 py-3.5">{b.manager}</td>
                    <td className="px-4 py-3.5 tabular-nums">{b.devices}</td>
                    <td className="px-4 py-3.5">
                      {b.licenceWarning ? (
                        <span className="inline-flex items-center gap-1 font-medium text-[#B7791F]">
                          <AlertTriangle className="h-3.5 w-3.5" /> {b.licenceExpiry}
                        </span>
                      ) : (
                        <span>{b.licenceExpiry}</span>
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
            <h2 className="text-base font-bold text-[#16324F]">
              {selected.code} {selected.name}
            </h2>
            <div className="mt-4 space-y-2.5 text-sm text-slate-700">
              <div>Register: {selected.registerCount}</div>
              <div>Tax profile: {selected.taxProfile}</div>
              <div>Last sync: {selected.lastSync} ago</div>
              <div>Backlog: {selected.backlog} events</div>
            </div>
          </div>

          <div className="mt-8 space-y-2.5">
            <button
              type="button"
              onClick={() => setAddModalOpen(true)}
              className="w-full rounded-lg bg-[#176B87] px-4 py-2.5 text-left text-sm font-semibold text-white hover:bg-[#12566D]"
            >
              Add branch
            </button>
            <button
              type="button"
              onClick={registerDevice}
              className="w-full rounded-lg bg-[#176B87] px-4 py-2.5 text-left text-sm font-semibold text-white hover:bg-[#12566D]"
            >
              Register device
            </button>
          </div>
        </div>
      </div>

      {addModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4">
          <form onSubmit={addBranch} className="w-full max-w-md rounded-xl border border-[#D9E2EC] bg-white p-6 shadow-xl space-y-4">
            <div className="flex items-center justify-between border-b border-[#D9E2EC] pb-3">
              <h3 className="text-lg font-bold text-[#16324F]">Add Branch</h3>
              <button type="button" onClick={() => setAddModalOpen(false)} className="text-slate-500">
                <X className="h-5 w-5" />
              </button>
            </div>
            <div>
              <label className="mb-1 block text-xs font-semibold text-slate-600">Branch Name *</label>
              <input
                type="text"
                required
                value={newName}
                onChange={(e) => setNewName(e.target.value)}
                placeholder="e.g. Mekelle"
                className="w-full rounded-lg border border-[#D9E2EC] px-3 py-2 text-sm"
              />
            </div>
            <div>
              <label className="mb-1 block text-xs font-semibold text-slate-600">City</label>
              <input
                type="text"
                value={newCity}
                onChange={(e) => setNewCity(e.target.value)}
                className="w-full rounded-lg border border-[#D9E2EC] px-3 py-2 text-sm"
              />
            </div>
            <div>
              <label className="mb-1 block text-xs font-semibold text-slate-600">Branch Manager</label>
              <input
                type="text"
                value={newManager}
                onChange={(e) => setNewManager(e.target.value)}
                placeholder="e.g. Samuel T."
                className="w-full rounded-lg border border-[#D9E2EC] px-3 py-2 text-sm"
              />
            </div>
            <button type="submit" className="w-full rounded-lg bg-[#176B87] px-4 py-2 text-sm font-semibold text-white">
              Create Branch
            </button>
          </form>
        </div>
      )}
    </div>
  );
};
