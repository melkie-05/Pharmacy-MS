import React, { useEffect, useState } from 'react';
import { Link, Outlet, useLocation, useNavigate } from 'react-router-dom';
import {
  Activity,
  BarChart3,
  Bell,
  Building2,
  Calendar,
  ChevronDown,
  Globe,
  Headphones,
  LayoutDashboard,
  LogOut,
  Menu,
  Package,
  PanelLeft,
  PanelTop,
  Plus,
  RefreshCw,
  Search,
  Settings,
  ShieldCheck,
  UserCircle2,
  Users,
  Warehouse,
  X
} from 'lucide-react';
import { DEMO_ALERTS, DEMO_BRANCHES } from '../data/demoData';
import { useAuth } from '../stores/authStore';

const NAV_ITEMS = [
  { label: 'Dashboard', to: '/dashboard', permission: null, icon: LayoutDashboard },
  { label: 'Branches', to: '/branches', permission: 'settings.manage', icon: Building2 },
  { label: 'Catalogue & Prices', to: '/catalogue', permission: 'product.view', icon: Package },
  { label: 'Inventory', to: '/inventory', permission: 'inventory.view', icon: Warehouse },
  { label: 'Users', to: '/users', permission: 'user.manage', icon: Users },
  { label: 'Analytics', to: '/analytics', permission: 'report.view', icon: BarChart3 },
  { label: 'Operations', to: '/operations', permission: 'purchase.view', icon: ShieldCheck },
  { label: 'Sync & Audit', to: '/sync-audit', permission: 'audit.view', icon: Activity },
  { label: 'Settings', to: '/settings', permission: 'settings.manage', icon: Settings }
];

