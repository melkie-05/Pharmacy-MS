import React, { createContext, useContext, useEffect, useState } from 'react';
import { apiFetch, getStoredTokens, setActiveBranch, setTokens } from '../api/client';
import type { TokenResponse, UserSessionDto } from '../types/api';

interface AuthContextValue {
  user: UserSessionDto | null;
  isLoading: boolean;
  branchId: string | null;
  setBranchId: (id: string | null) => void;
  login: (username: string, password: string) => Promise<void>;
  logout: () => Promise<void>;
  hasPermission: (key: string) => boolean;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [user, setUser] = useState<UserSessionDto | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [branchId, setBranchState] = useState<string | null>(localStorage.getItem('pms_branch_id'));

  useEffect(() => {
    const { accessToken } = getStoredTokens();
    if (!accessToken) {
      setIsLoading(false);
      return;
    }

    apiFetch<UserSessionDto>('/api/v1/auth/me')
      .then((me) => setUser(me))
      .catch(() => setTokens(null))
      .finally(() => setIsLoading(false));
  }, []);

  const setBranchId = (id: string | null) => {
    setActiveBranch(id);
    setBranchState(id);
  };

  const login = async (username: string, password: string) => {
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

  const logout = async () => {
    const { refreshToken } = getStoredTokens();
    if (refreshToken) {
      await apiFetch('/api/v1/auth/logout', {
        method: 'POST',
        body: JSON.stringify({ refreshToken })
      }).catch(() => undefined);
    }
    setTokens(null);
    setUser(null);
  };

  const hasPermission = (key: string) =>
    Boolean(user?.permissions.some((p) => p.toLowerCase() === key.toLowerCase()));

  return (
    <AuthContext.Provider value={{ user, isLoading, branchId, setBranchId, login, logout, hasPermission }}>
      {children}
    </AuthContext.Provider>
  );
};

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider');
  return ctx;
}
