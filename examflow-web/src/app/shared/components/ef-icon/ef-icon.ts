import { Component, input } from '@angular/core';

export type EfIconName =
  | 'logo'
  | 'home'
  | 'folder'
  | 'file-text'
  | 'plus'
  | 'search'
  | 'bell'
  | 'printer'
  | 'layers'
  | 'trash'
  | 'chart'
  | 'alert'
  | 'book'
  | 'bookmark'
  | 'clock'
  | 'users'
  | 'shield'
  | 'list'
  | 'qr'
  | 'check'
  | 'close'
  | 'arrow-left'
  | 'chevron-down'
  | 'menu'
  | 'user'
  | 'grid'
  | 'download'
  | 'upload'
  | 'save'
  | 'eye'
  | 'help';

@Component({
  selector: 'ef-icon',
  standalone: true,
  templateUrl: './ef-icon.html',
  styleUrl: './ef-icon.css',
})
export class EfIcon {
  readonly name = input.required<EfIconName>();
  readonly size = input<number>(16);
}
