import { Component, input, output } from '@angular/core';
import { outputFromObservable } from '@angular/core/rxjs-interop';
import { debounceTime, distinctUntilChanged, Subject } from 'rxjs';
import { OpeningItem, Page, Refusal } from '../api/types';

@Component({
  selector: 'app-opening-list',
  templateUrl: './opening-list.html',
})
export class OpeningList {
  readonly openings = input.required<Page<OpeningItem> | null>();
  readonly error = input<Refusal | null>(null);
  readonly busy = input(false);
  readonly add = output<OpeningItem>();
  readonly loadMore = output();
  readonly retry = output();

  protected readonly typed = new Subject<string>();
  readonly searched = outputFromObservable(
    this.typed.pipe(debounceTime(250), distinctUntilChanged()),
  );
}
