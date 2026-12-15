import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, NavigationEnd, Router, RouterLink, RouterOutlet } from '@angular/router';
import { filter, map, startWith } from 'rxjs';
import { SessionService } from '@core/services/session';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';

@Component({
  selector: 'ef-public-layout',
  standalone: true,
  imports: [RouterOutlet, RouterLink, EfIcon],
  templateUrl: './public-layout.html',
  styleUrl: './public-layout.css',
})
export class PublicLayout {
  protected readonly session = inject(SessionService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly toast = inject(ToastService);

  private readonly routeData = toSignal(
    this.router.events.pipe(
      filter((event): event is NavigationEnd => event instanceof NavigationEnd),
      startWith(null),
      map(() => {
        let current: ActivatedRoute | null = this.route;
        while (current?.firstChild) {
          current = current.firstChild;
        }
        return current?.snapshot?.data ?? {};
      }),
    ),
    { initialValue: {} as Record<string, unknown> },
  );

  protected readonly noFrame = computed(() => Boolean(this.routeData()['noFrame']));

  protected scrollToFeatures(): void {
    setTimeout(() => {
      document.getElementById('examflow-catalog')?.scrollIntoView({ behavior: 'smooth', block: 'start' });
    }, 50);
  }

  protected logout(): void {
    this.session.logout();
    this.toast.show('Đã đăng xuất khỏi phiên làm việc.', 'info');
    this.router.navigateByUrl('/');
  }
}
