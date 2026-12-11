import { Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Alert } from '../../../component/alert/alert';
import { ProductsService } from '../../../services/products/products.service';
import { errorText } from '../../../services/rest/global-rest-service';
import type { Product, ProductCategory, ProductListOption, ProductOptions } from '../../../shared/interfaces/product.interface';

const MAX_LOGO_BYTES = 1024 * 1024;

/**
 * Product form: create a product in `categoryId`, or edit `product` (which may move to another active category).
 * The logo printed on the order form PDF / Word is chosen here too and saved with the product (the API keeps the PNG as a
 * file in its logo folder and the file's path in the database).
 */
@Component({
  selector: 'app-products-form',
  imports: [FormsModule, RouterLink, Alert],
  templateUrl: './products-form.component.html',
})
export class ProductsForm implements OnInit {
  readonly product = input<Product>();
  readonly categoryId = input<number>(0);
  readonly categories = input.required<ProductCategory[]>();
  /** Emits the product name after saving. */
  readonly saved = output<string>();
  private readonly service = inject(ProductsService);
  categoryIdValue = 0;
  code = '';
  name = '';
  description = '';
  unitName = '';
  /** Cyber Security: solution area and distributor ("Disti"); null = none. */
  solutionAreaId: number | null = null;
  distributorId: number | null = null;
  readonly options = signal<ProductOptions>({ solutionAreas: [], distributors: [] });
  sortOrder = 0;
  active = true;
  readonly error = signal<string | null>(null);
  readonly busy = signal(false);
  /** What the logo box shows: the saved logo or the PNG just picked (data: URL). */
  readonly logoSrc = signal<string | null>(null);
  /** Where the saved logo file is (e.g. product-12.png). */
  readonly logoPath = signal<string | null>(null);
  /** Done on save: a new PNG (base64) or 'remove'. */
  private logoChange: { data: string } | 'remove' | null = null;
  /** A product created by an earlier try whose logo failed: saving again edits it instead of adding it twice. */
  private createdId: number | null = null;
  /** Active categories, plus the current one even if it is inactive. */
  readonly categoryOptions = computed(() => this.categories().filter((c) => c.isActive || c.id === (this.product()?.categoryId ?? this.categoryId())));

  /** Active values, plus the product's current one even if it was turned off. */
  usable(list: ProductListOption[], current: number | null | undefined): ProductListOption[] {
    return list.filter((o) => o.isActive || o.id === current);
  }

  async ngOnInit(): Promise<void> {
    this.service.options().then((o) => this.options.set(o), () => this.error.set('The solution area and distributor lists could not be loaded.'));
    const p = this.product();
    this.categoryIdValue = p?.categoryId ?? (this.categoryId() || this.categoryOptions()[0]?.id || 0);
    if (p) {
      this.code = p.code;
      this.name = p.name;
      this.description = p.description ?? '';
      this.unitName = p.unitName ?? '';
      this.solutionAreaId = p.solutionAreaId;
      this.distributorId = p.distributorId;
      this.sortOrder = p.sortOrder;
      this.active = p.isActive;
      if (p.hasLogo) {
        try {
          const logo = await this.service.logo(p.id);
          this.logoSrc.set(`data:image/png;base64,${logo.data}`);
          this.logoPath.set(logo.path ?? null);
        } catch {
          // Not readable (e.g. the file is missing): the box shows no logo.
        }
      }
    }
  }

  /** A PNG picked: shown at once, saved with the product. */
  async pickLogo(event: Event): Promise<void> {
    const inputEl = event.target as HTMLInputElement;
    const file = inputEl.files?.[0];
    inputEl.value = '';
    if (!file) return;
    this.error.set(null);
    if (file.type !== 'image/png') return this.error.set('The logo must be a PNG file.');
    if (file.size > MAX_LOGO_BYTES) return this.error.set('The logo must be at most 1 MB.');
    const dataUrl = await new Promise<string>((resolve, reject) => {
      const reader = new FileReader();
      reader.onload = () => resolve(String(reader.result));
      reader.onerror = () => reject(reader.error);
      reader.readAsDataURL(file);
    });
    this.logoSrc.set(dataUrl);
    this.logoChange = { data: dataUrl.split(',')[1] ?? '' };
  }

  /** No logo: a saved one is removed on save. */
  removeLogo(): void {
    this.logoSrc.set(null);
    this.logoChange = this.product()?.hasLogo ? 'remove' : null;
  }

  async submit(): Promise<void> {
    this.error.set(null);
    this.busy.set(true);
    try {
      const p = this.product();
      const base = { categoryId: this.categoryIdValue, name: this.name, description: this.description || undefined, unitName: this.unitName.trim() || undefined, sortOrder: Number(this.sortOrder) || 0,
        solutionAreaId: this.solutionAreaId, distributorId: this.distributorId };
      let id: number;
      if (p) {
        await this.service.updateProduct(p.id, { ...base, isActive: this.active });
        id = p.id;
      } else if (this.createdId) {
        await this.service.updateProduct(this.createdId, { ...base, isActive: true });
        id = this.createdId;
      } else {
        id = (await this.service.createProduct({ ...base, code: this.code })).id;
        this.createdId = id;
      }
      try {
        if (this.logoChange === 'remove') await this.service.removeLogo(id);
        else if (this.logoChange) await this.service.setLogo(id, this.logoChange.data);
        this.logoChange = null;
      } catch (err) {
        this.error.set(`The product is saved, but the logo is not: ${errorText(err)} Choose the logo again and save.`);
        return;
      }
      this.saved.emit(this.name);
    } catch (err) {
      this.error.set(errorText(err));
    } finally {
      this.busy.set(false);
    }
  }
}
