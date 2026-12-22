import React from 'react';
import { Link, Outlet, useLocation } from 'react-router-dom';
import { useAuth } from '../stores/authStore';

const NAV_ITEMS = [
  { label: 'Dashboard', to: '/dashboard', permission: null },
  { label: 'Organizations', to: '/organizations', permission: 'settings.manage' },
  { label: 'Branches', to: '/branches', permission: 'settings.manage' },
  { label: 'Warehouses', to: '/warehouses', permission: 'settings.manage' },
  { label: 'Users', to: '/users', permission: 'user.manage' },
  { label: 'Roles & Permissions', to: '/roles', permission: 'user.role.manage' },
  { label: 'Products', to: '/products', permission: 'product.view' },
  { label: 'Suppliers', to: '/suppliers', permission: 'supplier.view' },
  { label: 'Purchase Orders', to: '/purchases', permission: 'purchase.view' },
  { label: 'Inventory', to: '/inventory', permission: 'inventory.view' },
  { label: 'Sales', to: '/sales', permission: 'sale.view' },
  { label: 'Reports', to: '/reports', permission: 'report.view' },
  { label: 'Audit Logs', to: '/audit', permission: 'audit.view' },
  { label: 'Devices & Sync', to: '/sync', permission: 'settings.manage' },
  { label: 'Settings', to: '/settings', permission: 'settings.manage' }
];

export const AdminLayout: React.FC = () => {
  const { user, logout, hasPermission } = useAuth();
  const location = useLocation();

  const visibleNav = NAV_ITEMS.filter((item) => !item.permission || hasPermission(item.permission));

  return (
    <div className="flex min-h-screen bg-[#F3F6F9]">
      <aside className="w-64 shrink-0 bg-navy text-slate-100 flex flex-col">
        <div className="border-b border-navy-light px-5 py-4">
          <div className="text-base font-bold tracking-tight">MERKEZ PMS</div>
          <div className="text-xs text-slate-400">Central Admin Portal</div>
        </div>
        <nav className="flex-1 overflow-y-auto p-3 space-y-1">
          {visibleNav.map((item) => {
            const active = location.pathname === item.to;
            return (
              <Link
                key={item.to}
                to={item.to}
                className={`block rounded-lg px-3 py-2 text-sm font-medium transition ${
                  active ? 'bg-teal text-white' : 'text-slate-300 hover:bg-navy-light hover:text-white'
                }`}
              >
                {item.label}
              </Link>
            );
          })}
        </nav>
        <div className="border-t border-navy-light p-4 text-xs text-slate-300">
          <div className="font-semibold text-white">{user?.fullName}</div>
          <div className="text-slate-400">{user?.roles.join(', ')}</div>
        </div>
      </aside>

      <div className="flex flex-1 flex-col min-w-0">
        <header className="flex h-14 items-center justify-between border-b border-slate-200 bg-white px-6">
          <div className="text-xs text-slate-500">
            Admin / <span className="font-semibold text-navy">{location.pathname.replace('/', '') || 'dashboard'}</span>
          </div>
          <button
            onClick={() => void logout()}
            className="rounded-lg border border-slate-300 px-3 py-1.5 text-xs font-semibold text-slate-700 hover:bg-slate-50"
          >
            Sign Out
          </button>
        </header>
        <main className="flex-1 p-6">
          <Outlet />
        </main>
      </div>
    </div>
  );
};
