import { Component, computed, input, signal } from '@angular/core';

// The photos of a story: one large photo, arrows over it and a row of small photos below. A click on
// a small photo, an arrow or the left and right arrow keys choose the large one. One photo is shown alone.
@Component({
  selector: 'app-photo-gallery',
  styleUrl: './photo-gallery.scss',
  templateUrl: './photo-gallery.html',
})
export class PhotoGallery {
  readonly images = input.required<string[]>();
  readonly title = input.required<string>();

  protected readonly index = signal(0);
  protected readonly current = computed(() => this.images()[this.index()] ?? this.images()[0]);

  protected show(index: number): void {
    this.index.set(index);
  }

  // The arrows go round: after the last photo comes the first.
  protected previous(): void {
    const count = this.images().length;
    this.index.update((index) => (index - 1 + count) % count);
  }

  protected next(): void {
    this.index.update((index) => (index + 1) % this.images().length);
  }
}
