import { Component, OnInit, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Alert } from '../../../component/alert/alert';
import { PermissionService } from '../../../services/permission/permission.service';
import { ProductsService } from '../../../services/products/products.service';
import { errorText } from '../../../services/rest/global-rest-service';
import { Perm } from '../../../shared/enumarations/permission-codes';
import type { Product, ProductModule } from '../../../shared/interfaces/product.interface';

const MAX_LOGO_BYTES = 1024 * 1024;

/**
 * On the product's edit page: the product's Module / Solutions (chosen on the order form and shown on the order; the
 * plans and prices stay the product's). A module may have its own logo, printed instead of the product's (the product's
 * own logo is chosen on the product form).
 */
@Component({
  selector: 'app-product-modules',
  imports: [FormsModule, Alert],
  templateUrl: './product-modules.component.html',
})
export class ProductModules implements OnInit {
  readonly product = input.required<Product>();
  private readonly service = inject(ProductsService);
  readonly canEdit = inject(PermissionService).has(Perm.ProductEdit);

  readonly modules = signal<ProductModule[]>([]);
  /** Logo previews (data: URLs): 'p' = the product, 'm<id>' = a module. */
  readonly logos = signal<Record<string, string>>({});
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  readonly busy = signal(false);

  // Adding a module.
  newName = '';
  newOrder = 0;
  // Editing one module in its row.
  readonly editingId = signal<number | null>(null);
  editName = '';
  editOrder = 0;

  async ngOnInit(): Promise<void> {
    const p = this.product();
    this.modules.set([...(p.modules ?? [])].sort((a, b) => a.sortOrder - b.sortOrder || a.name.localeCompare(b.name)));
    this.newOrder = (this.modules().length + 1) * 10;
    for (const m of this.modules().filter((x) => x.hasLogo)) await this.loadLogo('m' + m.id, m.id, true);
  }

  logoOf(key: string): string | null {
    return this.logos()[key] ?? null;
  }

  private async loadLogo(key: string, id: number, module: boolean): Promise<void> {
    try {
      const logo = await this.service.logo(id, module);
      this.logos.update((l) => ({ ...l, [key]: `data:image/png;base64,${logo.data}` }));
    } catch {
      // No logo (or not readable): the preview stays empty.
    }
  }

  /** Upload a PNG for the product (module = null) or a module. */
  async pickLogo(event: Event, module: ProductModule | null): Promise<void> {
    const inputEl = event.target as HTMLInputElement;
    const file = inputEl.files?.[0];
    inputEl.value = '';
    if (!file) return;
    this.clearMessages();
    if (file.type !== 'image/png') return this.error.set('The logo must be a PNG file.');
    if (file.size > MAX_LOGO_BYTES) return this.error.set('The logo must be at most 1 MB.');
    const dataUrl = await new Promise<string>((resolve, reject) => {
      const reader = new FileReader();
      reader.onload = () => resolve(String(reader.result));
      reader.onerror = () => reject(reader.error);
      reader.readAsDataURL(file);
    });
    this.busy.set(true);
    try {
      const saved = await this.service.setLogo(module ? module.id : this.product().id, dataUrl.split(',')[1] ?? '', !!module);
      const key = module ? 'm' + module.id : 'p';
      this.logos.update((l) => ({ ...l, [key]: `data:image/png;base64,${saved.data}` }));
      if (module) this.modules.update((list) => list.map((m) => (m.id === module.id ? { ...m, hasLogo: true } : m)));
      this.notice.set(module ? `Logo saved for ${module.name}.` : 'Logo saved.');
    } catch (err) {
      this.error.set(errorText(err, 'The logo could not be saved.'));
    } finally {
      this.busy.set(false);
    }
  }

  async removeLogo(module: ProductModule | null): Promise<void> {
    this.clearMessages();
    this.busy.set(true);
    try {
      await this.service.removeLogo(module ? module.id : this.product().id, !!module);
      const key = module ? 'm' + module.id : 'p';
      this.logos.update((l) => {
        const next = { ...l };
        delete next[key];
        return next;
      });
      if (module) this.modules.update((list) => list.map((m) => (m.id === module.id ? { ...m, hasLogo: false } : m)));
      this.notice.set('Logo removed.');
    } catch (err) {
      this.error.set(errorText(err, 'The logo could not be removed.'));
    } finally {
      this.busy.set(false);
    }
  }

  async addModule(): Promise<void> {
    this.clearMessages();
    const name = this.newName.trim();
    if (!name) return this.error.set('Enter the module name.');
    this.busy.set(true);
    try {
      const m = await this.service.createModule(this.product().id, { name, sortOrder: Number(this.newOrder) || 0 });
      this.modules.update((list) => [...list, m].sort((a, b) => a.sortOrder - b.sortOrder || a.name.localeCompare(b.name)));
      this.newName = '';
      this.newOrder = (this.modules().length + 1) * 10;
      this.notice.set(`Module ${m.name} added.`);
    } catch (err) {
      this.error.set(errorText(err, 'The module could not be added.'));
    } finally {
      this.busy.set(false);
    }
  }

  edit(m: ProductModule): void {
    this.clearMessages();
    this.editingId.set(m.id);
    this.editName = m.name;
    this.editOrder = m.sortOrder;
  }

  async saveEdit(m: ProductModule): Promise<void> {
    await this.save(m, { name: this.editName.trim(), sortOrder: Number(this.editOrder) || 0, isActive: m.isActive });
  }

  async toggle(m: ProductModule): Promise<void> {
    await this.save(m, { name: m.name, sortOrder: m.sortOrder, isActive: !m.isActive });
  }

  private async save(m: ProductModule, data: { name: string; sortOrder: number; isActive: boolean }): Promise<void> {
    this.clearMessages();
    if (!data.name) return this.error.set('Enter the module name.');
    this.busy.set(true);
    try {
      const saved = await this.service.updateModule(this.product().id, m.id, data);
      this.modules.update((list) => list.map((x) => (x.id === m.id ? saved : x)).sort((a, b) => a.sortOrder - b.sortOrder || a.name.localeCompare(b.name)));
      this.editingId.set(null);
      this.notice.set(`Module ${saved.name} saved.`);
    } catch (err) {
      this.error.set(errorText(err, 'The module could not be saved.'));
    } finally {
      this.busy.set(false);
    }
  }

  private clearMessages(): void {
    this.error.set(null);
    this.notice.set(null);
  }
}
