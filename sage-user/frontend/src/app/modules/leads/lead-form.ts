import type { Lead, LeadInput, LeadListOption } from '../../shared/interfaces/lead.interface';

/** The lead form (New Lead and the lead details page): the fields people fill in, as the inputs hold them. */
export interface LeadForm {
  clientName: string;
  clientEmail: string;
  clientPhone: string;
  clientAddress: string;
  clientCity: string;
  clientState: string;
  clientCountry: string;
  assignedId: string | null;
  statusId: number | null;
  statusReason: string;
  sourceId: number | null;
  productIds: number[];
  nextFollowUpDate: string;
  followUpTime: string;
  closingDate: string;
  monthlyExpectedRevenue: number | string | null;
  website: string;
  requirement: string;
}

export const EMAIL = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
/** 10 digits, optionally after +91 or a leading 0 (spaces and dashes ignored): the same rule as the server. */
export const PHONE = /^(?:\+91|0)?[0-9]{10}$/;
/** Statuses that show "Junk status reason". */
export const JUNK_STATUSES = ['LOST', 'DISQUALIFIED'];

/** Follow Up Time choices: every 30 minutes, value "HH:mm", label "02:30 PM". */
export const FOLLOW_UP_TIMES: { value: string; label: string }[] = Array.from({ length: 48 }, (_, i) => {
  const h = Math.floor(i / 2), m = i % 2 === 0 ? '00' : '30';
  const pad = (n: number) => String(n).padStart(2, '0');
  return { value: `${pad(h)}:${m}`, label: `${pad(h % 12 === 0 ? 12 : h % 12)}:${m} ${h < 12 ? 'AM' : 'PM'}` };
});

export function blankLeadForm(): LeadForm {
  return {
    clientName: '', clientEmail: '', clientPhone: '', clientAddress: '', clientCity: '', clientState: '', clientCountry: 'India',
    assignedId: null, statusId: 1, statusReason: '', sourceId: null, productIds: [], nextFollowUpDate: '', followUpTime: '',
    closingDate: '', monthlyExpectedRevenue: null, website: '', requirement: '',
  };
}

export function leadFormOf(l: Lead): LeadForm {
  return {
    clientName: l.clientName ?? '', clientEmail: l.clientEmail ?? '', clientPhone: l.clientPhone ?? '',
    clientAddress: l.clientAddress ?? '', clientCity: l.clientCity ?? '', clientState: l.clientState ?? '', clientCountry: l.clientCountry ?? '',
    assignedId: l.assignedId, statusId: l.statusId, statusReason: l.statusReason ?? '', sourceId: l.sourceId,
    productIds: [...(l.productIds ?? [])], nextFollowUpDate: l.nextFollowUpDate ?? '', followUpTime: l.followUpTime ?? '',
    closingDate: l.closingDate ?? '', monthlyExpectedRevenue: l.monthlyExpectedRevenue, website: l.website ?? '', requirement: l.requirement ?? '',
  };
}

/** The body for the API. isJunk: the chosen status is Lost / Disqualified (otherwise the reason is cleared). */
export function leadInputOf(f: LeadForm, customerId: string, isJunk: boolean): LeadInput {
  const text = (v: string) => v.trim() || undefined;
  const revenue = f.monthlyExpectedRevenue;
  return {
    customerId,
    clientName: text(f.clientName), clientEmail: text(f.clientEmail), clientPhone: text(f.clientPhone),
    clientAddress: text(f.clientAddress), clientCity: text(f.clientCity), clientState: text(f.clientState), clientCountry: text(f.clientCountry),
    assignedId: f.assignedId ?? undefined, statusId: f.statusId!, statusReason: isJunk ? (f.statusReason.trim() || null) : null,
    sourceId: f.sourceId, productIds: f.productIds, nextFollowUpDate: f.nextFollowUpDate || null, followUpTime: f.followUpTime || null,
    closingDate: f.closingDate || null, monthlyExpectedRevenue: revenue === null || revenue === '' ? null : Number(revenue),
    website: text(f.website), requirement: text(f.requirement),
  };
}

/** Problems with the format of what was typed (empty fields are fine here). */
export function formatProblems(f: LeadForm): string[] {
  const p: string[] = [];
  if (f.clientEmail.trim() && !EMAIL.test(f.clientEmail.trim())) p.push('Enter a valid email address.');
  if (f.clientPhone.trim() && !PHONE.test(f.clientPhone.replace(/[\s-]/g, ''))) p.push('Enter a 10-digit phone number.');
  const revenue = f.monthlyExpectedRevenue;
  if (revenue !== null && revenue !== '' && (isNaN(Number(revenue)) || Number(revenue) < 0)) p.push('Tentative cost cannot be negative.');
  if (f.website.trim() && /\s/.test(f.website.trim())) p.push('Enter a valid web site.');
  return p;
}

/** Values turned off since stay visible on this lead. ids and names are the lead's, in the same order ("A, B"). */
export function listWith(list: LeadListOption[], ids: (number | null | undefined)[], names: string | null | undefined): LeadListOption[] {
  const nameList = ids.length === 1 ? [names ?? ''] : (names ?? '').split(', ');
  const extra = ids
    .map((id, i) => ({ id, name: nameList[i] || 'Value' }))
    .filter((o): o is LeadListOption => !!o.id && !list.some((v) => v.id === o.id))
    .map((o) => ({ id: o.id, name: `${o.name} (off)` }));
  return extra.length ? [...list, ...extra] : list;
}

/** The category of a lead product, or null (none / not in the list). */
export function categoryOfProduct(products: LeadListOption[], productId: number | null | undefined): number | null {
  return productId ? products.find((p) => p.id === productId)?.categoryId ?? null : null;
}

/** The products of a category (with no category chosen: all); products without a category are listed under every one. */
export function productsOfCategory(products: LeadListOption[], categoryId: number | null): LeadListOption[] {
  return categoryId == null ? products : products.filter((p) => p.categoryId == null || p.categoryId === categoryId);
}

/** Layout shared by the New Lead page and the lead details page (the pages are narrow-friendly: container queries). */
export const LEAD_FORM_STYLES = `
  .lead-form { container-type: inline-size; }
  .lf-grid { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 0.875rem; }
  .lf-wide { grid-column: 1 / -1; }
  @container (max-width: 44rem) { .lf-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
  @container (max-width: 28rem) { .lf-grid { grid-template-columns: 1fr; } }
  .lf-update { display: flex; gap: 0.5rem; align-items: center; }
  .lf-update > :first-child { flex: 1; min-width: 0; }
  .lf-update .btn { padding: 0.375rem 0.75rem; font-size: 0.8125rem; white-space: nowrap; }
  .req { color: var(--color-danger, #dc2626); }
`;
