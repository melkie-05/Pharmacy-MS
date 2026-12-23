export interface BranchSummary {
  id: string;
  code: string;
  name: string;
  city: string;
  manager: string;
  devices: number;
  registerCount: number;
  taxProfile: string;
  licenceExpiry: string;
  licenceWarning?: boolean;
  salesEtb: number;
  marginPct: number;
  cashStatus: string;
  cashWarning?: boolean;
  lastSync: string;
  syncStale?: boolean;
  backlog: number;
}

export interface CatalogueItem {
  sku: string;
  product: string;
  generic: string;
  category: string;
  costEtb: number;
  currentEtb: number;
  newEtb: number;
  effective: string;
  status: 'Approved' | 'Pending' | 'Active';
  marginAtNew: number;
}

export interface TransferRecord {
  id: string;
  fromTo: string;
  lines: number;
  requestedBy: string;
  status: 'In transit' | 'Pending approval' | 'Received';
  items: { name: string; qty: number }[];
  stockNote: string;
}

export interface AdminUserRecord {
  id: string;
  name: string;
  username: string;
  role: string;
  branchScope: string;
  lastLogin: string;
  status: 'Active' | 'Locked';
  failedSignIns: number;
  posSale: string;
  refundPolicy: string;
  stockAdjust: string;
}

export interface BranchPnlRow {
  branch: string;
  revenue: number;
  grossProfit: number;
  expenses: number;
  netProfit: number;
}

export const DEMO_BRANCHES: BranchSummary[] = [
  {
    id: 'br-01',
    code: 'BR-01',
    name: 'Bole',
    city: 'Addis Ababa',
    manager: 'Dawit S.',
    devices: 4,
    registerCount: 3,
    taxProfile: 'VAT (15%)',
    licenceExpiry: '30 Jun 2027',
    salesEtb: 142850,
    marginPct: 31.8,
    cashStatus: 'Open',
    lastSync: '2 min',
    backlog: 3
  },
  {
    id: 'br-02',
    code: 'BR-02',
    name: 'Piassa',
    city: 'Addis Ababa',
    manager: 'Hana M.',
    devices: 2,
    registerCount: 2,
    taxProfile: 'VAT',
    licenceExpiry: '15 Jan 2027',
    licenceWarning: true,
    salesEtb: 39450,
    marginPct: 30.6,
    cashStatus: 'Short 10',
    cashWarning: true,
    lastSync: '3 h',
    syncStale: true,
    backlog: 46
  },
  {
    id: 'br-03',
    code: 'BR-03',
    name: 'Adama',
    city: 'Adama',
    manager: 'Kebede L.',
    devices: 3,
    registerCount: 2,
    taxProfile: 'VAT (15%)',
    licenceExpiry: '12 Sep 2027',
    salesEtb: 68200,
    marginPct: 30.9,
    cashStatus: 'Open',
    lastSync: '4 min',
    backlog: 0
  },
  {
    id: 'br-04',
    code: 'BR-04',
    name: 'Hawassa',
    city: 'Hawassa',
    manager: 'Sara W.',
    devices: 2,
    registerCount: 2,
    taxProfile: 'VAT (15%)',
    licenceExpiry: '03 Nov 2027',
    salesEtb: 51300,
    marginPct: 31.5,
    cashStatus: 'Open',
    lastSync: '3 min',
    backlog: 0
  },
  {
    id: 'wh-01',
    code: 'WH-01',
    name: 'Central store',
    city: 'Addis Ababa',
    manager: 'Meron A.',
    devices: 2,
    registerCount: 0,
    taxProfile: 'Exempt / Hub',
    licenceExpiry: '30 Jun 2027',
    salesEtb: 0,
    marginPct: 0,
    cashStatus: 'Warehouse',
    lastSync: '1 min',
    backlog: 0
  }
];

export const DEMO_ALERTS = [
  { id: 'al-1', text: 'Piassa sync is stale', severity: 'warning' as const },
  { id: 'al-2', text: 'BR-02 licence: 24 days', severity: 'warning' as const },
  { id: 'al-3', text: '11 batches near expiry', severity: 'info' as const },
  { id: 'al-4', text: '1 sync conflict', severity: 'danger' as const }
];

export const DEMO_CATALOGUE: CatalogueItem[] = [
  {
    sku: 'SKU-PAR-500',
    product: 'Paracetamol 500',
    generic: 'Acetaminophen 500mg',
    category: 'Analgesics (OTC)',
    costEtb: 1.15,
    currentEtb: 2.0,
    newEtb: 2.2,
    effective: '23 Dec',
    status: 'Approved',
    marginAtNew: 47.7
  },
  {
    sku: 'SKU-MET-850',
    product: 'Metformin 850',
    generic: 'Metformin HCl 850mg',
    category: 'Diabetes (POM)',
    costEtb: 2.8,
    currentEtb: 4.8,
    newEtb: 5.1,
    effective: '01 Jan',
    status: 'Pending',
    marginAtNew: 45.0
  },
  {
    sku: 'SKU-CET-010',
    product: 'Cetirizine 10',
    generic: 'Cetirizine HCl 10mg',
    category: 'Antihistamine (OTC)',
    costEtb: 0.85,
    currentEtb: 1.5,
    newEtb: 1.5,
    effective: '—',
    status: 'Active',
    marginAtNew: 43.3
  },
  {
    sku: 'SKU-AML-005',
    product: 'Amlodipine 5',
    generic: 'Amlodipine Besylate 5mg',
    category: 'Cardiovascular (POM)',
    costEtb: 1.75,
    currentEtb: 3.0,
    newEtb: 3.25,
    effective: '01 Jan',
    status: 'Pending',
    marginAtNew: 46.2
  },
  {
    sku: 'SKU-ORS-001',
    product: 'ORS sachet',
    generic: 'Oral Rehydration Salts',
    category: 'Gastrointestinal (OTC)',
    costEtb: 2.9,
    currentEtb: 5.0,
    newEtb: 5.0,
    effective: '—',
    status: 'Active',
    marginAtNew: 42.0
  }
];

