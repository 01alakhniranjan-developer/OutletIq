import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { AuthService } from '@core/auth/auth.service';
import { NotificationService } from '@core/notifications/notification.service';
import { NetworkStatusService } from '@core/offline/network-status.service';
import { SyncService } from '@core/offline/sync.service';
import { OutletContextService } from '@core/outlet/outlet-context.service';
import { NAV_ITEMS } from './nav-items';

/**
 * Layout for every signed-in page: top bar, role-based sidebar and the routed page.
 *
 * Auto-sync is started here (not in the root App) because the shell only exists
 * while a user is signed in, and takeUntilDestroyed stops it on logout.
 */
@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './shell.html',
  styleUrl: './shell.scss',
})
export class Shell {
  protected readonly auth = inject(AuthService);
  protected readonly outletContext = inject(OutletContextService);
  protected readonly network = inject(NetworkStatusService);
  protected readonly sync = inject(SyncService);
  private readonly notifications = inject(NotificationService);

  protected readonly menuOpen = signal(false);
  protected readonly navItems = computed(() => {
    const role = this.auth.role();
    return NAV_ITEMS.filter(
      (item) => item.roles.length === 0 || (role !== null && item.roles.includes(role)),
    );
  });

  constructor() {
    this.sync.autoSync().pipe(takeUntilDestroyed()).subscribe();

    // Close the mobile menu after navigating.
    inject(Router)
      .events.pipe(
        filter((e) => e instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe(() => this.menuOpen.set(false));
  }

  protected onOutletChange(event: Event): void {
    this.outletContext.select((event.target as HTMLSelectElement).value);
  }

  protected syncNow(): void {
    this.sync.syncNow().subscribe((outcome) => {
      if (outcome.failed) {
        this.notifications.error(
          'Sync failed',
          'Bills are kept on this device and will be retried.',
        );
      } else if (outcome.sent === 0) {
        this.notifications.info('Nothing to sync');
      } else {
        this.notifications.success(
          'Sync complete',
          `${outcome.accepted} accepted` +
            (outcome.rejected ? `, ${outcome.rejected} rejected` : ''),
        );
      }
    });
  }

  protected logout(): void {
    const pending = this.sync.pendingCount();
    // Unsynced bills stay on this device either way; we just make sure the user knows.
    if (
      pending > 0 &&
      !confirm(`${pending} bill(s) are not synced yet. They stay on this device. Log out anyway?`)
    ) {
      return;
    }
    this.auth.logout();
  }
}
