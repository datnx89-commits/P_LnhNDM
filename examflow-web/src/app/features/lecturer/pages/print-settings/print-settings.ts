import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import {
  ApiHeaderTemplate,
  ApiPaperSize,
  ApiPrintLayoutPreset,
  TemplateUsageItem,
} from '../../models/authoring.model';
import { LecturerAuthoringApiService } from '../../services/lecturer-authoring-api';

@Component({
  selector: 'ef-lecturer-print-settings',
  standalone: true,
  imports: [FormsModule, EfIcon],
  templateUrl: './print-settings.html',
  styleUrl: './print-settings.css',
})
export class LecturerPrintSettingsPage implements OnInit {
  private readonly api = inject(LecturerAuthoringApiService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly activeTab = signal<'headers' | 'presets'>('headers');
  protected readonly loading = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly saving = signal(false);

  protected readonly headers = signal<ApiHeaderTemplate[]>([]);
  protected readonly presets = signal<ApiPrintLayoutPreset[]>([]);
  protected readonly headerSearchQ = signal('');
  protected readonly presetSearchQ = signal('');
  protected readonly presetFilterPaper = signal('');
  protected readonly presetFilterColumns = signal<'' | '1' | '2'>('');
  protected readonly usageTitle = signal<string | null>(null);
  protected readonly usageItems = signal<TemplateUsageItem[]>([]);

  protected readonly showHeaderModal = signal(false);
  protected readonly editingHeaderId = signal<number | null>(null);
  protected readonly headerName = signal('');
  protected readonly headerSchool = signal('');
  protected readonly headerDept = signal('');
  protected readonly headerSubjectLabel = signal('');
  protected readonly headerCustomNote = signal('');
  protected readonly headerShowInfo = signal(true);
  protected readonly headerIsDefault = signal(false);

  protected readonly showPresetModal = signal(false);
  protected readonly editingPresetId = signal<number | null>(null);
  protected readonly presetName = signal('');
  protected readonly presetPaper = signal<ApiPaperSize>('A4');
  protected readonly presetColumns = signal<1 | 2>(1);
  protected readonly presetFontSize = signal(12.0);
  protected readonly presetMarginTop = signal(15);
  protected readonly presetMarginBottom = signal(15);
  protected readonly presetMarginLeft = signal(15);
  protected readonly presetMarginRight = signal(15);
  protected readonly presetAnswerLines = signal(0);
  protected readonly presetIsDefault = signal(false);

  ngOnInit(): void {
    this.loadAll();
  }

  protected loadAll(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.api
      .getHeaderTemplates(this.headerSearchQ())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (list) => {
          this.headers.set(list);
          this.loading.set(false);
        },
        error: () => {
          this.errorMessage.set('Không thể tải danh sách mẫu đầu đề.');
          this.loading.set(false);
        },
      });