export const AdminLayout: React.FC = () => {
  const { user, isDemoMode, branchId, setBranchId, logout, hasPermission } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();

  const [navMode, setNavMode] = useState<'topbar' | 'sidebar'>(() =>
    (localStorage.getItem('pms_nav_mode') as 'topbar' | 'sidebar') || 'sidebar'
  );
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false);
  const [mobileOpen, setMobileOpen] = useState(false);
  const [menuOpen, setMenuOpen] = useState(false);
  const [alertsOpen, setAlertsOpen] = useState(false);
  const [searchOpen, setSearchOpen] = useState(false);
  const [searchText, setSearchText] = useState('');
  const [calendarMode, setCalendarMode] = useState<'GC' | 'EC'>('GC');

  const visibleNav = NAV_ITEMS.filter((item) => !item.permission || hasPermission(item.permission));

  const toggleNavMode = () => {
    const next = navMode === 'topbar' ? 'sidebar' : 'topbar';
    setNavMode(next);
    localStorage.setItem('pms_nav_mode', next);
  };

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault();
        setSearchOpen((v) => !v);
      }
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, []);

  const filteredRoutes = visibleNav.filter((n) =>
    n.label.toLowerCase().includes(searchText.trim().toLowerCase())
  );

  return (
    <div className="flex min-h-screen bg-[#EFF4FA] text-[#16324F]">
      {/* Deep Navy Left Sidebar (Default matching reference design, toggleable to Topbar) */}
      {navMode === 'sidebar' && (
        <aside
          className={`hidden lg:flex flex-col shrink-0 bg-[#12335B] text-white transition-all duration-200 shadow-lg ${
            sidebarCollapsed ? 'w-20' : 'w-64'
          }`}
        >
          {/* Brand Header */}
          <div className="flex h-16 items-center justify-between border-b border-white/10 px-4">
            <Link to="/dashboard" className="flex items-center gap-3 min-w-0">
              <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-xl bg-gradient-to-br from-emerald-400 to-teal-600 shadow-sm">
                <Plus className="h-5 w-5 text-white stroke-[3]" />
              </div>
              {!sidebarCollapsed && (
                <div className="leading-tight truncate">
                  <div className="text-sm font-extrabold tracking-wide text-white">MERKEZ</div>
                  <div className="text-[11px] font-semibold tracking-wider text-teal-200">PHARMACY</div>
                </div>
              )}
            </Link>
            <button
              type="button"
              onClick={() => setSidebarCollapsed((v) => !v)}
              className="rounded-lg p-1.5 text-slate-300 hover:bg-white/10 hover:text-white"
              title="Collapse / Expand sidebar"
            >
              <Menu className="h-4 w-4" />
            </button>
          </div>

          {/* Navigation Items */}
          <nav className="flex-1 overflow-y-auto px-3 py-4 space-y-1">
            {visibleNav.map((item) => {
              const Icon = item.icon;
              const active = location.pathname === item.to;
              return (
                <Link
                  key={item.to}
                  to={item.to}
                  className={`flex items-center gap-3 rounded-xl px-3.5 py-2.5 text-sm font-medium transition ${
                    active
                      ? 'bg-gradient-to-r from-[#1E73E8] to-[#1787B8] text-white shadow-md'
                      : 'text-slate-200 hover:bg-white/10 hover:text-white'
                  }`}
                >
                  <Icon className="h-4 w-4 shrink-0" />
                  {!sidebarCollapsed && <span className="truncate">{item.label}</span>}
                </Link>
              );
            })}
          </nav>

          {/* Bottom Support / Sync Card */}
          {!sidebarCollapsed && (
            <div className="p-3">
              <div className="rounded-xl bg-[#1A4373] p-3.5 text-xs text-slate-200 border border-white/10">
                <div className="flex items-center gap-2.5 font-semibold text-white">
                  <div className="flex h-7 w-7 items-center justify-center rounded-lg bg-white/10">
                    <Headphones className="h-4 w-4 text-teal-300" />
                  </div>
                  <div>
                    <div>Need Help?</div>
                    <div className="text-[11px] font-normal text-slate-300">+251 911 123456</div>
                  </div>
                </div>
                <div className="mt-2 truncate text-[10.5px] text-teal-200">support@merkezpharma.et</div>
              </div>
              <div className="mt-2.5 text-center text-[11px] text-slate-400">Version 1.0.0</div>
            </div>
          )}
        </aside>
      )}

      <div className="flex min-w-0 flex-1 flex-col">
        {/* Clean White Context Header (matching reference top bar) */}
        <header className="sticky top-0 z-30 border-b border-[#DCE5F0] bg-white shadow-sm">
          <div className="mx-auto flex h-16 max-w-[1440px] items-center justify-between gap-3 px-4 sm:px-6">
            <div className="flex items-center gap-2.5 min-w-0">
              {navMode === 'topbar' && (
                <Link to="/dashboard" className="flex items-center gap-2 mr-2 shrink-0">
                  <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-gradient-to-br from-emerald-500 to-teal-600 text-white">
                    <Plus className="h-4 w-4 stroke-[3]" />
                  </div>
                  <span className="text-sm font-bold text-[#12335B]">MERKEZ PMS</span>
                </Link>
              )}

              {navMode === 'topbar' ? (
                <nav className="hidden lg:flex items-center gap-1 overflow-x-auto">
                  {visibleNav.map((item) => {
                    const Icon = item.icon;
                    const active = location.pathname === item.to;
                    return (
                      <Link
                        key={item.to}
                        to={item.to}
                        className={`flex items-center gap-1.5 rounded-lg px-2.5 py-1.5 text-xs font-semibold transition whitespace-nowrap ${
                          active
                            ? 'bg-[#1E73E8] text-white shadow-sm'
                            : 'text-[#334E68] hover:bg-slate-100'
                        }`}
                      >
                        <Icon className="h-3.5 w-3.5" />
                        <span>{item.label}</span>
                      </Link>
                    );
                  })}
                </nav>
              ) : (
                <>
                  {/* Branch Selector Pill */}
                  <div className="hidden sm:flex items-center gap-1.5 rounded-lg border border-[#D9E2EC] bg-[#F8FAFC] px-2.5 py-1.5 text-xs font-semibold text-[#16324F]">
                    <Building2 className="h-3.5 w-3.5 text-[#176B87]" />
                    <select
                      value={branchId ?? 'br-01'}
                      onChange={(e) => setBranchId(e.target.value)}
                      className="bg-transparent focus:outline-none cursor-pointer"
                    >
                      <option value="all">All Branches</option>
                      {DEMO_BRANCHES.map((b) => (
                        <option key={b.id} value={b.id}>
                          {b.name} Branch
                        </option>
                      ))}
                    </select>
                  </div>

                  {/* GC / EC Segmented Toggle + Date */}
                  <div className="hidden md:flex items-center rounded-lg border border-[#D9E2EC] bg-[#F8FAFC] p-0.5 text-xs">
                    <button
                      type="button"
                      onClick={() => setCalendarMode('GC')}
                      className={`rounded-md px-2 py-1 font-bold transition ${
                        calendarMode === 'GC' ? 'bg-[#1E73E8] text-white' : 'text-slate-600'
                      }`}
                    >
                      GC
                    </button>
                    <button
                      type="button"
                      onClick={() => setCalendarMode('EC')}
                      className={`rounded-md px-2 py-1 font-bold transition ${
                        calendarMode === 'EC' ? 'bg-[#1E73E8] text-white' : 'text-slate-600'
                      }`}
                    >
                      EC
                    </button>
                    <span className="flex items-center gap-1.5 px-2.5 font-medium text-[#16324F]">
                      <Calendar className="h-3.5 w-3.5 text-slate-400" />
                      {calendarMode === 'GC' ? 'Dec 19, 2026' : '10 Tahsas 2019'}
                    </span>
                  </div>

                  {/* Currency Badge */}
                  <span className="hidden xl:inline-flex items-center rounded-lg border border-[#D9E2EC] bg-[#F8FAFC] px-2.5 py-1.5 text-xs font-bold text-[#16324F]">
                    ETB
                  </span>
                </>
              )}
            </div>

            {/* Right Status Indicators, Search, Layout Switch, Alerts & User */}
            <div className="flex items-center gap-2">
              <div className="hidden xl:flex items-center gap-3 text-[11.5px] font-medium text-slate-600 mr-1">
                <span className="flex items-center gap-1.5">
                  <span className="h-2 w-2 rounded-full bg-emerald-500" /> LAN: Connected
                </span>
                <span className="flex items-center gap-1.5">
                  <span className="h-2 w-2 rounded-full bg-emerald-500" /> {isDemoMode ? 'Preview Mode' : 'Central API: Live'}
                </span>
              </div>

              <button
                type="button"
                onClick={() => navigate('/sync-audit')}
                className="hidden md:flex items-center gap-1.5 rounded-lg bg-[#EBF3FE] px-2.5 py-1.5 text-xs font-semibold text-[#1E73E8] hover:bg-blue-100"
                title="View Synchronization Queue"
              >
                <RefreshCw className="h-3.5 w-3.5" />
                <span>Sync: 12</span>
              </button>

              <button
                type="button"
                onClick={() => setSearchOpen(true)}
                className="hidden sm:flex items-center gap-1 rounded-lg border border-[#D9E2EC] bg-[#F8FAFC] px-2.5 py-1.5 text-xs text-slate-600 hover:bg-slate-100"
                title="Quick Jump (Ctrl+K)"
              >
                <Search className="h-3.5 w-3.5" />
                <span className="hidden xl:inline">Ctrl+K</span>
              </button>

              <button
                type="button"
                onClick={toggleNavMode}
                className="hidden lg:inline-flex items-center gap-1 rounded-lg border border-[#D9E2EC] bg-[#F8FAFC] px-2.5 py-1.5 text-xs font-medium text-[#16324F] hover:bg-slate-100"
                title="Switch between Sidebar and Topbar"
              >
                {navMode === 'topbar' ? <PanelLeft className="h-3.5 w-3.5 text-[#176B87]" /> : <PanelTop className="h-3.5 w-3.5 text-[#176B87]" />}
                <span>{navMode === 'topbar' ? 'Sidebar' : 'Topbar'}</span>
              </button>

              {/* Alerts Bell */}
              <div className="relative">
                <button
                  type="button"
                  onClick={() => setAlertsOpen((v) => !v)}
                  className="relative rounded-lg border border-[#D9E2EC] bg-[#F8FAFC] p-2 text-[#16324F] hover:bg-slate-100"
                  title="Alerts & Notifications"
                >
                  <Bell className="h-4 w-4" />
                  <span className="absolute -right-1 -top-1 flex h-4 w-4 items-center justify-center rounded-full bg-red-600 text-[10px] font-bold text-white">
                    {DEMO_ALERTS.length}
                  </span>
                </button>
                {alertsOpen && (
                  <div className="absolute right-0 mt-2 w-72 rounded-xl border border-[#D9E2EC] bg-white p-3.5 text-xs text-[#16324F] shadow-xl">
                    <div className="font-bold pb-2 border-b border-[#D9E2EC] flex items-center justify-between">
                      <span>Active Pharmacy Alerts</span>
                      <Globe className="h-3.5 w-3.5 text-[#176B87]" />
                    </div>
                    <ul className="mt-2.5 space-y-2">
                      {DEMO_ALERTS.map((a) => (
                        <li key={a.id} className="rounded-lg bg-slate-50 px-2.5 py-1.5 text-slate-700">
                          • {a.text}
                        </li>
                      ))}
                    </ul>
                  </div>
                )}
              </div>

              {/* User Profile */}
              <div className="relative">
                <button
                  type="button"
                  onClick={() => setMenuOpen((v) => !v)}
                  className="flex items-center gap-1.5 rounded-lg border border-[#D9E2EC] bg-[#F8FAFC] px-2.5 py-1.5 text-xs font-semibold text-[#16324F] hover:bg-slate-100"
                >
                  <UserCircle2 className="h-4 w-4 text-[#1E73E8]" />
                  <span className="hidden sm:inline max-w-[115px] truncate">{user?.fullName || 'Admin'}</span>
                  <ChevronDown className="h-3.5 w-3.5 text-slate-400" />
                </button>
                {menuOpen && (
                  <div className="absolute right-0 mt-2 w-48 rounded-xl border border-[#D9E2EC] bg-white py-1 text-sm text-[#16324F] shadow-xl">
                    <div className="border-b border-[#D9E2EC] px-3 py-2 text-xs text-slate-500">
                      {user?.roles.join(', ')}
                    </div>
                    <button
                      type="button"
                      onClick={() => void logout()}
                      className="flex w-full items-center gap-2 px-3 py-2 text-left text-sm text-[#B42318] hover:bg-slate-50"
                    >
                      <LogOut className="h-4 w-4" />
                      <span>Sign Out</span>
                    </button>
                  </div>
                )}
              </div>

              <button
                type="button"
                onClick={() => setMobileOpen((v) => !v)}
                className="rounded-lg border border-[#D9E2EC] p-2 text-[#16324F] lg:hidden"
                aria-label="Toggle navigation"
              >
                {mobileOpen ? <X className="h-4 w-4" /> : <Menu className="h-4 w-4" />}
              </button>
            </div>
          </div>

          {mobileOpen && (
            <nav className="border-t border-[#D9E2EC] bg-[#12335B] px-4 py-2.5 lg:hidden flex flex-wrap gap-1.5">
              {visibleNav.map((item) => {
                const Icon = item.icon;
                const active = location.pathname === item.to;
                return (
                  <Link
                    key={item.to}
                    to={item.to}
                    onClick={() => setMobileOpen(false)}
                    className={`flex items-center gap-1.5 rounded-lg px-3 py-1.5 text-xs font-medium ${
                      active ? 'bg-[#1E73E8] text-white' : 'text-slate-200 hover:bg-white/10'
                    }`}
                  >
                    <Icon className="h-3.5 w-3.5" />
                    <span>{item.label}</span>
                  </Link>
                );
              })}
            </nav>
          )}
        </header>

        <main className="mx-auto w-full max-w-[1440px] flex-1 px-4 py-5 sm:px-6">
          <Outlet />
        </main>

        <footer className="mx-auto w-full max-w-[1440px] px-4 pb-4 pt-1 text-xs text-slate-500 sm:px-6">
          {isDemoMode ? 'Demonstration data only • Merkez Pharmacy Management System v1.0.0' : 'Connected to Pharmacy API • v1.0'}
        </footer>
      </div>

      {/* Ctrl+K Quick Jump Modal */}
      {searchOpen && (
        <div className="fixed inset-0 z-50 flex items-start justify-center bg-slate-900/40 pt-24 p-4">
          <div className="w-full max-w-md rounded-xl border border-[#D9E2EC] bg-white p-4 shadow-xl">
            <div className="flex items-center gap-2 border-b border-[#D9E2EC] pb-2">
              <Search className="h-4 w-4 text-slate-400" />
              <input
                type="text"
                autoFocus
                value={searchText}
                onChange={(e) => setSearchText(e.target.value)}
                placeholder="Jump to module..."
                className="w-full text-sm focus:outline-none"
              />
              <button type="button" onClick={() => setSearchOpen(false)} className="text-slate-400 hover:text-slate-700">
                <X className="h-4 w-4" />
              </button>
            </div>
            <div className="mt-2 max-h-64 overflow-y-auto space-y-1">
              {filteredRoutes.map((item) => {
                const Icon = item.icon;
                return (
                  <button
                    key={item.to}
                    type="button"
                    onClick={() => {
                      navigate(item.to);
                      setSearchOpen(false);
                      setSearchText('');
                    }}
                    className="flex w-full items-center gap-2.5 rounded-lg px-3 py-2 text-left text-sm text-[#16324F] hover:bg-[#EBF3FE]"
                  >
                    <Icon className="h-4 w-4 text-[#1E73E8]" />
                    <span>{item.label}</span>
                  </button>
                );
              })}
            </div>
          </div>
        </div>
      )}
    </div>
  );
};
