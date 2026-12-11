import { Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { Icon, initials } from '../../../component/icon/icon';
import { AuthService } from '../../../services/auth/auth.service';

export interface NavItem {
  href: string;
  label: string;
  icon: string;
  section: string;
  managerOnly: boolean;
  /** Hidden when passwords are managed in i2k2 (the server's LoginSource = CompanyApi). */
  sagePasswordOnly?: boolean;
}

/**
 * Menu items, in order, grouped by section. Team order forms is shown to sales managers only.
 * The simple "New sale" page (/sales/add) is hidden: sales are recorded with the New order form, which opens from the
 * "+ New quotation" button on Quotations, Order forms and Home (and Lead Records > Generate Quote), not from the menu.
 */
export const NAV_ITEMS: NavItem[] = [
  { href: '/home', label: 'Home', icon: 'home', section: 'Overview', managerOnly: false },
  { href: '/leads', label: 'Lead Records', icon: 'trending-up', section: 'Sales', managerOnly: false },
  { href: '/sales/quotations', label: 'Quotations', icon: 'file-text', section: 'Sales', managerOnly: false },
  { href: '/sales/team-quotations', label: 'Team quotations', icon: 'file-text', section: 'Sales', managerOnly: true },
  { href: '/sales/list', label: 'Order forms', icon: 'list', section: 'Sales', managerOnly: false },
  { href: '/sales/team', label: 'Team order forms', icon: 'users', section: 'Sales', managerOnly: true },
  { href: '/team', label: 'My team', icon: 'user-check', section: 'Sales', managerOnly: true },
  { href: '/team/add', label: 'Add sales person', icon: 'user-plus', section: 'Sales', managerOnly: true },
  { href: '/customers', label: 'Companies', icon: 'briefcase', section: 'Sales', managerOnly: false },
  { href: '/change-password', label: 'Change password', icon: 'lock', section: 'Account', managerOnly: false, sagePasswordOnly: true },
];

/** Left-hand navigation (dark sidebar). */
@Component({
  selector: 'app-primary-navigation',
  imports: [RouterLink, RouterLinkActive, Icon],
  templateUrl: './primary-navigation.html',
})
export class PrimaryNavigation {
  protected readonly auth = inject(AuthService);

  protected readonly sections = computed(() => {
    const canChangePassword = this.auth.options().canChangePassword;
    const visible = NAV_ITEMS.filter((i) => (!i.managerOnly || this.auth.isManager()) && (!i.sagePasswordOnly || canChangePassword));
    const sections: { name: string; items: NavItem[] }[] = [];
    for (const item of visible) {
      const last = sections[sections.length - 1];
      if (last && last.name === item.section) last.items.push(item);
      else sections.push({ name: item.section, items: [item] });
    }
    return sections;
  });

  protected readonly initials = computed(() => initials(this.auth.user()?.firstName, this.auth.user()?.lastName));
}
