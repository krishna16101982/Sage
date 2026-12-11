/** Mirrors the User API's catalog: active categories > products > plans that can be sold. Amounts are INR. */
export type DurationUnit = 'Month' | 'Quarter' | 'Year';
export const DURATION_UNITS: DurationUnit[] = ['Month', 'Quarter', 'Year'];

export interface CatalogPlan {
  id: number;
  name: string;
  description: string | null;
  durationUnit: DurationUnit;
  durationCount: number;
  /** Optional item that comes with the plan, printed on the order form (e.g. "Sales Navigator Team Link Extend Seat"). */
  includedItemTitle: string | null;
  /** May use {paidMonths}, {freeMonths}, {totalMonths} and {seats}. */
  includedItemDescription: string | null;
  /** Standard quantity of the included item (e.g. 1000). */
  includedItemQuantity: number | null;
  /** List price per unit for one plan term. */
  price: number;
  /** Base + extra price: price covers this many units; each unit above costs extraUnitPrice. Null = per unit. */
  includedUnits?: number | null;
  extraUnitPrice?: number | null;
  /** Fixed | SeatRanges | Open (the seller enters the price) | BasePlusExtra. */
  priceType?: 'Fixed' | 'SeatRanges' | 'Open' | 'BasePlusExtra';
  /** Cost per unit for one plan term. */
  cost: number;
  /** Priced by seat range per financial year (then price/cost above are not used on the order form). */
  hasSeatPrices: boolean;
  /** The financial year seatPrices are for (2027 = FY27 = Apr 2026 to Mar 2027); null when the plan has no seat prices. */
  priceFiscalYear: number | null;
  /** This financial year's seat ranges (empty when none are set for this year yet). */
  seatPrices: CatalogSeatPrice[];
}

/** One seat range: every seat of an order in this range costs `price` (per seat, one plan term). */
export interface CatalogSeatPrice {
  minSeats: number;
  /** null = "and above". */
  maxSeats: number | null;
  price: number;
  cost: number;
}

export interface CatalogProduct {
  id: number;
  code: string;
  name: string;
  description: string | null;
  plans: CatalogPlan[];
  /** Module / Solutions: when there are any, the order form asks for one. The plans are the product's. */
  modules: CatalogModule[];
  /** What it is counted in, singular (e.g. Employee); null = Seat. */
  unitName?: string | null;
  /** Cyber Security products: the solution area (e.g. Endpoint Security). */
  solutionArea?: string | null;
  /** The distributor ("Disti", e.g. iValue). */
  distributor?: string | null;
  /** The product's own standard order form wording; missing / empty sections use the general text. */
  wording?: Partial<Record<'signReturnLine' | 'signReturnInstruction' | 'orderNotes' | 'freeMonthNote' | 'taxInformation' | 'signatureClauses' | 'footer', string | null>> | null;
}

/** A Module / Solution of a product, e.g. Freshworks "IT Service". */
export interface CatalogModule {
  id: number;
  name: string;
}

/** Company rules for recording a sale (Admin Panel > Settings). */
export interface SalesRules {
  /** Largest discount allowed, in % of the list amount (100 = no limit). */
  maxDiscountPercent: number;
  /** How many days in the past a start date may be. */
  maxBackdateDays: number;
  saleNumberPrefix: string;
}

export interface CatalogCategory {
  id: number;
  code: string;
  name: string;
  products: CatalogProduct[];
}
