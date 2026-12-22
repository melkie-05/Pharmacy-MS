import type { ApiResponse, TokenResponse } from '../types/api';

const BASE_URL = (import.meta.env.VITE_API_BASE_URL as string | undefined) ?? 'https://localhost:7145';
const REQUEST_TIMEOUT_MS = 15000;

let accessToken: string | null = sessionStorage.getItem('pms_access_token');
let refreshToken: string | null = sessionStorage.getItem('pms_refresh_token');
let activeBranchId: string | null = localStorage.getItem('pms_branch_id');

export function setTokens(tokens: { accessToken: string; refreshToken: string } | null) {
  accessToken = tokens?.accessToken ?? null;
  refreshToken = tokens?.refreshToken ?? null;
  if (tokens) {
    sessionStorage.setItem('pms_access_token', tokens.accessToken);
    sessionStorage.setItem('pms_refresh_token', tokens.refreshToken);
  } else {
    sessionStorage.removeItem('pms_access_token');
    sessionStorage.removeItem('pms_refresh_token');
  }
}

export function setActiveBranch(branchId: string | null) {
  activeBranchId = branchId;
  if (branchId) localStorage.setItem('pms_branch_id', branchId);
  else localStorage.removeItem('pms_branch_id');
}

export function getStoredTokens() {
  return { accessToken, refreshToken };
}

export class ApiError extends Error {
  status: number;
  traceId?: string;
  constructor(message: string, status: number, traceId?: string) {
    super(message);
    this.status = status;
    this.traceId = traceId;
  }
}

async function tryRefreshToken(): Promise<boolean> {
  if (!refreshToken) return false;
  const res = await fetch(`${BASE_URL}/api/v1/auth/refresh`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ refreshToken })
  });
  if (!res.ok) {
    setTokens(null);
    return false;
  }
  const payload = (await res.json()) as ApiResponse<TokenResponse>;
  if (!payload.success || !payload.data) {
    setTokens(null);
    return false;
  }
  setTokens({ accessToken: payload.data.accessToken, refreshToken: payload.data.refreshToken });
  return true;
}

export async function apiFetch<T>(path: string, init: RequestInit = {}, retryOn401 = true): Promise<T> {
  const controller = new AbortController();
  const timeout = setTimeout(() => controller.abort(), REQUEST_TIMEOUT_MS);

  try {
    const headers = new Headers(init.headers);
    if (!headers.has('Content-Type') && init.body) {
      headers.set('Content-Type', 'application/json');
    }
    if (accessToken) {
      headers.set('Authorization', `Bearer ${accessToken}`);
    }
    if (activeBranchId) {
      headers.set('X-Branch-Id', activeBranchId);
    }

    const response = await fetch(`${BASE_URL}${path}`, {
      ...init,
      headers,
      signal: controller.signal
    });

    if (response.status === 401 && retryOn401 && refreshToken) {
      const refreshed = await tryRefreshToken();
      if (refreshed) {
        return apiFetch<T>(path, init, false);
      }
    }

    const json = (await response.json().catch(() => null)) as ApiResponse<T> | null;
    if (!response.ok || !json?.success) {
      throw new ApiError(json?.message ?? `Request failed (${response.status})`, response.status, json?.traceId);
    }

    return json.data as T;
  } finally {
    clearTimeout(timeout);
  }
}