export const DEMO_TRANSFERS: TransferRecord[] = [
  {
    id: 'TR-0087',
    fromTo: 'Central → Piassa',
    lines: 3,
    requestedBy: 'Hana M.',
    status: 'In transit',
    items: [
      { name: 'Paracetamol 500 mg', qty: 2000 },
      { name: 'Metformin 850 mg', qty: 600 },
      { name: 'Cetirizine 10 mg', qty: 250 }
    ],
    stockNote: 'Dispatched with waybill WB-0087'
  },
  {
    id: 'TR-0088',
    fromTo: 'Central → Adama',
    lines: 5,
    requestedBy: 'Kebede L.',
    status: 'Pending approval',
    items: [
      { name: 'Paracetamol', qty: 1500 },
      { name: 'Metformin', qty: 500 },
      { name: 'ORS sachet', qty: 300 }
    ],
    stockNote: 'Source stock: sufficient'
  },
  {
    id: 'TR-0086',
    fromTo: 'Bole → Hawassa',
    lines: 2,
    requestedBy: 'Sara W.',
    status: 'Received',
    items: [
      { name: 'Amoxicillin 500', qty: 800 },
      { name: 'Ibuprofen 400', qty: 1000 }
    ],
    stockNote: 'Received & reconciled'
  },
  {
    id: 'TR-0085',
    fromTo: 'Central → Bole',
    lines: 8,
    requestedBy: 'Dawit S.',
    status: 'Received',
    items: [
      { name: 'Insulin Glargine', qty: 120 },
      { name: 'Azithromycin 500', qty: 500 }
    ],
    stockNote: 'Cold chain verified'
  }
];

export const DEMO_USERS: AdminUserRecord[] = [
  {
    id: 'u-1',
    name: 'Almaz G.',
    username: 'almaz.g',
    role: 'Owner',
    branchScope: 'All',
    lastLogin: '22 Dec 08:00',
    status: 'Active',
    failedSignIns: 0,
    posSale: 'allowed',
    refundPolicy: 'allowed',
    stockAdjust: 'allowed'
  },
  {
    id: 'u-2',
    name: 'Selamawit T.',
    username: 'selam.t',
    role: 'Pharmacist',
    branchScope: 'Bole',
    lastLogin: '22 Dec 08:01',
    status: 'Active',
    failedSignIns: 0,
    posSale: 'allowed',
    refundPolicy: 'needs approval',
    stockAdjust: 'request only'
  },
  {
    id: 'u-3',
    name: 'Abebe K.',
    username: 'abebe.k',
    role: 'Cashier',
    branchScope: 'Bole',
    lastLogin: '22 Dec 08:15',
    status: 'Active',
    failedSignIns: 0,
    posSale: 'allowed',
    refundPolicy: 'needs approval',
    stockAdjust: 'denied'
  },
  {
    id: 'u-4',
    name: 'Meron A.',
    username: 'meron.a',
    role: 'Inventory officer',
    branchScope: 'Central',
    lastLogin: '22 Dec 07:50',
    status: 'Active',
    failedSignIns: 0,
    posSale: 'denied',
    refundPolicy: 'denied',
    stockAdjust: 'allowed'
  },
  {
    id: 'u-5',
    name: 'Tigist H.',
    username: 'tigist.h',
    role: 'Cashier',
    branchScope: 'Adama',
    lastLogin: '20 Dec 17:30',
    status: 'Locked',
    failedSignIns: 5,
    posSale: 'allowed',
    refundPolicy: 'needs approval',
    stockAdjust: 'denied'
  }
];

export const DEMO_PNL: BranchPnlRow[] = [
  { branch: 'Bole', revenue: 2485120, grossProfit: 790270, expenses: 310000, netProfit: 480270 },
  { branch: 'Adama', revenue: 1120400, grossProfit: 339100, expenses: 168000, netProfit: 171100 },
  { branch: 'Hawassa', revenue: 870250, grossProfit: 257350, expenses: 142000, netProfit: 115350 },
  { branch: 'Eliminations', revenue: -96000, grossProfit: 0, expenses: 0, netProfit: 0 },
  { branch: 'Total', revenue: 4379770, grossProfit: 1386720, expenses: 620000, netProfit: 766720 }
];
