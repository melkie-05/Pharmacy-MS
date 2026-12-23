import React, { useState } from 'react';
import { CheckCircle2 } from 'lucide-react';

type SettingsTab = 'org' | 'tax' | 'calendar' | 'sync';

export const SettingsPage: React.FC = () => {
  const [tab, setTab] = useState<SettingsTab>('org');
  const [savedMsg, setSavedMsg] = useState('');

  const [tradeName, setTradeName] = useState('Merkez Pharmacy PLC');
  const [tin, setTin] = useState('0023984002');
  const [vatRate, setVatRate] = useState('15.0');
  const [calendarDefault, setCalendarDefault] = useState('GC + EC Dual');
  const [syncEnabled, setSyncEnabled] = useState(true);
  const [syncInterval, setSyncInterval] = useState('Every 5 minutes (Recommended)');

  const handleSave = (e: React.FormEvent) => {
    e.preventDefault();
    setSavedMsg('Configuration saved (preview mode).');
    setTimeout(() => setSavedMsg(''), 3000);
  };

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="text-2xl font-bold text-[#16324F]">Settings &amp; System Configuration</h1>
        {savedMsg && (
          <span className="inline-flex items-center gap-1.5 rounded-lg bg-[#E6F5EE] px-3 py-1.5 text-xs font-semibold text-[#16845B]">
            <CheckCircle2 className="h-4 w-4" /> {savedMsg}
          </span>
        )}
      </div>

      <div className="grid grid-cols-1 gap-5 lg:grid-cols-12">
        {/* Left Settings Tree */}
        <div className="lg:col-span-3 rounded-xl border border-[#D9E2EC] bg-white p-3 space-y-1 self-start">
          {[
            { id: 'org', label: 'Business & License' },
            { id: 'tax', label: 'Tax & E-Invoicing' },
            { id: 'calendar', label: 'Calendar & Localization' },
            { id: 'sync', label: 'Cloud Synchronization' }
          ].map((item) => (
            <button
              key={item.id}
              type="button"
              onClick={() => setTab(item.id as SettingsTab)}
              className={`w-full rounded-lg px-3 py-2.5 text-left text-sm font-medium transition ${
                tab === item.id
                  ? 'bg-[#E6F4F8] text-[#176B87] font-semibold'
                  : 'text-[#16324F] hover:bg-slate-50'
              }`}
            >
              {item.label}
            </button>
          ))}
        </div>

        {/* Right Settings Panel */}
        <form onSubmit={handleSave} className="lg:col-span-9 rounded-xl border border-[#D9E2EC] bg-white p-6 space-y-5">
          {tab === 'org' && (
            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
              <div>
                <label className="mb-1 block text-xs font-semibold text-slate-600">Trade Name</label>
                <input type="text" value={tradeName} onChange={(e) => setTradeName(e.target.value)} className="w-full rounded-lg border border-[#D9E2EC] px-3 py-2 text-sm" />
              </div>
              <div>
                <label className="mb-1 block text-xs font-semibold text-slate-600">Taxpayer Identification Number (TIN)</label>
                <input type="text" value={tin} onChange={(e) => setTin(e.target.value)} className="w-full rounded-lg border border-[#D9E2EC] px-3 py-2 text-sm" />
              </div>
              <div>
                <label className="mb-1 block text-xs font-semibold text-slate-600">Establishment Type</label>
                <select className="w-full rounded-lg border border-[#D9E2EC] px-3 py-2 text-sm">
                  <option>Community / Retail Pharmacy Chain</option>
                  <option>Hospital Pharmacy</option>
                  <option>Medical Store / Wholesaler</option>
                </select>
              </div>
              <div>
                <label className="mb-1 block text-xs font-semibold text-slate-600">Default Currency</label>
                <input type="text" value="ETB (Ethiopian Birr)" readOnly className="w-full rounded-lg border border-[#D9E2EC] bg-slate-50 px-3 py-2 text-sm" />
              </div>
            </div>
          )}

          {tab === 'tax' && (
            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
              <div>
                <label className="mb-1 block text-xs font-semibold text-slate-600">Standard VAT Rate (%)</label>
                <input type="text" value={vatRate} onChange={(e) => setVatRate(e.target.value)} className="w-full rounded-lg border border-[#D9E2EC] px-3 py-2 text-sm" />
              </div>
              <div>
                <label className="mb-1 block text-xs font-semibold text-slate-600">MoR E-Invoice Connector</label>
                <select className="w-full rounded-lg border border-[#D9E2EC] px-3 py-2 text-sm">
                  <option>Not Configured (Local Receipt Only)</option>
                  <option>Sandbox Adapter</option>
                  <option>Production EIMS</option>
                </select>
              </div>
            </div>
          )}

          {tab === 'calendar' && (
            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
              <div>
                <label className="mb-1 block text-xs font-semibold text-slate-600">Default Calendar Mode</label>
                <select value={calendarDefault} onChange={(e) => setCalendarDefault(e.target.value)} className="w-full rounded-lg border border-[#D9E2EC] px-3 py-2 text-sm">
                  <option>GC + EC Dual</option>
                  <option>Gregorian (GC)</option>
                  <option>Ethiopian (EC)</option>
                </select>
              </div>
              <div>
                <label className="mb-1 block text-xs font-semibold text-slate-600">Language</label>
                <select className="w-full rounded-lg border border-[#D9E2EC] px-3 py-2 text-sm">
                  <option>English (Default)</option>
                  <option>Amharic (Ready)</option>
                </select>
              </div>
            </div>
          )}

          {tab === 'sync' && (
            <div className="space-y-4">
              <label className="flex items-center gap-2.5 text-sm font-medium text-[#16324F]">
                <input type="checkbox" checked={syncEnabled} onChange={(e) => setSyncEnabled(e.target.checked)} className="h-4 w-4 accent-[#176B87]" />
                Enable Central Branch Synchronization
              </label>
              <div>
                <label className="mb-1 block text-xs font-semibold text-slate-600">Sync Interval</label>
                <select value={syncInterval} onChange={(e) => setSyncInterval(e.target.value)} className="w-full max-w-md rounded-lg border border-[#D9E2EC] px-3 py-2 text-sm">
                  <option>Every 5 minutes (Recommended)</option>
                  <option>Real-time POS push</option>
                  <option>Hourly batch</option>
                  <option>Manual only</option>
                </select>
              </div>
            </div>
          )}

          <div className="border-t border-[#D9E2EC] pt-4 flex justify-end">
            <button type="submit" className="rounded-lg bg-[#176B87] px-5 py-2 text-sm font-semibold text-white hover:bg-[#12566D]">
              Save Configuration
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
