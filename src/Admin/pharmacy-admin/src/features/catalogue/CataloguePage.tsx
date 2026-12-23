import React, { useState } from 'react';
import { X } from 'lucide-react';
import { CatalogueItem, DEMO_CATALOGUE } from '../../data/demoData';

export const CataloguePage: React.FC = () => {
  const [items, setItems] = useState<CatalogueItem[]>(DEMO_CATALOGUE);
  const [selected, setSelected] = useState<CatalogueItem>(DEMO_CATALOGUE[1]); // Metformin 850
  const [addOpen, setAddOpen] = useState(false);
  const [newSku, setNewSku] = useState('');
  const [newName, setNewName] = useState('');
  const [newCost, setNewCost] = useState('5.00');
  const [newPrice, setNewPrice] = useState('8.50');

  const approvePrice = () => {
    setItems((prev) =>
      prev.map((it) =>
        it.sku === selected.sku ? { ...it, currentEtb: it.newEtb, status: 'Approved' } : it
      )
    );
    setSelected((prev) => ({ ...prev, currentEtb: prev.newEtb, status: 'Approved' }));
  };

  const addProduct = (e: React.FormEvent) => {
    e.preventDefault();
    if (!newSku.trim() || !newName.trim()) return;
    const cost = Number(newCost) || 0;
    const price = Number(newPrice) || 0;
    const created: CatalogueItem = {
      sku: newSku.trim().toUpperCase(),
      product: newName.trim(),
      generic: newName.trim(),
      category: 'General',
      costEtb: cost,
      currentEtb: price,
      newEtb: price,
      effective: '—',
      status: 'Active',
      marginAtNew: price > 0 ? Math.round(((price - cost) / price) * 1000) / 10 : 0
    };
    setItems((prev) => [created, ...prev]);
    setSelected(created);
    setNewSku('');
    setNewName('');
    setAddOpen(false);
  };

  const awaitingCount = items.filter((i) => i.status === 'Pending').length;

  return (
    <div className="space-y-5">
      <h1 className="text-2xl font-bold text-[#16324F]">Central catalogue and prices</h1>

      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
          <div className="text-sm text-slate-500">Products</div>
          <div className="mt-2 text-2xl font-bold text-[#16324F]">{(1477 + items.length).toLocaleString()}</div>
        </div>
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
          <div className="text-sm text-slate-500">Price changes</div>
          <div className="mt-2 text-2xl font-bold text-[#16324F]">12</div>
        </div>
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
          <div className="text-sm text-slate-500">Awaiting approval</div>
          <div className="mt-2 text-2xl font-bold text-[#16324F]">{awaitingCount}</div>
        </div>
        <div className="rounded-xl border border-[#D9E2EC] bg-white p-5">
          <div className="text-sm text-slate-500">Inactive</div>
          <div className="mt-2 text-2xl font-bold text-[#16324F]">37</div>
        </div>
      </div>

      <div className="grid grid-cols-1 gap-5 lg:grid-cols-12">
        <div className="lg:col-span-8 rounded-xl border border-[#D9E2EC] bg-white p-5 overflow-x-auto">
          <table className="w-full min-w-[620px] text-left text-sm">
            <thead>
              <tr className="border-b border-[#D9E2EC] bg-[#EEF3F8] text-xs font-semibold text-[#16324F]">
                <th className="px-4 py-3 rounded-tl-lg">SKU</th>
                <th className="px-4 py-3">Product</th>
                <th className="px-4 py-3">Current ETB</th>
                <th className="px-4 py-3">New ETB</th>
                <th className="px-4 py-3">Effective</th>
                <th className="px-4 py-3 rounded-tr-lg">Status</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-[#D9E2EC]">
              {items.map((item) => {
                const isSelected = selected.sku === item.sku;
                return (
                  <tr
                    key={item.sku}
                    onClick={() => setSelected(item)}
                    className={`cursor-pointer ${isSelected ? 'bg-[#E6F4F8]' : 'hover:bg-slate-50'}`}
                  >
                    <td className="px-4 py-3.5 font-mono text-xs text-[#16324F]">{item.sku}</td>
                    <td className="px-4 py-3.5 font-medium text-[#16324F]">{item.product}</td>
                    <td className="px-4 py-3.5 tabular-nums">{item.currentEtb.toFixed(2)}</td>
                    <td className="px-4 py-3.5 tabular-nums">{item.newEtb.toFixed(2)}</td>
                    <td className="px-4 py-3.5">{item.effective}</td>
                    <td className="px-4 py-3.5">
                      <span
                        className={`font-medium ${
                          item.status === 'Pending'
                            ? 'text-[#B7791F]'
                            : item.status === 'Approved'
                              ? 'text-[#16845B]'
                              : 'text-[#16324F]'
                        }`}
                      >
                        {item.status}
                      </span>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>

        {/* Right Inspector */}
        <div className="lg:col-span-4 rounded-xl border border-[#D9E2EC] bg-white p-5 flex flex-col justify-between">
          <div>
            <h2 className="text-base font-bold text-[#16324F]">Selected: {selected.product}</h2>
            <div className="mt-4 space-y-2.5 text-sm text-slate-700">
              <div>Cost: {selected.costEtb.toFixed(2)} ETB</div>
              <div>Margin at new price: {selected.marginAtNew}%</div>
              <div>Applies to: all branches</div>
              <div>Past sales keep old price</div>
            </div>
          </div>

          <div className="mt-8 space-y-2.5">
            <button
              type="button"
              onClick={() => setAddOpen(true)}
              className="w-full rounded-lg bg-[#176B87] px-4 py-2.5 text-left text-sm font-semibold text-white hover:bg-[#12566D]"
            >
              Add product
            </button>
            <button
              type="button"
              onClick={approvePrice}
              className="w-full rounded-lg bg-[#176B87] px-4 py-2.5 text-left text-sm font-semibold text-white hover:bg-[#12566D]"
            >
              Approve price
            </button>
          </div>
        </div>
      </div>

      {addOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4">
          <form onSubmit={addProduct} className="w-full max-w-md rounded-xl border border-[#D9E2EC] bg-white p-6 shadow-xl space-y-4">
            <div className="flex items-center justify-between border-b border-[#D9E2EC] pb-3">
              <h3 className="text-lg font-bold text-[#16324F]">Add Central Product</h3>
              <button type="button" onClick={() => setAddOpen(false)} className="text-slate-500">
                <X className="h-5 w-5" />
              </button>
            </div>
            <div>
              <label className="mb-1 block text-xs font-semibold text-slate-600">SKU *</label>
              <input
                type="text"
                required
                placeholder="SKU-IBU-400"
                value={newSku}
                onChange={(e) => setNewSku(e.target.value)}
                className="w-full rounded-lg border border-[#D9E2EC] px-3 py-2 text-sm"
              />
            </div>
            <div>
              <label className="mb-1 block text-xs font-semibold text-slate-600">Product Name *</label>
              <input
                type="text"
                required
                placeholder="Ibuprofen 400mg"
                value={newName}
                onChange={(e) => setNewName(e.target.value)}
                className="w-full rounded-lg border border-[#D9E2EC] px-3 py-2 text-sm"
              />
            </div>
            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="mb-1 block text-xs font-semibold text-slate-600">Cost (ETB)</label>
                <input type="number" step="0.01" value={newCost} onChange={(e) => setNewCost(e.target.value)} className="w-full rounded-lg border border-[#D9E2EC] px-3 py-2 text-sm" />
              </div>
              <div>
                <label className="mb-1 block text-xs font-semibold text-slate-600">Retail (ETB)</label>
                <input type="number" step="0.01" value={newPrice} onChange={(e) => setNewPrice(e.target.value)} className="w-full rounded-lg border border-[#D9E2EC] px-3 py-2 text-sm" />
              </div>
            </div>
            <button type="submit" className="w-full rounded-lg bg-[#176B87] px-4 py-2 text-sm font-semibold text-white">
              Save Product
            </button>
          </form>
        </div>
      )}
    </div>
  );
};
