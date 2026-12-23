import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  AlertTriangle,
  ArrowRight,
  ArrowRightLeft,
  Banknote,
  BarChart3,
  Building2,
  Clock,
  CreditCard,
  FileText,
  HeartPulse,
  PackagePlus,
  Receipt,
  Settings,
  ShoppingCart,
  Smartphone,
  TrendingUp,
  UserPlus,
  Zap
} from 'lucide-react';
import { useAuth } from '../../stores/authStore';

const EXPIRY_WATCHLIST = [
  { product: 'Amoxicillin 500mg', batch: 'AMX2026-045', expiry: 'Dec 25, 2026', days: '6 Days', level: 'danger' },
  { product: 'Metformin 850mg', batch: 'MET2026-112', expiry: 'Dec 30, 2026', days: '11 Days', level: 'warning' },
  { product: 'Paracetamol 500mg', batch: 'PAR2026-078', expiry: 'Jan 05, 2027', days: '14 Days', level: 'info' },
  { product: 'Ceftriaxone 1g', batch: 'CEF2026-067', expiry: 'Jan 10, 2027', days: '19 Days', level: 'info' },
  { product: 'Ibuprofen 400mg', batch: 'IBU2026-009', expiry: 'Jan 15, 2027', days: '24 Days', level: 'info' }
];

const RECENT_TRANSACTIONS = [
  { invoice: 'INV-2026-0126', customer: 'Abebe Kebede', cashier: 'Mekdes Alemu', payment: 'Cash', total: '1,250.00', status: 'Completed', date: 'Dec 19, 2026 09:42 AM' },
  { invoice: 'INV-2026-0125', customer: 'Fitsum Tadesse', cashier: 'Getachew Mengesha', payment: 'Telebirr', total: '2,480.00', status: 'Completed', date: 'Dec 19, 2026 09:35 AM' },
  { invoice: 'INV-2026-0124', customer: 'Wondimagegn Alemu', cashier: 'Mekdes Alemu', payment: 'Chapa', total: '680.00', status: 'Completed', date: 'Dec 19, 2026 09:28 AM' },
  { invoice: 'INV-2026-0123', customer: 'Selamawit Desta', cashier: 'Getachew Mengesha', payment: 'Cash', total: '1,950.00', status: 'Completed', date: 'Dec 19, 2026 09:20 AM' },
  { invoice: 'INV-2026-0122', customer: 'Dereje Worku', cashier: 'Mekdes Alemu', payment: 'CBE', total: '3,120.00', status: 'Completed', date: 'Dec 19, 2026 09:15 AM' }
];

const CHART_SERIES = {
  '7 Days': [
    { label: 'Dec 13', value: 23000 },
    { label: 'Dec 14', value: 30000 },
    { label: 'Dec 15', value: 23500 },
    { label: 'Dec 16', value: 32500 },
    { label: 'Dec 17', value: 30200 },
    { label: 'Dec 18', value: 37000 },
    { label: 'Dec 19', value: 48650 }
  ],
  '30 Days': [
    { label: 'Wk 1', value: 28000 },
    { label: 'Wk 2', value: 34500 },
    { label: 'Wk 3', value: 31000 },
    { label: 'Wk 4', value: 48650 }
  ],
  'This Month': [
    { label: 'Dec 01', value: 19500 },
    { label: 'Dec 05', value: 26000 },
    { label: 'Dec 10', value: 35000 },
    { label: 'Dec 15', value: 31500 },
    { label: 'Dec 19', value: 48650 }
  ]
};

