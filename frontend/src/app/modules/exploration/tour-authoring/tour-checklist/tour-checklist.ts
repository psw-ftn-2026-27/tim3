import { Component, computed, input, output } from '@angular/core';

export interface ChecklistItem {
  label: string;
  done: boolean;
  // The id of the element the user is taken to.
  target: string;
}

@Component({
  selector: 'app-tour-checklist',
  styleUrl: './tour-checklist.scss',
  templateUrl: './tour-checklist.html',
})
export class TourChecklist {
  readonly items = input.required<ChecklistItem[]>();

  readonly pick = output<ChecklistItem>();

  protected readonly doneCount = computed(() => this.items().filter((item) => item.done).length);
}
