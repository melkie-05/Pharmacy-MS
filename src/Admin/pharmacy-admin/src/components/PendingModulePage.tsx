import React from 'react';
import { Clock } from 'lucide-react';

interface PendingModulePageProps {
  title: string;
  endpoint: string;
  description: string;
}

export const PendingModulePage: React.FC<PendingModulePageProps> = ({ title, endpoint, description }) => {
  return (
    <div className="rounded-xl border border-slate-200 bg-white p-8 shadow-sm">
      <div className="flex items-start gap-4">
        <div className="flex h-11 w-11 items-center justify-center rounded-lg bg-teal-soft text-teal">
          <Clock className="h-5 w-5" />
        </div>
        <div>
          <span className="inline-flex rounded-full bg-amber-100 px-2.5 py-0.5 text-xs font-semibold text-amber-800">
            API Endpoint Pending
          </span>
          <h2 className="mt-2 text-lg font-semibold text-navy">{title}</h2>
          <p className="mt-1 text-sm text-slate-600">{description}</p>
          <p className="mt-3 text-xs font-mono text-slate-500">Planned Route: {endpoint}</p>
        </div>
      </div>
    </div>
  );
};
