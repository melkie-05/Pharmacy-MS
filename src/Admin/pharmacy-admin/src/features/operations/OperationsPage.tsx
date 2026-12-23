import React, { useState } from 'react';

type OpsTab = 'purchasing' | 'suppliers' | 'controlled' | 'cash';

export const OperationsPage: React.FC = () => {
  const [tab, setTab] = useState<OpsTab>('purchasing');

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="text-2xl font-bold text-[#16324F]">Branch Operations &amp; Compliance</h1>
        <div className="flex flex-wrap gap-1.5 rounded-lg border border-[#D9E2EC] bg-white p-1">
          {[
            { id: 'purchasing', label: 'Purchasing & GRN' },
            { id: 'suppliers', label: 'Suppliers & AP' },
            { id: 'controlled', label: 'Controlled Register' },
            { id: 'cash', label: 'Cash & Shifts' }
          ].map((t) => (
            <button
              key={t.id}
              type="button"
              onClick={() => setTab(t.id as OpsTab)}
              className={`rounded-md px-3 py-1.5 text-xs font-semibold ${
                tab === t.id ? 'bg-[#176B87] text-white' : 'text-[#16324F] hover:bg-slate-100'
              }`}
            >
              {t.label}
            </button>
          ))}
        </div>
      </div>

      {tab === 'purchasing' && (
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5 overflow-x-auto">
          <div className="mb-4 flex items-center justify-between">
            <h2 className="text-base font-bold text-[#16324F]">Active GRN #GRN-2026-11409 (PO-2026-0842)</h2>
            <span className="rounded-full bg-[#E6F4F8] px-3 py-1 text-xs font-semibold text-[#176B87]">
              EPHARM • Total 183,920.00 ETB
            </span>
          </div>
          <table className="w-full min-w-[680px] text-left text-sm">
            <thead>
              <tr className="border-b border-[#D9E2EC] bg-[#EEF3F8] text-xs font-semibold text-[#16324F]">
                <th className="px-4 py-3">Medicine</th>
                <th className="px-4 py-3">Ordered</th>
                <th className="px-4 py-3">Received</th>
                <th className="px-4 py-3">Batch</th>
                <th className="px-4 py-3">Expiry</th>
                <th className="px-4 py-3">Subtotal (ETB)</th>
                <th className="px-4 py-3">Status</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-[#D9E2EC]">
              <tr>
                <td className="px-4 py-3 font-medium">Amoxicillin 500mg Caps</td>
                <td className="px-4 py-3">10,000</td>
                <td className="px-4 py-3">10,000</td>
                <td className="px-4 py-3 font-mono text-xs">B-AMX2026-04</td>
                <td className="px-4 py-3">11/2027</td>
                <td className="px-4 py-3 tabular-nums">42,000.00</td>
                <td className="px-4 py-3 text-[#16845B] font-medium">Matched</td>
              </tr>
              <tr>
                <td className="px-4 py-3 font-medium">Ciprofloxacin 500mg Tabs</td>
                <td className="px-4 py-3">2,500</td>
                <td className="px-4 py-3">2,400</td>
                <td className="px-4 py-3 font-mono text-xs">B-CIP-2026-8</td>
                <td className="px-4 py-3">04/2027</td>
                <td className="px-4 py-3 tabular-nums">22,800.00</td>
                <td className="px-4 py-3 text-[#B7791F] font-medium">Shortage -100</td>
              </tr>
              <tr>
                <td className="px-4 py-3 font-medium">Insulin Glargine 100 U/mL</td>
                <td className="px-4 py-3">200</td>
                <td className="px-4 py-3">200</td>
                <td className="px-4 py-3 font-mono text-xs">B-LAN-781</td>
                <td className="px-4 py-3">03/2027</td>
                <td className="px-4 py-3 tabular-nums">68,000.00</td>
                <td className="px-4 py-3 text-[#16845B] font-medium">Matched</td>
              </tr>
            </tbody>
          </table>
        </div>
      )}

      {tab === 'suppliers' && (
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5 overflow-x-auto">
          <h2 className="mb-4 text-base font-bold text-[#16324F]">Suppliers &amp; Accounts Payable</h2>
          <table className="w-full min-w-[600px] text-left text-sm">
            <thead>
              <tr className="border-b border-[#D9E2EC] bg-[#EEF3F8] text-xs font-semibold text-[#16324F]">
                <th className="px-4 py-3">Supplier</th>
                <th className="px-4 py-3">TIN</th>
                <th className="px-4 py-3">Terms</th>
                <th className="px-4 py-3">Balance Payable (ETB)</th>
                <th className="px-4 py-3">Status</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-[#D9E2EC]">
              <tr>
                <td className="px-4 py-3 font-medium">EPHARM (Ethiopian Pharmaceuticals Mfg. S.C.)</td>
                <td className="px-4 py-3 font-mono text-xs">0021489021</td>
                <td className="px-4 py-3">Net 30 Days</td>
                <td className="px-4 py-3 font-semibold text-[#B7791F]">1,245,600.00</td>
                <td className="px-4 py-3 text-[#16845B]">Active</td>
              </tr>
              <tr>
                <td className="px-4 py-3 font-medium">Cadila Pharmaceuticals Ethiopia</td>
                <td className="px-4 py-3 font-mono text-xs">0019842104</td>
                <td className="px-4 py-3">Net 45 Days</td>
                <td className="px-4 py-3 font-semibold">684,200.00</td>
                <td className="px-4 py-3 text-[#16845B]">Active</td>
              </tr>
              <tr>
                <td className="px-4 py-3 font-medium">Julphar Ethiopia PLC</td>
                <td className="px-4 py-3 font-mono text-xs">0031024681</td>
                <td className="px-4 py-3">Net 30 Days</td>
                <td className="px-4 py-3 font-semibold">412,900.50</td>
                <td className="px-4 py-3 text-[#16845B]">Active</td>
              </tr>
            </tbody>
          </table>
        </div>
      )}

      {tab === 'controlled' && (
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5 overflow-x-auto">
          <h2 className="mb-4 text-base font-bold text-[#16324F]">Sequential Controlled Substance Register (Tramadol 50 mg)</h2>
          <table className="w-full min-w-[680px] text-left text-sm">
            <thead>
              <tr className="border-b border-[#D9E2EC] bg-[#EEF3F8] text-xs font-semibold text-[#16324F]">
                <th className="px-4 py-3">Seq</th>
                <th className="px-4 py-3">Date</th>
                <th className="px-4 py-3">Ref / Rx</th>
                <th className="px-4 py-3">Batch</th>
                <th className="px-4 py-3">In</th>
                <th className="px-4 py-3">Out</th>
                <th className="px-4 py-3">Balance</th>
                <th className="px-4 py-3">Pharmacist</th>
                <th className="px-4 py-3">Witness</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-[#D9E2EC]">
              <tr>
                <td className="px-4 py-3">101</td>
                <td className="px-4 py-3">02 Dec</td>
                <td className="px-4 py-3">GRN-11302</td>
                <td className="px-4 py-3">B-TRA07</td>
                <td className="px-4 py-3">200</td>
                <td className="px-4 py-3">0</td>
                <td className="px-4 py-3 font-semibold">600</td>
                <td className="px-4 py-3">Selam T.</td>
                <td className="px-4 py-3">Abebe K.</td>
              </tr>
              <tr>
                <td className="px-4 py-3">105</td>
                <td className="px-4 py-3">20 Dec</td>
                <td className="px-4 py-3">RX-08455</td>
                <td className="px-4 py-3">B-TRA07</td>
                <td className="px-4 py-3">0</td>
                <td className="px-4 py-3">24</td>
                <td className="px-4 py-3 font-semibold">524</td>
                <td className="px-4 py-3">Selam T.</td>
                <td className="px-4 py-3">Abebe K.</td>
              </tr>
            </tbody>
          </table>
        </div>
      )}

      {tab === 'cash' && (
        <div className="grid grid-cols-1 gap-4 md:grid-cols-3">
          <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
            <h3 className="text-sm font-bold text-[#16324F]">Shift SH-1222-02 (Abebe K.)</h3>
            <div className="mt-3 space-y-2 text-sm text-slate-700">
              <div>Opening float: 1,500.00 ETB</div>
              <div>Counted cash: 19,910.00 ETB</div>
              <div>Expected cash: 19,920.00 ETB</div>
            </div>
          </div>
          <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
            <h3 className="text-sm font-bold text-[#16324F]">Non-Cash Tenders</h3>
            <div className="mt-3 space-y-2 text-sm text-slate-700">
              <div>Card (CBE/POS): 7,310.00 ETB</div>
              <div>Mobile Money: 9,845.50 ETB</div>
              <div>Credit (AR): 1,250.00 ETB</div>
            </div>
          </div>
          <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
            <h3 className="text-sm font-bold text-[#16324F]">Variance &amp; Sign-off</h3>
            <div className="mt-3 space-y-2 text-sm text-[#B7791F] font-semibold">
              <div>Short: ETB -10.00</div>
              <div className="font-normal text-slate-600">Reason: change error</div>
              <div className="font-normal text-slate-600">Supervisor: pending PIN</div>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};
