import { Injectable, signal } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class Notify {
  readonly message = signal<{ text: string; kind: 'success' | 'danger' } | null>(null);
  private timer?: ReturnType<typeof setTimeout>;

  success(text: string) {
    this.show(text, 'success');
  }

  error(text: string) {
    this.show(text, 'danger');
  }

  clear() {
    this.message.set(null);
  }

  private show(text: string, kind: 'success' | 'danger') {
    clearTimeout(this.timer);
    this.message.set({ text, kind });
    this.timer = setTimeout(() => this.clear(), 6000);
  }
}