    this.api
      .getPrintLayoutPresets({
        q: this.presetSearchQ(),
        paperSize: this.presetFilterPaper(),
        columnCount: this.presetFilterColumns() === '' ? null : Number(this.presetFilterColumns()),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (list) => this.presets.set(list),
        error: () => this.errorMessage.set('Không thể tải danh sách bố cục in.'),
      });
  }

  protected openHeaderModal(tpl?: ApiHeaderTemplate): void {
    this.editingHeaderId.set(tpl?.id ?? null);
    this.headerName.set(tpl?.name ?? '');
    this.headerSchool.set(tpl?.schoolName ?? '');
    this.headerDept.set(tpl?.departmentName ?? '');
    this.headerSubjectLabel.set(tpl?.subjectLabel ?? '');
    this.headerCustomNote.set(tpl?.customNote ?? '');
    this.headerShowInfo.set(tpl?.showStudentFields ?? true);
    this.headerIsDefault.set(tpl?.isDefault ?? false);
    this.showHeaderModal.set(true);
  }

  protected saveHeader(): void {
    const name = this.headerName().trim();
    if (!name) {
      this.toast.show('Vui lòng nhập tên mẫu đầu đề.', 'warning');
      return;
    }

    this.saving.set(true);
    const payload = {
      name,
      schoolName: this.headerSchool().trim() || null,
      departmentName: this.headerDept().trim() || null,
      subjectLabel: this.headerSubjectLabel().trim() || null,
      customNote: this.headerCustomNote().trim() || null,
      showStudentFields: this.headerShowInfo(),
      isDefault: this.headerIsDefault(),
    };

    const editId = this.editingHeaderId();
    const request$ =
      editId !== null
        ? this.api.updateHeaderTemplate(editId, payload)
        : this.api.createHeaderTemplate(payload);

    request$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.saving.set(false);
        this.showHeaderModal.set(false);
        this.toast.show('Đã lưu mẫu đầu đề.', 'success');
        this.loadAll();
      },
      error: () => {
        this.saving.set(false);
        this.toast.show('Lưu mẫu đầu đề thất bại.', 'danger');
      },
    });
  }

  protected setDefaultHeader(tpl: ApiHeaderTemplate): void {
    this.api
      .setDefaultHeaderTemplate(tpl.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.toast.show('Đã đặt làm mẫu đầu đề mặc định.', 'success');
          this.loadAll();
        },
      });
  }

  protected cloneHeader(tpl: ApiHeaderTemplate): void {
    this.api
      .cloneHeaderTemplate(tpl.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.toast.show('Đã nhân bản mẫu đầu đề.', 'success');
          this.loadAll();
        },
      });
  }

  protected viewHeaderUsage(tpl: ApiHeaderTemplate): void {
    this.api
      .getHeaderTemplateUsage(tpl.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (items) => {
          this.usageTitle.set(`Đề đang dùng mẫu "${tpl.name}"`);
          this.usageItems.set(items);
        },
      });
  }

  protected deleteHeader(tpl: ApiHeaderTemplate): void {
    if (!confirm(`Xóa mẫu đầu đề "${tpl.name}"? Các đề đang dùng mẫu này sẽ được gỡ tham chiếu.`)) {
      return;
    }

    this.api
      .deleteHeaderTemplate(tpl.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.headers.update((list) => list.filter((h) => h.id !== tpl.id));
          this.toast.show('Đã xóa mẫu đầu đề.', 'success');
        },
      });
  }

  protected openPresetModal(preset?: ApiPrintLayoutPreset): void {
    this.editingPresetId.set(preset?.id ?? null);
    this.presetName.set(preset?.name ?? '');
    this.presetPaper.set(preset?.paperSize ?? 'A4');
    this.presetColumns.set(preset?.columnCount ?? 1);
    this.presetFontSize.set(preset?.fontSize ?? 12.0);
    this.presetMarginTop.set(preset?.marginTopMm ?? 15);
    this.presetMarginBottom.set(preset?.marginBottomMm ?? 15);
    this.presetMarginLeft.set(preset?.marginLeftMm ?? 15);
    this.presetMarginRight.set(preset?.marginRightMm ?? 15);
    this.presetAnswerLines.set(preset?.answerSpaceLines ?? 0);
    this.presetIsDefault.set(preset?.isDefault ?? false);
    this.showPresetModal.set(true);
  }

  protected savePreset(): void {
    const name = this.presetName().trim();
    if (!name) {
      this.toast.show('Vui lòng nhập tên bố cục in.', 'warning');
      return;
    }

    this.saving.set(true);
    const payload = {
      name,
      paperSize: this.presetPaper(),
      columnCount: this.presetColumns(),
      fontSize: Number(this.presetFontSize()),
      marginTopMm: Number(this.presetMarginTop()),
      marginBottomMm: Number(this.presetMarginBottom()),
      marginLeftMm: Number(this.presetMarginLeft()),
      marginRightMm: Number(this.presetMarginRight()),
      answerSpaceLines: Number(this.presetAnswerLines()),
      isDefault: this.presetIsDefault(),
    };

    const editId = this.editingPresetId();
    const request$ =
      editId !== null
        ? this.api.updatePrintLayoutPreset(editId, payload)
        : this.api.createPrintLayoutPreset(payload);

    request$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.saving.set(false);
        this.showPresetModal.set(false);
        this.toast.show('Đã lưu mẫu bố cục in.', 'success');
        this.loadAll();
      },
      error: () => {
        this.saving.set(false);
        this.toast.show('Lưu bố cục in thất bại.', 'danger');
      },
    });
  }

  protected setDefaultPreset(preset: ApiPrintLayoutPreset): void {
    this.api
      .setDefaultPrintLayoutPreset(preset.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.toast.show('Đã đặt bố cục mặc định.', 'success');
          this.loadAll();
        },
      });
  }

  protected clonePreset(preset: ApiPrintLayoutPreset): void {
    this.api
      .clonePrintLayoutPreset(preset.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.toast.show('Đã nhân bản mẫu bố cục in.', 'success');
          this.loadAll();
        },
      });
  }

  protected viewPresetUsage(preset: ApiPrintLayoutPreset): void {
    this.api
      .getPrintLayoutPresetUsage(preset.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (items) => {
          this.usageTitle.set(`Đề đang dùng bố cục "${preset.name}"`);
          this.usageItems.set(items);
        },
      });
  }

  protected previewPresetPdf(preset: ApiPrintLayoutPreset): void {
    this.api
      .previewPrintLayoutPresetPdf(preset.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.api.triggerDownload(res, `preview_preset_${preset.id}.pdf`);
          this.toast.show('Đã xuất PDF trang xem thử bố cục.', 'success');
        },
      });
  }

  protected deletePreset(preset: ApiPrintLayoutPreset): void {
    if (!confirm(`Xóa mẫu bố cục "${preset.name}"?`)) {
      return;
    }

    this.api
      .deletePrintLayoutPreset(preset.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.presets.update((list) => list.filter((p) => p.id !== preset.id));
          this.toast.show('Đã xóa mẫu bố cục in.', 'success');
        },
      });
  }
}
