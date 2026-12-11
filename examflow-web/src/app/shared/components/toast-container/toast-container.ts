import { Component, input, output } from '@angular/core';

export interface ToastDisplayItem {
  id: number;
  message: string;
  tone: 'info' | 'success' | 'warning' | 'danger';
}

@Component({
  selector: 'ef-toast-container',
  standalone: true,
  templateUrl: './toast-container.html',
  styleUrl: './toast-container.css',
})
export class ToastContainer {
  readonly toasts = input<ToastDisplayItem[]>([]);
  readonly dismiss = output<number>();
}
