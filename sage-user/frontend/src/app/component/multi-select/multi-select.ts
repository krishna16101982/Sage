import { Component, ElementRef, computed, inject, input, model, signal } from '@angular/core';

/** One choice of a multi-select. */
export interface MultiOption {
  id: number;
  label: string;
}

/**
 * Drop-down with a check box per choice (e.g. a lead's products). Two-way: [(value)] is the chosen ids, in the order of
 * the options. The box shows the chosen labels.
 */
@Component({
  selector: 'app-multi-select',
  host: { '(document:mousedown)': 'outside($event)' },
  styles: [`
    :host { position: relative; display: block; }
    .ms-box { display: flex; align-items: center; justify-content: space-between; gap: 0.5rem; width: 100%; text-align: left; cursor: pointer; }
    .ms-box:disabled { cursor: default; }
    .ms-text { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .ms-text.is-empty { color: var(--color-text-muted); }
    .ms-list { position: absolute; z-index: 60; left: 0; right: 0; top: calc(100% + 2px); max-height: 16rem; overflow-y: auto;
               margin: 0; padding: 0.25rem 0; list-style: none; background: var(--color-surface);
               border: 1px solid var(--color-border); border-radius: 0.5rem; box-shadow: 0 8px 24px rgb(15 23 42 / 0.12); }
    .ms-item { display: flex; align-items: center; gap: 0.5rem; padding: 0.375rem 0.75rem; font-size: 0.875rem; cursor: pointer; }
    .ms-item:hover { background: var(--color-primary-soft); }
    .ms-empty { padding: 0.375rem 0.75rem; font-size: 0.8125rem; color: var(--color-text-muted); }
  `],
  template: `
    <button type="button" class="field ms-box" [disabled]="disabled()" [attr.aria-label]="label()" [attr.aria-expanded]="open()"
            (click)="open.set(!open())" (keydown.escape)="open.set(false)">
      <span class="ms-text" [class.is-empty]="!summary()">{{ summary() || placeholder() }}</span>
      <span aria-hidden="true">▾</span>
    </button>
    @if (open() && !disabled()) {
      <ul class="ms-list" role="listbox" aria-multiselectable="true">
        @for (o of options(); track o.id) {
          <li>
            <label class="ms-item">
              <input type="checkbox" [checked]="chosen().has(o.id)" (change)="toggle(o.id)" /> {{ o.label }}
            </label>
          </li>
        } @empty {
          <li class="ms-empty">Nothing to choose</li>
        }
      </ul>
    }
  `,
})
export class MultiSelect {
  readonly options = input<MultiOption[]>([]);
  readonly value = model<number[]>([]);
  readonly placeholder = input('— Select —');
  readonly label = input('');
  readonly disabled = input(false);

  private readonly host = inject(ElementRef<HTMLElement>);
  readonly open = signal(false);
  readonly chosen = computed(() => new Set(this.value()));
  readonly summary = computed(() => this.options().filter((o) => this.chosen().has(o.id)).map((o) => o.label).join(', '));

  toggle(id: number): void {
    const next = new Set(this.chosen());
    if (next.has(id)) next.delete(id); else next.add(id);
    this.value.set(this.options().map((o) => o.id).filter((x) => next.has(x)));
  }

  outside(event: MouseEvent): void {
    if (this.open() && !this.host.nativeElement.contains(event.target as Node)) this.open.set(false);
  }
}
