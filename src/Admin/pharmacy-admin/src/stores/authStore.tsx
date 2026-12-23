import React, { createContext, useContext, useEffect, useState } from 'react';
import { apiFetch, getStoredTokens, setActiveBranch, setTokens } from '../api/client';
import type { TokenResponse, UserSessionDto } from '../types/api';

interface AuthContextValue {
  user: UserSessionDto | null;
  isDemoMode: boolean;
  isLoading: boolean;
  branchId: string | null;
  setBranchId: (id: string | null) => void;
  login: (username: string, password: string) => Promise<void>;
  enterDemoMode: () => void;
  logout: () => Promise<void>;
  hasPermission: (key: string) => boolean;
}

const DEMO_OWNER_SESSION: UserSessionDto = {
  userId: 'demo-owner',
  username: 'almaz.g',
  fullName: 'Almaz G. (Owner)',
  email: 'almaz@merkezpharma.et',
  mustChangePassword: false,
  defaultBranchId: 'br-01',
  roles: ['Owner'],
  permissions: ['*']
};

const AuthContext = createContext<AuthContextValue | null>(null);

export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [user, setUser] = useState<UserSessionDto | null>(() =>
    sessionStorage.getItem('pms_demo_mode') === '1' ? DEMO_OWNER_SESSION : null
  );
  const [isDemoMode, setIsDemoMode] = useState(() => sessionStorage.getItem('pms_demo_mode') === '1');
  const [isLoading, setIsLoading] = useState(() => sessionStorage.getItem('pms_demo_mode') !== '1');
  const [branchId, setBranchState] = useState<string | null>(localStorage.getItem('pms_branch_id'));

  useEffect(() => {
    if (isDemoMode) {
      setIsLoading(false);
      return;
    }

    const { accessToken } = getStoredTokens();
    if (!accessToken) {
      setIsLoading(false);
      return;
    }

    apiFetch<UserSessionDto>('/api/v1/auth/me')
      .then((me) => setUser(me))
      .catch(() => setTokens(null))
      .finally(() => setIsLoading(false));
  }, [isDemoMode]);

  const setBranchId = (id: string | null) => {
    setActiveBranch(id);
    setBranchState(id);
  };

  const login = async (username: string, password: string) => {
    sessionStorage.removeItem('pms_demo_mode');
    setIsDemoMode(false);
    const res = await apiFetch<TokenResponse>(
      '/api/v1/auth/login',
      {
        method: 'POST',
        body: JSON.stringify({ username, password })
      },
      false
    );
    setTokens({ accessToken: res.accessToken, refreshToken: res.refreshToken });
    setUser(res.user);
    if (res.user.defaultBranchId && !branchId) {
      setBranchId(res.user.defaultBranchId);
    }
  };

  const enterDemoMode = () => {
    sessionStorage.setItem('pms_demo_mode', '1');
    setIsDemoMode(true);
    setUser(DEMO_OWNER_SESSION);
    if (!branchId) setBranchId('br-01');
  };

  const logout = async () => {
    if (!isDemoMode) {
      const { refreshToken } = getStoredTokens();
      if (refreshToken) {
        await apiFetch('/api/v1/auth/logout', {
          method: 'POST',
          body: JSON.stringify({ refreshToken })
        }).catch(() => undefined);
      }
    }
    sessionStorage.removeItem('pms_demo_mode');
    setIsDemoMode(false);
    setTokens(null);
    setUser(null);
  };

  const hasPermission = (key: string) =>
    Boolean(
      user?.permissions.some((p) => p === '*' || p.toLowerCase() === key.toLowerCase())
    );

  return (
    <AuthContext.Provider
      value={{ user, isDemoMode, isLoading, branchId, setBranchId, login, enterDemoMode, logout, hasPermission }}
    >
      {children}
    </AuthContext.Provider>
  );
};

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider');
  return ctx;
}
