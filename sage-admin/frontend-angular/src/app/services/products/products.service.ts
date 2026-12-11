import { Injectable, inject } from '@angular/core';
import { GlobalRestService } from '../rest/global-rest-service';
import type { DurationUnit, PlanSeatPriceYear, PriceType, Product, ProductCategory, ProductModule, ProductOptions, ProductPlan, ProductWordingSection, SeatPriceRange, ProductLogo } from '../../shared/interfaces/product.interface';

export interface PlanInput {
  name: string;
  description?: string;
  durationUnit: DurationUnit;
  durationCount: number;
  price: number;
  cost: number;
  sortOrder: number;
  includedItemTitle?: string;
  includedItemDescription?: string;
  includedItemQuantity?: number;
  /** Base + extra price: price covers this many units; each extra unit costs extraUnitPrice. */
  includedUnits?: number | null;
  extraUnitPrice?: number | null;
  extraUnitCost?: number | null;
  /** Fixed | SeatRanges | Open | BasePlusExtra. */
  priceType?: PriceType;
}

/** /api/admin/products — categories, products and plans (price list). */
@Injectable({ providedIn: 'root' })
export class ProductsService {
  private readonly rest = inject(GlobalRestService);
  private readonly base = '/api/admin/products';

  catalog = (includeInactive: boolean) => this.rest.get<ProductCategory[]>(`${this.base}/catalog?includeInactive=${includeInactive}`);
  createCategory = (data: { code: string; name: string; description?: string; sortOrder: number }) => this.rest.post<ProductCategory>(`${this.base}/categories`, data);
  updateCategory = (id: number, data: { name: string; description?: string; sortOrder: number; isActive: boolean }) =>
    this.rest.put<ProductCategory>(`${this.base}/categories/${id}`, data);
  /** The product form's drop-downs: solution areas and distributors. */
  options = () => this.rest.get<ProductOptions>(`${this.base}/options`);
  createProduct = (data: { categoryId: number; code: string; name: string; description?: string; sortOrder: number; unitName?: string; solutionAreaId?: number | null; distributorId?: number | null }) =>
    this.rest.post<Product>(this.base, data);
  updateProduct = (id: number, data: { categoryId: number; name: string; description?: string; sortOrder: number; isActive: boolean; unitName?: string; solutionAreaId?: number | null; distributorId?: number | null }) =>
    this.rest.put<Product>(`${this.base}/${id}`, data);
  /** Module / Solutions of a product (DDL 037). */
  createModule = (productId: number, data: { name: string; sortOrder: number }) => this.rest.post<ProductModule>(`${this.base}/${productId}/modules`, data);
  updateModule = (productId: number, id: number, data: { name: string; sortOrder: number; isActive: boolean }) =>
    this.rest.put<ProductModule>(`${this.base}/${productId}/modules/${id}`, data);
  /** A product's own order form wording (empty sections use the general text of Settings). */
  wording = (productId: number) => this.rest.get<ProductWordingSection[]>(`${this.base}/${productId}/wording`);
  saveWording = (productId: number, values: Record<string, string>) => this.rest.put<ProductWordingSection[]>(`${this.base}/${productId}/wording`, { values });
  /** Logos of a product or, with module = true, of a module: the PNG as base64 and the saved file's path (e.g. product-12.png). */
  logo = (id: number, module = false) => this.rest.get<ProductLogo>(`${this.base}/${module ? 'modules/' : ''}${id}/logo`);
  setLogo = (id: number, data: string, module = false) => this.rest.put<ProductLogo>(`${this.base}/${module ? 'modules/' : ''}${id}/logo`, { data });
  removeLogo = (id: number, module = false) => this.rest.delete<null>(`${this.base}/${module ? 'modules/' : ''}${id}/logo`);
  createPlan = (productId: number, data: PlanInput) => this.rest.post<ProductPlan>(`${this.base}/${productId}/plans`, data);
  updatePlan = (id: number, data: PlanInput & { isActive: boolean }) => this.rest.put<ProductPlan>(`${this.base}/plans/${id}`, data);
  /** A plan's seat prices by financial year, newest first. */
  seatPrices = (planId: number) => this.rest.get<PlanSeatPriceYear[]>(`${this.base}/plans/${planId}/seat-prices`);
  /** Replaces all seat ranges of one financial year (empty list removes the year). */
  saveSeatPrices = (planId: number, fiscalYear: number, ranges: SeatPriceRange[]) =>
    this.rest.put<PlanSeatPriceYear>(`${this.base}/plans/${planId}/seat-prices/${fiscalYear}`, { ranges });

  /** There are no single-item endpoints: find items in the full catalog (it is small). */
  async findCategory(id: number): Promise<ProductCategory | undefined> {
    return (await this.catalog(true)).find((c) => c.id === id);
  }

  async findProduct(id: number): Promise<Product | undefined> {
    return (await this.catalog(true)).flatMap((c) => c.products).find((p) => p.id === id);
  }

  async findPlan(id: number): Promise<{ product: Product; plan: ProductPlan } | undefined> {
    for (const product of (await this.catalog(true)).flatMap((c) => c.products)) {
      const plan = product.plans.find((p) => p.id === id);
      if (plan) return { product, plan };
    }
    return undefined;
  }
}
