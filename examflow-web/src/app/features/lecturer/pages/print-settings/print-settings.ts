import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import {
  HeaderTemplate,
  MOCK_HEADER_TEMPLATES,
  MOCK_PRINT_PRESETS,
  PaperSize,
  PrintPreset,
} from '../../models/lecturer.mock';

@Component({
  selector: 'ef-lecturer-print-settings',
  standalone: true,
  imports: [FormsModule, EfIcon],
  templateUrl: './print-settings.html',
  styleUrl: './print-settings.css',
})
export class LecturerPrintSettingsPage {
  private readonly toast = inject(ToastService);

  protected readonly activeTab = signal<'headers' | 'presets'>('headers');
  protected readonly headers = signal<HeaderTemplate[]>([...MOCK_HEADER_TEMPLATES]);
  protected readonly presets = signal<PrintPreset[]>([...MOCK_PRINT_PRESETS]);

  protected readonly showHeaderModal = signal(false);
  protected readonly editingHeaderId = signal<number | null>(null);
  protected readonly headerName = signal('');
  protected readonly headerSchool = signal('');
  protected readonly headerDept = signal('');
  protected readonly headerShowInfo = signal(true);

  protected readonly showPresetModal = signal(false);
  protected readonly presetName = signal('');
  protected readonly presetPaper = signal<PaperSize>('A4');
  protected readonly presetColumns = signal<1 | 2>(1);

  protected openHeaderModal(tpl?: HeaderTemplate): void {
    this.editingHeaderId.set(tpl?.id ?? null);
    this.headerName.set(tpl?.name ?? '');
    this.headerSchool.set(tpl?.schoolName ?? '');
    this.headerDept.set(tpl?.departmentName ?? '');
    this.headerShowInfo.set(tpl?.showStudentInfo ?? true);
    this.showHeaderModal.set(true);
  }

  protected saveHeader(): void {
    const name = this.headerName().trim();
    if (!name) {
      this.toast.show('Vui lòng nhập tên mẫu đầu đề.', 'warning');
      return;
    }
    const editId = this.editingHeaderId();
    if (editId !== null) {
      this.headers.update((list) =>
        list.map((h) =>
          h.id === editId
            ? {
                ...h,
                name,
                schoolName: this.headerSchool().trim() || h.schoolName,
                departmentName: this.headerDept().trim() || h.departmentName,
                showStudentInfo: this.headerShowInfo(),
              }
            : h,
        ),
      );
    } else {
      const nextId = Math.max(0, ...this.headers().map((h) => h.id)) + 1;
      this.headers.update((list) => [
        ...list,
        {
          id: nextId,
          name,
          schoolName: this.headerSchool().trim() || 'Trường THPT',
          departmentName: this.headerDept().trim() || 'Tổ bộ môn',
          showStudentInfo: this.headerShowInfo(),
          isDefault: false,
        },
      ]);
    }
    this.showHeaderModal.set(false);
    this.toast.show('Đã lưu mẫu đầu đề.', 'success');
  }

  protected setDefaultHeader(id: number): void {
    this.headers.update((list) => list.map((h) => ({ ...h, isDefault: h.id === id })));
    this.toast.show('Đã đặt làm mẫu mặc định.', 'success');
  }

  protected openPresetModal(): void {
    this.presetName.set('');
    this.presetPaper.set('A4');
    this.presetColumns.set(1);
    this.showPresetModal.set(true);
  }

  protected savePreset(): void {
    const name = this.presetName().trim();
    if (!name) {
      this.toast.show('Vui lòng nhập tên preset.', 'warning');
      return;
    }
    const nextId = Math.max(0, ...this.presets().map((p) => p.id)) + 1;
    this.presets.update((list) => [
      ...list,
      {
        id: nextId,
        name,
        paperSize: this.presetPaper(),
        columns: this.presetColumns(),
        fontSizePt: this.presetColumns() === 2 ? 11.0 : 12.0,
        marginsMm: this.presetColumns() === 2 ? '12 / 12 / 12 / 12' : '15 / 15 / 15 / 15',
        isDefault: false,
      },
    ]);
    this.showPresetModal.set(false);
    this.toast.show('Đã lưu bố cục in.', 'success');
  }

  protected setDefaultPreset(id: number): void {
    this.presets.update((list) => list.map((p) => ({ ...p, isDefault: p.id === id })));
    this.toast.show('Đã đặt bố cục mặc định.', 'success');
  }
}
