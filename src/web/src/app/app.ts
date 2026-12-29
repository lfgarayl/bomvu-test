import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { ApiService, toRefusal } from './api/api.service';
import { Refusal } from './api/types';
import { RecruiterService } from './recruiter/recruiter.service';

@Component({
  selector: 'app-root',
  imports: [RouterLink, RouterOutlet],
  templateUrl: './app.html',
})
export class App {
  private readonly api = inject(ApiService);
  protected readonly recruiters = inject(RecruiterService);

  protected readonly resetting = signal(false);
  protected readonly resetDone = signal(false);
  protected readonly resetError = signal<Refusal | null>(null);

  constructor() {
    this.recruiters.load();
  }

  protected reset(): void {
    const question = 'Reset the sample data? All changes are lost, for everyone using the app.';
    if (this.resetting() || !window.confirm(question)) {
      return;
    }
    this.resetting.set(true);
    this.resetDone.set(false);
    this.resetError.set(null);
    this.api.resetSampleData().subscribe({
      next: () => {
        this.resetting.set(false);
        this.resetDone.set(true);
        setTimeout(() => this.resetDone.set(false), 5000);
        this.recruiters.load();
      },
      error: (error) => {
        this.resetting.set(false);
        this.resetError.set(toRefusal(error));
      },
    });
  }
}
