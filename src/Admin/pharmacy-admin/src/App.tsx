import React from 'react';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { PendingModulePage } from './components/PendingModulePage';
import { LoginPage } from './features/auth/LoginPage';
import { AdminLayout } from './layouts/AdminLayout';
import { AuthProvider, useAuth } from './stores/authStore';

const queryClient = new QueryClient();

const ProtectedRoute: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const { user, isLoading } = useAuth();
  if (isLoading) return <div className="p-8 text-sm text-slate-500">Loading session...</div>;
  if (!user) return <Navigate to="/login" replace />;
  return <>{children}</>;
};

export const App: React.FC = () => {
  return (
    <QueryClientProvider client={queryClient}>
      <AuthProvider>
        <BrowserRouter>
          <Routes>
            <Route path="/login" element={<LoginPage />} />
            <Route
              path="/"
              element={
                <ProtectedRoute>
                  <AdminLayout />
                </ProtectedRoute>
              }
            >
              <Route index element={<Navigate to="/dashboard" replace />} />
              <Route path="dashboard" element={<PendingModulePage title="Executive Dashboard" endpoint="GET /api/v1/reports/dashboard" description="Connected to authenticated session. Live KPI aggregation will bind once the reporting endpoints are implemented." />} />
              <Route path="organizations" element={<PendingModulePage title="Organizations" endpoint="/api/v1/organizations" description="Organization profile and regulatory settings management." />} />
              <Route path="branches" element={<PendingModulePage title="Branches" endpoint="/api/v1/branches" description="Multi-branch management and branch scoping." />} />
              <Route path="warehouses" element={<PendingModulePage title="Warehouses" endpoint="/api/v1/warehouses" description="Warehouse and cold-chain storage configuration." />} />
              <Route path="users" element={<PendingModulePage title="Users" endpoint="/api/v1/users" description="Central user management and activation." />} />
              <Route path="roles" element={<PendingModulePage title="Roles & Permissions" endpoint="/api/v1/roles" description="RBAC role and PermissionKeys assignment." />} />
              <Route path="products" element={<PendingModulePage title="Product Catalogue" endpoint="/api/v1/products" description="Medicine & non-medicine product catalog." />} />
              <Route path="suppliers" element={<PendingModulePage title="Suppliers" endpoint="/api/v1/suppliers" description="Supplier directory and credit terms." />} />
              <Route path="purchases" element={<PendingModulePage title="Purchase Orders & GRN" endpoint="/api/v1/purchase-orders" description="Procurement orders and goods receiving." />} />
              <Route path="inventory" element={<PendingModulePage title="Inventory & Expiry" endpoint="/api/v1/inventory" description="Central stock balances, movements, and FEFO expiry alerts." />} />
              <Route path="sales" element={<PendingModulePage title="Sales & Payments" endpoint="/api/v1/sales" description="Branch sales ledger, refunds, and cash shifts." />} />
              <Route path="reports" element={<PendingModulePage title="Reports & Analytics" endpoint="/api/v1/reports" description="Financial, sales, and inventory reporting." />} />
              <Route path="audit" element={<PendingModulePage title="Audit Logs" endpoint="/api/v1/audit-logs" description="Immutable security and operational audit trail." />} />
              <Route path="sync" element={<PendingModulePage title="Devices & Synchronization" endpoint="/api/v1/sync" description="Registered desktop terminals, outbox queue, and conflict review." />} />
              <Route path="settings" element={<PendingModulePage title="System Settings" endpoint="/api/v1/settings" description="Tax codes, calendar, and system configuration." />} />
            </Route>
          </Routes>
        </BrowserRouter>
      </AuthProvider>
    </QueryClientProvider>
  );
};

export default App;