export const DashboardPage: React.FC = () => {
  const { user } = useAuth();
  const navigate = useNavigate();
  const [range, setRange] = useState<'7 Days' | '30 Days' | 'This Month'>('7 Days');

  const points = CHART_SERIES[range];
  const width = 620;
  const height = 180;
  const maxVal = 50000;
  const coords = points.map((p, idx) => {
    const x = 35 + (idx * (width - 70)) / Math.max(1, points.length - 1);
    const y = height - 25 - (p.value / maxVal) * (height - 45);
    return { ...p, x, y };
  });
  const polylinePoints = coords.map((c) => `${c.x},${c.y}`).join(' ');
  const areaPath = `M ${coords[0].x},${height - 25} L ${coords.map((c) => `${c.x},${c.y}`).join(' L ')} L ${coords[coords.length - 1].x},${height - 25} Z`;

  return (
    <div className="space-y-5">
      {/* Greeting Header + Health Slogan Banner */}
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div className="flex items-center gap-3.5">
          <div className="flex h-12 w-12 items-center justify-center rounded-full bg-gradient-to-br from-blue-500 to-blue-600 text-white shadow-sm">
            <span className="text-lg font-bold">{(user?.fullName || 'A')[0]}</span>
          </div>
          <div>
            <h1 className="text-xl sm:text-2xl font-bold text-[#12335B]">
              Good morning, {user?.fullName?.split(' ')[0] || 'Admin'}!
            </h1>
            <p className="text-xs sm:text-sm text-slate-500">Here is your pharmacy overview for today.</p>
          </div>
        </div>

        <div className="flex items-center gap-2.5 rounded-xl border border-blue-200 bg-gradient-to-r from-[#EBF4FF] to-[#E6F7F4] px-4 py-2 shadow-sm">
          <span className="text-xs sm:text-sm font-semibold italic text-[#1E5AA8]">
            Better Health, A Healthier Ethiopia
          </span>
          <div className="flex h-8 w-8 items-center justify-center rounded-full bg-emerald-500 text-white shadow-sm">
            <HeartPulse className="h-4 w-4" />
          </div>
        </div>
      </div>

      {/* 4 Colorful Circular-Icon KPI Cards */}
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
        {/* Card 1: Today's Sales */}
        <div className="flex items-center justify-between rounded-2xl border border-[#DCE5F0] bg-white p-4 shadow-sm">
          <div className="flex items-center gap-3.5">
            <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-full bg-[#2574F4] text-white shadow-sm">
              <ShoppingCart className="h-5 w-5" />
            </div>
            <div>
              <div className="text-xs font-medium text-slate-500">Today&apos;s Sales</div>
              <div className="text-xl font-extrabold text-[#12335B]">48,650 ETB</div>
              <div className="text-xs font-semibold text-emerald-600">↑ 12.5%</div>
            </div>
          </div>
          <div className="flex items-end gap-1 h-10 opacity-45">
            <span className="w-1.5 h-4 rounded-t bg-blue-400" />
            <span className="w-1.5 h-6 rounded-t bg-blue-400" />
            <span className="w-1.5 h-5 rounded-t bg-blue-400" />
            <span className="w-1.5 h-8 rounded-t bg-blue-500" />
            <span className="w-1.5 h-10 rounded-t bg-blue-600" />
          </div>
        </div>

        {/* Card 2: Gross Profit */}
        <div className="flex items-center justify-between rounded-2xl border border-[#DCE5F0] bg-white p-4 shadow-sm">
          <div className="flex items-center gap-3.5">
            <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-full bg-[#10B981] text-white shadow-sm">
              <TrendingUp className="h-5 w-5" />
            </div>
            <div>
              <div className="text-xs font-medium text-slate-500">Gross Profit</div>
              <div className="text-xl font-extrabold text-[#12335B]">8,420 ETB</div>
              <div className="text-xs font-semibold text-emerald-600">↑ 10.2%</div>
            </div>
          </div>
          <div className="flex items-end gap-1 h-10 opacity-45">
            <span className="w-1.5 h-3 rounded-t bg-emerald-400" />
            <span className="w-1.5 h-5 rounded-t bg-emerald-400" />
            <span className="w-1.5 h-7 rounded-t bg-emerald-500" />
            <span className="w-1.5 h-9 rounded-t bg-emerald-600" />
          </div>
        </div>

        {/* Card 3: Transactions */}
        <div className="flex items-center justify-between rounded-2xl border border-[#DCE5F0] bg-white p-4 shadow-sm">
          <div className="flex items-center gap-3.5">
            <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-full bg-[#8B5CF6] text-white shadow-sm">
              <FileText className="h-5 w-5" />
            </div>
            <div>
              <div className="text-xs font-medium text-slate-500">Transactions</div>
              <div className="text-xl font-extrabold text-[#12335B]">126</div>
              <div className="text-xs font-semibold text-emerald-600">↑ 8.7%</div>
            </div>
          </div>
          <div className="flex items-end gap-1 h-10 opacity-45">
            <span className="w-1.5 h-4 rounded-t bg-violet-400" />
            <span className="w-1.5 h-6 rounded-t bg-violet-400" />
            <span className="w-1.5 h-8 rounded-t bg-violet-500" />
            <span className="w-1.5 h-10 rounded-t bg-violet-600" />
          </div>
        </div>

        {/* Card 4: Low Stock */}
        <div className="flex items-center justify-between rounded-2xl border border-[#DCE5F0] bg-white p-4 shadow-sm">
          <div className="flex items-center gap-3.5">
            <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-full bg-[#F59E0B] text-white shadow-sm">
              <AlertTriangle className="h-5 w-5" />
            </div>
            <div>
              <div className="text-xs font-medium text-slate-500">Low Stock</div>
              <div className="text-xl font-extrabold text-[#12335B]">18</div>
              <div className="text-xs font-semibold text-amber-600">▲ Needs Attention</div>
            </div>
          </div>
          <div className="flex items-end gap-1 h-10 opacity-45">
            <span className="w-1.5 h-3 rounded-t bg-amber-300" />
            <span className="w-1.5 h-5 rounded-t bg-amber-400" />
            <span className="w-1.5 h-7 rounded-t bg-amber-500" />
            <span className="w-1.5 h-9 rounded-t bg-amber-600" />
          </div>
        </div>
      </div>

      {/* Middle Row: Sales Overview Chart (65%) + Expiry Watchlist (35%) */}
      <div className="grid grid-cols-1 gap-5 lg:grid-cols-12">
        <div className="lg:col-span-7 rounded-2xl border border-[#DCE5F0] bg-white p-5 shadow-sm">
          <div className="flex flex-wrap items-center justify-between gap-2 mb-3">
            <div className="flex items-center gap-2">
              <BarChart3 className="h-4 w-4 text-[#1E73E8]" />
              <h2 className="text-base font-bold text-[#12335B]">Sales Overview</h2>
            </div>
            <div className="flex items-center gap-1 rounded-lg bg-slate-100 p-1 text-xs font-semibold">
              {(['7 Days', '30 Days', 'This Month'] as const).map((r) => (
                <button
                  key={r}
                  type="button"
                  onClick={() => setRange(r)}
                  className={`rounded-md px-2.5 py-1 transition ${
                    range === r ? 'bg-[#1E73E8] text-white shadow-sm' : 'text-slate-600 hover:text-[#12335B]'
                  }`}
                >
                  {r}
                </button>
              ))}
            </div>
          </div>

          <div className="w-full overflow-x-auto">
            <svg viewBox={`0 0 ${width} ${height}`} className="w-full min-w-[420px] h-48">
              <defs>
                <linearGradient id="salesAreaGrad" x1="0" y1="0" x2="0" y2="1">
                  <stop offset="0%" stopColor="#2574F4" stopOpacity="0.28" />
                  <stop offset="100%" stopColor="#2574F4" stopOpacity="0.02" />
                </linearGradient>
              </defs>
              {[0, 1, 2, 3, 4].map((step) => {
                const y = 20 + step * ((height - 45) / 4);
                const val = 50 - step * 12.5;
                return (
                  <g key={step}>
                    <line x1="35" y1={y} x2={width - 20} y2={y} stroke="#E2E8F0" strokeDasharray="3 3" />
                    <text x="5" y={y + 4} fontSize="10" fill="#64748B">
                      {val === 0 ? '0' : `${Math.round(val)}K`}
                    </text>
                  </g>
                );
              })}
              <path d={areaPath} fill="url(#salesAreaGrad)" />
              <polyline fill="none" stroke="#2574F4" strokeWidth="2.5" points={polylinePoints} />
              {coords.map((c, i) => (
                <g key={c.label}>
                  <circle cx={c.x} cy={c.y} r="4" fill="#2574F4" stroke="#FFFFFF" strokeWidth="2" />
                  <text x={c.x} y={height - 6} textAnchor="middle" fontSize="10" fill="#64748B">
                    {c.label}
                  </text>
                  {i === coords.length - 1 && (
                    <g transform={`translate(${c.x - 42}, ${Math.max(4, c.y - 28)})`}>
                      <rect width="74" height="20" rx="5" fill="#1E73E8" />
                      <text x="37" y="13.5" textAnchor="middle" fontSize="10" fontWeight="bold" fill="#FFFFFF">
                        48,650 ETB
                      </text>
                    </g>
                  )}
                </g>
              ))}
            </svg>
          </div>
        </div>

        {/* Expiry Watchlist */}
        <div className="lg:col-span-5 rounded-2xl border border-[#DCE5F0] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between mb-3">
            <div className="flex items-center gap-2">
              <div className="flex h-6 w-6 items-center justify-center rounded-full bg-red-100 text-red-600">
                <Clock className="h-3.5 w-3.5" />
              </div>
              <h2 className="text-base font-bold text-[#12335B]">Expiry Watchlist</h2>
            </div>
            <button
              type="button"
              onClick={() => navigate('/inventory')}
              className="flex items-center gap-1 text-xs font-semibold text-[#1E73E8] hover:underline"
            >
              <span>View All</span>
              <ArrowRight className="h-3.5 w-3.5" />
            </button>
          </div>

          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs">
              <thead>
                <tr className="border-b border-[#DCE5F0] text-slate-500">
                  <th className="py-2 font-semibold">Product</th>
                  <th className="py-2 font-semibold">Batch No</th>
                  <th className="py-2 font-semibold">Expiry Date</th>
                  <th className="py-2 font-semibold text-right">Status</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {EXPIRY_WATCHLIST.map((item) => (
                  <tr key={item.batch} className="hover:bg-slate-50">
                    <td className="py-2.5 font-semibold text-[#12335B]">{item.product}</td>
                    <td className="py-2.5 font-mono text-slate-600">{item.batch}</td>
                    <td className="py-2.5 text-slate-600">{item.expiry}</td>
                    <td className="py-2.5 text-right">
                      <span
                        className={`inline-flex rounded-full px-2 py-0.5 text-[11px] font-bold ${
                          item.level === 'danger'
                            ? 'bg-red-100 text-red-700'
                            : item.level === 'warning'
                              ? 'bg-amber-100 text-amber-800'
                              : 'bg-blue-100 text-blue-700'
                        }`}
                      >
                        {item.days}
                      </span>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      </div>

      {/* Bottom Row: Recent Transactions (68%) + Quick Actions (32%) */}
      <div className="grid grid-cols-1 gap-5 lg:grid-cols-12">
        <div className="lg:col-span-8 rounded-2xl border border-[#DCE5F0] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between mb-3">
            <div className="flex items-center gap-2">
              <Receipt className="h-4 w-4 text-[#1E73E8]" />
              <h2 className="text-base font-bold text-[#12335B]">Recent Transactions</h2>
            </div>
            <button
              type="button"
              onClick={() => navigate('/analytics')}
              className="flex items-center gap-1 text-xs font-semibold text-[#1E73E8] hover:underline"
            >
              <span>View All</span>
              <ArrowRight className="h-3.5 w-3.5" />
            </button>
          </div>

          <div className="overflow-x-auto">
            <table className="w-full min-w-[620px] text-left text-xs sm:text-sm">
              <thead>
                <tr className="border-b border-[#DCE5F0] bg-[#F1F5FA] text-xs font-semibold text-[#12335B]">
                  <th className="px-3 py-2.5 rounded-l-lg">Invoice #</th>
                  <th className="px-3 py-2.5">Customer</th>
                  <th className="px-3 py-2.5">Cashier</th>
                  <th className="px-3 py-2.5">Payment</th>
                  <th className="px-3 py-2.5">Total (ETB)</th>
                  <th className="px-3 py-2.5">Status</th>
                  <th className="px-3 py-2.5 rounded-r-lg">Date</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {RECENT_TRANSACTIONS.map((tx) => (
                  <tr key={tx.invoice} className="hover:bg-slate-50">
                    <td className="px-3 py-2.5 font-mono text-xs font-semibold text-[#12335B]">{tx.invoice}</td>
                    <td className="px-3 py-2.5">{tx.customer}</td>
                    <td className="px-3 py-2.5 text-slate-600">{tx.cashier}</td>
                    <td className="px-3 py-2.5">
                      <span className="inline-flex items-center gap-1.5 text-xs font-medium">
                        {tx.payment === 'Cash' ? (
                          <Banknote className="h-3.5 w-3.5 text-emerald-600" />
                        ) : tx.payment === 'Telebirr' ? (
                          <Smartphone className="h-3.5 w-3.5 text-blue-600" />
                        ) : (
                          <CreditCard className="h-3.5 w-3.5 text-indigo-600" />
                        )}
                        {tx.payment}
                      </span>
                    </td>
                    <td className="px-3 py-2.5 font-semibold tabular-nums">{tx.total}</td>
                    <td className="px-3 py-2.5">
                      <span className="inline-flex rounded-full bg-emerald-100 px-2.5 py-0.5 text-[11px] font-bold text-emerald-700">
                        {tx.status}
                      </span>
                    </td>
                    <td className="px-3 py-2.5 text-xs text-slate-500">{tx.date}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>

        {/* Quick Actions 2x3 Tile Grid */}
        <div className="lg:col-span-4 rounded-2xl border border-[#DCE5F0] bg-white p-5 shadow-sm">
          <div className="flex items-center gap-2 mb-3.5">
            <Zap className="h-4 w-4 text-[#12335B]" />
            <h2 className="text-base font-bold text-[#12335B]">Quick Actions</h2>
          </div>

          <div className="grid grid-cols-2 gap-3">
            <button
              type="button"
              onClick={() => navigate('/branches')}
              className="flex flex-col items-center justify-center gap-1.5 rounded-xl bg-gradient-to-br from-[#2574F4] to-[#1D5ED8] p-3.5 text-white shadow-sm hover:opacity-95"
            >
              <Building2 className="h-5 w-5" />
              <span className="text-xs font-bold">Branches</span>
            </button>

            <button
              type="button"
              onClick={() => navigate('/catalogue')}
              className="flex flex-col items-center justify-center gap-1.5 rounded-xl bg-gradient-to-br from-[#10B981] to-[#059669] p-3.5 text-white shadow-sm hover:opacity-95"
            >
              <PackagePlus className="h-5 w-5" />
              <span className="text-xs font-bold">Add Product</span>
            </button>

            <button
              type="button"
              onClick={() => navigate('/inventory')}
              className="flex flex-col items-center justify-center gap-1.5 rounded-xl bg-gradient-to-br from-[#FB923C] to-[#EA580C] p-3.5 text-white shadow-sm hover:opacity-95"
            >
              <ArrowRightLeft className="h-5 w-5" />
              <span className="text-xs font-bold">Stock Transfer</span>
            </button>

            <button
              type="button"
              onClick={() => navigate('/users')}
              className="flex flex-col items-center justify-center gap-1.5 rounded-xl bg-gradient-to-br from-[#8B5CF6] to-[#6D28D9] p-3.5 text-white shadow-sm hover:opacity-95"
            >
              <UserPlus className="h-5 w-5" />
              <span className="text-xs font-bold">Users &amp; Roles</span>
            </button>

            <button
              type="button"
              onClick={() => navigate('/analytics')}
              className="flex flex-col items-center justify-center gap-1.5 rounded-xl bg-gradient-to-br from-[#0EA5E9] to-[#0284C7] p-3.5 text-white shadow-sm hover:opacity-95"
            >
              <BarChart3 className="h-5 w-5" />
              <span className="text-xs font-bold">View Reports</span>
            </button>

            <button
              type="button"
              onClick={() => navigate('/settings')}
              className="flex flex-col items-center justify-center gap-1.5 rounded-xl bg-gradient-to-br from-[#64748B] to-[#475569] p-3.5 text-white shadow-sm hover:opacity-95"
            >
              <Settings className="h-5 w-5" />
              <span className="text-xs font-bold">Settings</span>
            </button>
          </div>
        </div>
      </div>
    </div>
  );
};
