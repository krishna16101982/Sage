/** Mirrors the API's ProductCategoryDto / ProductDto / ProductPlanDto. Amounts are INR. */
export type DurationUnit = "Month" | "Quarter" | "Year";
export const DURATION_UNITS: DurationUnit[] = ["Month", "Quarter", "Year"];

export interface ProductPlan {
  id: number;
  productId: number;
  name: string;
  description: string | null;
  durationUnit: DurationUnit;
  durationCount: number;
  price: number;
  cost: number;
  sortOrder: number;
  isActive: boolean;
  /** Optional item that comes with the plan, printed on the order form (e.g. "Sales Navigator Team Link Extend Seat"). */
  includedItemTitle: string | null;
  /** May use {paidMonths}, {freeMonths}, {totalMonths} and {seats}. */
  includedItemDescription: string | null;
  /** Standard quantity of the included item on an order (e.g. 1000). */
  includedItemQuantity: number | null;
  /** Base + extra price (e.g. greytHR Growth): the price covers this many units; null = a normal per-unit price. */
  includedUnits: number | null;
  /** Price / cost of each unit above includedUnits, for one plan term. */
  extraUnitPrice: number | null;
  extraUnitCost: number | null;
  /** How the plan is priced. */
  priceType: PriceType;
  /** Priced by seat range per financial year; price/cost above are then only a fallback. */
  hasSeatPrices: boolean;
}

/** One seat range: every seat of an order in this range costs `price` (per seat, one plan term). */
export interface SeatPriceRange {
  minSeats: number;
  /** null = "and above". */
  maxSeats: number | null;
  price: number;
  /** null = the plan's own cost. */
  cost: number | null;
}

/** A plan's seat ranges for one Indian financial year: 2027 = FY27 = Apr 2026 to Mar 2027. */
export interface PlanSeatPriceYear {
  fiscalYear: number;
  ranges: SeatPriceRange[];
}

/** GET /api/admin/products/options: the product form's drop-downs (inactive values too, marked). */
export interface ProductListOption {
  id: number;
  name: string;
  isActive: boolean;
}

export interface ProductOptions {
  solutionAreas: ProductListOption[];
  distributors: ProductListOption[];
}

export interface Product {
  id: number;
  categoryId: number;
  code: string;
  name: string;
  description: string | null;
  sortOrder: number;
  isActive: boolean;
  /** What it is counted in on the order form, singular (e.g. Employee); null = Seat. */
  unitName: string | null;
  /** Cyber Security: the solution area (Settings > Lists > Solution area); null = none. */
  solutionAreaId: number | null;
  solutionAreaName: string | null;
  /** The distributor ("Disti", Settings > Lists > Distributor); null = none. */
  distributorId: number | null;
  distributorName: string | null;
  /** A logo is uploaded (printed on the order form PDF / Word); logoVersion changes with it. */
  hasLogo: boolean;
  /** The logo file, relative to the API's logo folder (e.g. product-12.png). */
  logoPath: string | null;
  logoVersion: string | null;
  plans: ProductPlan[];
  /** Module / Solutions: chosen and shown on orders; the plans are the product's. */
  modules: ProductModule[];
}

/** A product's Module / Solution, e.g. Freshworks "IT Service". */
export interface ProductModule {
  id: number;
  productId: number;
  name: string;
  sortOrder: number;
  isActive: boolean;
  /** Its own logo (else the product's is printed). */
  hasLogo: boolean;
  logoVersion: string | null;
}

export interface ProductCategory {
  id: number;
  code: string;
  name: string;
  description: string | null;
  sortOrder: number;
  isActive: boolean;
  products: Product[];
}

/** How a plan is priced (each product's price list can work differently). */
export type PriceType = 'Fixed' | 'SeatRanges' | 'Open' | 'BasePlusExtra';
export const PRICE_TYPES: { value: PriceType; label: string; hint: string }[] = [
  { value: 'Fixed', label: 'Fixed price per unit', hint: 'One price per seat / user for one plan term (e.g. Freshworks Growth Rs. 749 per user per month).' },
  { value: 'SeatRanges', label: 'Seat ranges (per financial year)', hint: 'The price per seat depends on how many seats; set the ranges with "Seat prices" after saving (e.g. LinkedIn).' },
  { value: 'Open', label: 'No fixed price (seller enters it)', hint: 'The seller types the price on the order form (e.g. Zoho from Pre-Sales, greytHR Premium custom price).' },
  { value: 'BasePlusExtra', label: 'Base + extra', hint: 'A price for the first units plus a price for each additional unit (e.g. greytHR Growth Rs. 4,495 for 50 + Rs. 85 each).' },
];

/** One section of a product's own order form wording; value null = the general text (standard) is used. */
export interface ProductWordingSection {
  key: string;
  label: string;
  value: string | null;
  standard: string | null;
}

/** A product's or module's logo: the PNG as base64 and the saved file's path (null for one kept in the database). */
export interface ProductLogo {
  data: string;
  path: string | null;
}
