import React, { useState } from 'react';
import { AlertTriangle, X } from 'lucide-react';
import { AdminUserRecord, DEMO_USERS } from '../../data/demoData';

export const UsersPage: React.FC = () => {
  const [users, setUsers] = useState<AdminUserRecord[]>(DEMO_USERS);
  const [selected, setSelected] = useState<AdminUserRecord>(DEMO_USERS[4]); // Tigist H. (Locked)
  const [inviteOpen, setInviteOpen] = useState(false);
  const [newName, setNewName] = useState('');
  const [newRole, setNewRole] = useState('Pharmacist');
  const [newBranch, setNewBranch] = useState('Bole');

  const unlockSelected = () => {
    setUsers((prev) =>
      prev.map((u) => (u.id === selected.id ? { ...u, status: 'Active', failedSignIns: 0 } : u))
    );
    setSelected((prev) => ({ ...prev, status: 'Active', failedSignIns: 0 }));
  };

  const inviteUser = (e: React.FormEvent) => {
    e.preventDefault();
    if (!newName.trim()) return;
    const created: AdminUserRecord = {
      id: `u-${users.length + 1}`,
      name: newName.trim(),
      username: newName.trim().toLowerCase().replace(/\s+/g, '.'),
      role: newRole,
      branchScope: newBranch,
      lastLogin: 'Never',
      status: 'Active',
      failedSignIns: 0,
      posSale: newRole === 'Cashier' || newRole === 'Pharmacist' ? 'allowed' : 'denied',
      refundPolicy: 'needs approval',
      stockAdjust: newRole === 'Inventory officer' ? 'allowed' : 'denied'
    };
    setUsers((prev) => [...prev, created]);
    setSelected(created);
    setNewName('');
    setInviteOpen(false);
  };

  const activeCount = users.filter((u) => u.status === 'Active').length + 22;
  const lockedCount = users.filter((u) => u.status === 'Locked').length;

  return (
    <div className="space-y-5">
      <h1 className="text-2xl font-bold text-[#16324F]">Users and permissions</h1>

      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
          <div className="text-sm text-slate-500">Active users</div>
          <div className="mt-2 text-2xl font-bold text-[#16324F]">{activeCount}</div>
        </div>
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
          <div className="text-sm text-slate-500">Roles</div>
          <div className="mt-2 text-2xl font-bold text-[#16324F]">9</div>
        </div>
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
          <div className="text-sm text-slate-500">Locked accounts</div>
          <div className="mt-2 text-2xl font-bold text-[#16324F]">{lockedCount}</div>
        </div>
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
          <div className="text-sm text-slate-500">MFA enabled</div>
          <div className="mt-2 text-2xl font-bold text-[#16324F]">5</div>
        </div>
      </div>

      <div className="grid grid-cols-1 gap-5 lg:grid-cols-12">
        <div className="lg:col-span-8 rounded-xl border border-[#D9E2EC] bg-white p-5 overflow-x-auto">
          <table className="w-full min-w-[600px] text-left text-sm">
            <thead>
              <tr className="border-b border-[#D9E2EC] bg-[#EEF3F8] text-xs font-semibold text-[#16324F]">
                <th className="px-4 py-3 rounded-tl-lg">Name</th>
                <th className="px-4 py-3">Role</th>
                <th className="px-4 py-3">Branch scope</th>
                <th className="px-4 py-3">Last login</th>
                <th className="px-4 py-3 rounded-tr-lg">Status</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-[#D9E2EC]">
              {users.map((u) => {
                const isSelected = selected.id === u.id;
                return (
                  <tr
                    key={u.id}
                    onClick={() => setSelected(u)}
                    className={`cursor-pointer ${isSelected ? 'bg-[#E6F4F8]' : 'hover:bg-slate-50'}`}
                  >
                    <td className="px-4 py-3.5 font-medium text-[#16324F]">{u.name}</td>
                    <td className="px-4 py-3.5">{u.role}</td>
                    <td className="px-4 py-3.5">{u.branchScope}</td>
                    <td className="px-4 py-3.5">{u.lastLogin}</td>
                    <td className="px-4 py-3.5">
                      {u.status === 'Locked' ? (
                        <span className="inline-flex items-center gap-1 font-medium text-[#B7791F]">
                          <AlertTriangle className="h-3.5 w-3.5" /> Locked
                        </span>
                      ) : (
                        <span>Active</span>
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
            <h2 className="text-base font-bold text-[#16324F]">{selected.name}</h2>
            <div className="mt-4 space-y-2.5 text-sm text-slate-700">
              <div>Failed sign-ins: {selected.failedSignIns}</div>
              <div>POS sale: {selected.posSale}</div>
              <div>Refund: {selected.refundPolicy}</div>
              <div>Stock adjust: {selected.stockAdjust}</div>
            </div>
          </div>

          <div className="mt-8 space-y-2.5">
            <button
              type="button"
              onClick={() => setInviteOpen(true)}
              className="w-full rounded-lg bg-[#176B87] px-4 py-2.5 text-left text-sm font-semibold text-white hover:bg-[#12566D]"
            >
              Invite user
            </button>
            <button
              type="button"
              onClick={unlockSelected}
              className="w-full rounded-lg bg-[#176B87] px-4 py-2.5 text-left text-sm font-semibold text-white hover:bg-[#12566D]"
            >
              Unlock account
            </button>
          </div>
        </div>
      </div>

      {inviteOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4">
          <form onSubmit={inviteUser} className="w-full max-w-md rounded-xl border border-[#D9E2EC] bg-white p-6 shadow-xl space-y-4">
            <div className="flex items-center justify-between border-b border-[#D9E2EC] pb-3">
              <h3 className="text-lg font-bold text-[#16324F]">Invite User</h3>
              <button type="button" onClick={() => setInviteOpen(false)} className="text-slate-500">
                <X className="h-5 w-5" />
              </button>
            </div>
            <div>
              <label className="mb-1 block text-xs font-semibold text-slate-600">Full Name *</label>
              <input type="text" required value={newName} onChange={(e) => setNewName(e.target.value)} placeholder="e.g. Mekdes A." className="w-full rounded-lg border border-[#D9E2EC] px-3 py-2 text-sm" />
            </div>
            <div>
              <label className="mb-1 block text-xs font-semibold text-slate-600">Role</label>
              <select value={newRole} onChange={(e) => setNewRole(e.target.value)} className="w-full rounded-lg border border-[#D9E2EC] px-3 py-2 text-sm">
                <option>Pharmacist</option>
                <option>Cashier</option>
                <option>Inventory officer</option>
                <option>Branch manager</option>
                <option>Accountant</option>
              </select>
            </div>
            <div>
              <label className="mb-1 block text-xs font-semibold text-slate-600">Branch Scope</label>
              <select value={newBranch} onChange={(e) => setNewBranch(e.target.value)} className="w-full rounded-lg border border-[#D9E2EC] px-3 py-2 text-sm">
                <option>All</option>
                <option>Bole</option>
                <option>Piassa</option>
                <option>Adama</option>
                <option>Hawassa</option>
                <option>Central</option>
              </select>
            </div>
            <button type="submit" className="w-full rounded-lg bg-[#176B87] px-4 py-2 text-sm font-semibold text-white">
              Create User
            </button>
          </form>
        </div>
      )}
    </div>
  );
};
