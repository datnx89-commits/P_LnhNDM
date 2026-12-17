import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { ShareLinkItem } from '../../models/authoring.model';
import { LecturerAuthoringApiService } from '../../services/lecturer-authoring-api';

@Component({
  selector: 'ef-lecturer-share-links',
  standalone: true,
  imports: [FormsModule, RouterLink, EfIcon],
  templateUrl: './share-links.html',
  styleUrl: './share-links.css',
})
export class LecturerShareLinksPage implements OnInit {
  private readonly api = inject(LecturerAuthoringApiService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly loading = signal(false);
  protected readonly items = signal<ShareLinkItem[]>([]);
  protected readonly searchQ = signal('');
  protected readonly filterType = signal('');
  protected readonly filterVisibility = signal('');
  protected readonly filterQrOnPrint = signal<'' | 'true' | 'false'>('');
  protected readonly qrModalItem = signal<ShareLinkItem | null>(null);
  protected readonly qrPreviewUrl = signal<string | null>(null);
  protected readonly qrLoading = signal(false);

  ngOnInit(): void {
    this.destroyRef.onDestroy(() => this.revokeQrUrl());
    this.loadLinks();
  }

  protected loadLinks(): void {
    this.loading.set(true);
    this.api
      .getShareLinks({
        q: this.searchQ(),
        type: this.filterType(),
        visibility: this.filterVisibility(),
        qrOnPrint: this.filterQrOnPrint() === '' ? null : this.filterQrOnPrint() === 'true',
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (list) => {
          this.items.set(list);
          this.loading.set(false);
        },
        error: () => {
          this.loading.set(false);
          this.toast.show('Không tải được danh sách Link & QR.', 'danger');
        },
      });
  }

  protected createOrRefreshShare(item: ShareLinkItem): void {
    this.api
      .configureShare(item.resourceId, true)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.toast.show('Đã tạo liên kết & mã QR chia sẻ.', 'success');
          this.loadLinks();
        },
      });
  }

  protected regenerateSlug(item: ShareLinkItem): void {
    if (!confirm(`Đổi mã link mới cho "${item.title}"? Link/QR cũ sẽ hết hiệu lực.`)) return;
    this.api
      .regenerateShareSlug(item.resourceId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.toast.show('Đã cấp mới mã liên kết chia sẻ.', 'success');
          this.loadLinks();
        },
      });
  }

  protected revokeShare(item: ShareLinkItem): void {
    if (!confirm(`Thu hồi Link & Mã QR của "${item.title}"?`)) return;
    this.api
      .revokeShare(item.resourceId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.toast.show('Đã thu hồi liên kết chia sẻ.', 'success');
          this.loadLinks();
        },
      });
  }

  protected toggleQrPrint(item: ShareLinkItem): void {
    this.api
      .toggleQrOnPrint(item.resourceId, !item.qrEnabledOnPrint)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.toast.show('Đã cập nhật trạng thái in QR lên PDF.', 'success');
          this.loadLinks();
        },
      });
  }

  protected openQrPreview(item: ShareLinkItem): void {
    this.revokeQrUrl();
    this.qrModalItem.set(item);
    this.qrLoading.set(true);
    this.api
      .exportShareQrPng(item.resourceId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          if (res.body) {
            this.qrPreviewUrl.set(URL.createObjectURL(res.body));
          }
          this.qrLoading.set(false);
        },
        error: () => {
          this.qrLoading.set(false);
          this.toast.show('Không tải được ảnh mã QR.', 'danger');
        },
      });
  }

  protected closeQrPreview(): void {
    this.qrModalItem.set(null);
    this.revokeQrUrl();
  }

  private revokeQrUrl(): void {
    const prev = this.qrPreviewUrl();
    if (prev) {
      URL.revokeObjectURL(prev);
      this.qrPreviewUrl.set(null);
    }
  }

  protected downloadQrPng(item: ShareLinkItem): void {
    this.api
      .exportShareQrPng(item.resourceId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.api.triggerDownload(res, `qr_${item.shareSlug || item.resourceId}.png`);
          this.toast.show('Đã tải ảnh PNG mã QR.', 'success');
        },
      });
  }

  protected downloadQrPoster(item: ShareLinkItem): void {
    this.api
      .exportShareQrPosterPdf(item.resourceId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.api.triggerDownload(res, `poster_qr_${item.resourceId}.pdf`);
          this.toast.show('Đã xuất PDF Poster QR lớp học.', 'success');
        },
      });
  }

  protected copyLink(item: ShareLinkItem): void {
    if (!item.sharePath) return;
    navigator.clipboard.writeText(`${window.location.origin}${item.sharePath}`).then(() => {
      this.toast.show('Đã sao chép liên kết chia sẻ.', 'success');
    });
  }
}
