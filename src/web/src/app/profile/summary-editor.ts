import {
  afterNextRender,
  Component,
  ElementRef,
  inject,
  Injector,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { ApiService, toRefusal } from '../api/api.service';
import { Refusal } from '../api/types';

@Component({
  selector: 'app-summary-editor',
  templateUrl: './summary-editor.html',
})
export class SummaryEditor {
  private readonly api = inject(ApiService);
  private readonly injector = inject(Injector);

  readonly candidateId = input.required<string>();
  readonly summary = input.required<string>();
  readonly busy = input(false);
  readonly saved = output<string>();
  readonly refused = output();

  protected readonly editing = signal(false);
  protected readonly text = signal('');
  protected readonly saving = signal(false);
  protected readonly refusal = signal<Refusal | null>(null);
  private readonly box = viewChild<ElementRef<HTMLTextAreaElement>>('box');

  /** The summary the recruiter started from. Only opening and SUMMARY_CHANGED set it. */
  private previousSummary = '';

  open(): void {
    if (!this.editing()) {
      this.previousSummary = this.summary();
      this.text.set(this.summary());
      this.refusal.set(null);
      this.editing.set(true);
    }
    const box = this.box();
    if (box) {
      box.nativeElement.focus();
    } else {
      afterNextRender(() => this.box()?.nativeElement.focus(), { injector: this.injector });
    }
  }

  protected cancel(): void {
    this.editing.set(false);
  }

  protected save(event: Event): void {
    event.preventDefault();
    if (this.saving()) {
      return;
    }
    this.saving.set(true);
    this.refusal.set(null);
    this.api.saveSummary(this.candidateId(), this.text(), this.previousSummary).subscribe({
      next: () => {
        this.saving.set(false);
        this.editing.set(false);
        this.saved.emit(this.text().trim());
      },
      error: (error) => {
        const refusal = toRefusal(error);
        if (refusal.currentSummary !== undefined) {
          this.previousSummary = refusal.currentSummary;
        }
        this.saving.set(false);
        this.refusal.set(refusal);
        this.refused.emit();
      },
    });
  }
}
