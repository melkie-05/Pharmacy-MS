import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../../stores/authStore';

export const LoginPage: React.FC = () => {
  const { login, enterDemoMode } = useAuth();
  const navigate = useNavigate();
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  const onSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setSubmitting(true);
    try {
      await login(username, password);
      navigate('/dashboard');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Sign in failed.');
    } finally {
      setSubmitting(false);
    }
  };

  const onDemoMode = () => {
    enterDemoMode();
    navigate('/dashboard');
  };

  return (
    <div className="flex min-h-screen items-center justify-center bg-[#F5F7FA] p-4">
      <div className="w-full max-w-md rounded-xl border border-[#D9E2EC] bg-white p-8 shadow-sm">
        <div className="mb-6">
          <div className="inline-flex h-10 w-10 items-center justify-center rounded-lg bg-[#16324F] text-white font-bold text-lg">
            +
          </div>
          <h1 className="mt-3 text-xl font-bold text-[#16324F]">PMS Admin</h1>
          <p className="text-sm text-slate-500">Head-Office &amp; Multi-Branch Administration Portal</p>
        </div>

        {error && (
          <div className="mb-4 rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-sm text-[#B42318]">
            {error}
          </div>
        )}

        <form onSubmit={onSubmit} className="space-y-4">
          <div>
            <label className="mb-1 block text-xs font-semibold text-slate-600">Username</label>
            <input
              type="text"
              required
              placeholder="admin"
              value={username}
              onChange={(e) => setUsername(e.target.value)}
              className="w-full rounded-lg border border-[#D9E2EC] px-3 py-2 text-sm focus:border-[#176B87] focus:outline-none"
            />
          </div>
          <div>
            <label className="mb-1 block text-xs font-semibold text-slate-600">Password</label>
            <input
              type="password"
              required
              placeholder="••••••••"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              className="w-full rounded-lg border border-[#D9E2EC] px-3 py-2 text-sm focus:border-[#176B87] focus:outline-none"
            />
          </div>
          <button
            type="submit"
            disabled={submitting}
            className="w-full rounded-lg bg-[#176B87] px-4 py-2.5 text-sm font-semibold text-white hover:bg-[#12566D] disabled:opacity-60"
          >
            {submitting ? 'Signing in...' : 'Sign In (API)'}
          </button>
        </form>

        <div className="my-4 flex items-center gap-3 text-xs text-slate-400">
          <div className="h-px flex-1 bg-[#D9E2EC]" />
          <span>OR</span>
          <div className="h-px flex-1 bg-[#D9E2EC]" />
        </div>

        <button
          type="button"
          onClick={onDemoMode}
          className="w-full rounded-lg border border-[#D9E2EC] bg-[#F5F7FA] px-4 py-2.5 text-sm font-semibold text-[#16324F] hover:bg-slate-100"
        >
          Open UI Preview (Demonstration Data)
        </button>
      </div>
    </div>
  );
};
