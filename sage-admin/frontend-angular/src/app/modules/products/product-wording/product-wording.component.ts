import { Component, OnInit, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Alert } from '../../../component/alert/alert';
import { PermissionService } from '../../../services/permission/permission.service';
import { ProductsService } from '../../../services/products/products.service';
import { errorText } from '../../../services/rest/global-rest-service';
import { Perm } from '../../../shared/enumarations/permission-codes';
import type { ProductWordingSection } from '../../../shared/interfaces/product.interface';

/**
 * On the product's edit page: the product's own standard order form wording (e.g. greytHR's own clauses and tax text).
 * A section left empty uses the general text of Settings > Order form wording. The User Panel's order form starts from
 * this text; the seller can still change it for one order.
 */
@Component({
  selector: 'app-product-wording',
  imports: [FormsModule, Alert],
  templateUrl: './product-wording.component.html',
})
export class ProductWording implements OnInit {
  readonly productId = input.required<number>();
  private readonly service = inject(ProductsService);
  readonly canEdit = inject(PermissionService).has(Perm.ProductEdit);

  readonly sections = signal<ProductWordingSection[]>([]);
  /** The text being edited per section key ('' = use the general text). */
  values: Record<string, string> = {};
  readonly open = signal(false);
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    try {
      this.load(await this.service.wording(this.productId()));
    } catch (err) {
      this.error.set(errorText(err, 'Unable to load the order form wording.'));
    }
  }

  private load(sections: ProductWordingSection[]): void {
    this.sections.set(sections);
    this.values = Object.fromEntries(sections.map((s) => [s.key, s.value ?? '']));
  }

  ownCount(): number {
    return this.sections().filter((s) => s.value).length;
  }

  rows(s: ProductWordingSection): number {
    return s.key === 'signatureClauses' ? 7 : s.key === 'taxInformation' || s.key === 'orderNotes' ? 3 : 2;
  }

  /** Start from the general text, to change a few words of it. */
  copyStandard(s: ProductWordingSection): void {
    this.values[s.key] = s.standard ?? '';
  }

  async save(): Promise<void> {
    this.error.set(null);
    this.notice.set(null);
    this.busy.set(true);
    try {
      this.load(await this.service.saveWording(this.productId(), this.values));
      this.notice.set('Order form wording saved. New order forms for this product start from it.');
    } catch (err) {
      this.error.set(errorText(err, 'The wording could not be saved.'));
    } finally {
      this.busy.set(false);
    }
  }
}
