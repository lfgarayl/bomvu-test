import { Component, input, output } from '@angular/core';
import { ApplicationItem } from '../api/types';

@Component({
  selector: 'app-application-list',
  templateUrl: './application-list.html',
})
export class ApplicationList {
  readonly applications = input.required<ApplicationItem[]>();
  readonly busy = input(false);
  readonly present = output<ApplicationItem>();
  readonly withdraw = output<ApplicationItem>();
  readonly writeSummary = output();

  /** Withdrawing a presented application can free the candidate, so it is confirmed (A11). */
  protected confirmWithdraw(application: ApplicationItem): void {
    const question =
      `Withdraw the presented application for ${application.openingTitle} ` +
      `(${application.clientName})?`;
    if (application.status !== 'presented' || window.confirm(question)) {
      this.withdraw.emit(application);
    }
  }
}
