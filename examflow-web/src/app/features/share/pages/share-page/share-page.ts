import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { ShareApiService, ShareResolveResponse } from '../../services/share-api';

@Component({
  selector: 'ef-share-page',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './share-page.html',
  styleUrl: './share-page.css',
})
export class SharePage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(ShareApiService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly slug = signal('');
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly data = signal<ShareResolveResponse | null>(null);

  ngOnInit(): void {
    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const slugValue = params.get('slug') ?? '';
      this.slug.set(slugValue);
      this.loadShare(slugValue);
    });
  }

  protected loadShare(slugValue: string): void {
    if (!slugValue) {
      this.loading.set(false);
      this.errorMessage.set('Liên kết chia sẻ không hợp lệ.');
      return;
    }

    this.loading.set(true);
    this.errorMessage.set(null);
    this.api
      .resolveSlug(slugValue)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.data.set(res);
          this.loading.set(false);
        },
        error: () => {
          this.data.set(null);
          this.loading.set(false);
          this.errorMessage.set('Liên kết chia sẻ không tồn tại hoặc tài liệu đã chuyển về chế độ riêng tư.');
        },
      });
  }

  protected downloadCleanPdf(): void {
    const s = this.slug();
    if (!s) return;
    this.api.exportPublicExamPdf(s).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        if (!res.body) return;
        const url = URL.createObjectURL(res.body);
        const a = document.createElement('a');
        a.href = url;
        a.download = `${s}.pdf`;
        a.click();
        URL.revokeObjectURL(url);
        this.toast.show('Đã tải bản PDF sạch của đề công khai.', 'success');
      },
      error: () => this.toast.show('Không thể tải PDF đề công khai.', 'danger'),
    });
  }

  protected downloadQrPng(): void {
    const s = this.slug();
    if (!s) return;
    this.api.exportShareQrPng(s).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        if (!res.body) return;
        const url = URL.createObjectURL(res.body);
        const a = document.createElement('a');
        a.href = url;
        a.download = `qr_${s}.png`;
        a.click();
        URL.revokeObjectURL(url);
        this.toast.show('Đã tải ảnh mã QR.', 'success');
      },
      error: () => this.toast.show('Không thể tải mã QR.', 'danger'),
    });
  }
}
