import { Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Alert } from '../../../component/alert/alert';
import { ProductsService } from '../../../services/products/products.service';
import { errorText } from '../../../services/rest/global-rest-service';
import { DURATION_UNITS, PRICE_TYPES, type DurationUnit, type PriceType, type Product, type ProductPlan } from '../../../shared/interfaces/product.interface';
import { formatInr } from '../../../shared/utils/format';

/** Plan form: create a plan for `product`, or edit `plan`. Price and cost are per unit (INR) for one plan term. */
@Component({
  selector: 'app-product-plans-form',
  imports: [FormsModule, RouterLink, Alert],
  templateUrl: './product-plans-form.component.html',
})
export class ProductPlansForm implements OnInit {
  readonly product = input.required<Product>();
  readonly plan = input<ProductPlan>();
  /** Emits the plan name after saving. */
  readonly saved = output<string>();
  private readonly service = inject(ProductsService);
  protected readonly units = DURATION_UNITS;
  name = '';
  description = '';
  includedItemTitle = '';
  includedItemDescription = '';
  includedItemQuantity: number | null = null;
  durationUnit: DurationUnit = 'Year';
  durationCount = 1;
  sortOrder = 0;
  active = true;
  readonly price = signal<number | null>(null);
  /** How the plan is priced; base + extra: the price covers the first includedUnits units, each unit above costs extraUnitPrice. */
  protected readonly priceTypes = PRICE_TYPES;
  readonly priceType = signal<PriceType>('Fixed');
  readonly priceTypeHint = computed(() => PRICE_TYPES.find((t) => t.value === this.priceType())?.hint ?? '');
  includedUnits: number | null = null;
  extraUnitPrice: number | null = null;
  extraUnitCost: number | null = 0;
  readonly cost = signal<number | null>(null);
  readonly error = signal<string | null>(null);
  readonly busy = signal(false);

  /** Live margin preview while typing price and cost. */
  readonly margin = computed(() => {
    const price = this.price();
    const cost = this.cost();
    if (price === null || cost === null || `${price}` === '' || `${cost}` === '') return null;
    const value = Number(price) - Number(cost);
    return { value, text: formatInr(value), percent: Number(price) > 0 ? ((value / Number(price)) * 100).toFixed(1) : null };
  });

  ngOnInit(): void {
    const p = this.plan();
    if (p) {
      this.name = p.name;
      this.description = p.description ?? '';
      this.includedItemTitle = p.includedItemTitle ?? '';
      this.includedItemDescription = p.includedItemDescription ?? '';
      this.includedItemQuantity = p.includedItemQuantity;
      this.durationUnit = p.durationUnit;
      this.durationCount = p.durationCount;
      this.price.set(p.price);
      this.priceType.set(p.priceType ?? (p.hasSeatPrices ? 'SeatRanges' : p.includedUnits ? 'BasePlusExtra' : p.price === 0 ? 'Open' : 'Fixed'));
      this.includedUnits = p.includedUnits ?? null;
      this.extraUnitPrice = p.extraUnitPrice ?? null;
      this.extraUnitCost = p.extraUnitCost ?? 0;
      this.cost.set(p.cost);
      this.sortOrder = p.sortOrder;
      this.active = p.isActive;
    }
  }

  async submit(): Promise<void> {
    this.error.set(null);
    this.busy.set(true);
    try {
      const data = {
        name: this.name,
        description: this.description || undefined,
        durationUnit: this.durationUnit,
        durationCount: Number(this.durationCount) || 0,
        price: this.priceType() === 'Open' ? 0 : Number(this.price()),
        priceType: this.priceType(),
        cost: Number(this.cost()),
        sortOrder: Number(this.sortOrder) || 0,
        includedItemTitle: this.includedItemTitle.trim() || undefined,
        includedItemDescription: this.includedItemDescription.trim() || undefined,
        includedItemQuantity: this.includedItemQuantity === null || `${this.includedItemQuantity}` === '' ? undefined : Number(this.includedItemQuantity),
        includedUnits: this.priceType() === 'BasePlusExtra' ? Number(this.includedUnits) || 0 : null,
        extraUnitPrice: this.priceType() === 'BasePlusExtra' ? Number(this.extraUnitPrice) : null,
        extraUnitCost: this.priceType() === 'BasePlusExtra' ? Number(this.extraUnitCost) || 0 : null,
      };
      const p = this.plan();
      if (p) await this.service.updatePlan(p.id, { ...data, isActive: this.active });
      else await this.service.createPlan(this.product().id, data);
      this.saved.emit(this.name);
    } catch (err) {
      this.error.set(errorText(err));
    } finally {
      this.busy.set(false);
    }
  }
}
