import { DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, input, output, signal } from '@angular/core';
import { FormField, form, max, min, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import {
  BundleDetailsDto,
  BundleTourDto,
  EligibleBundleTourDto,
  SaveBundleDto,
} from '../../api/payment-api-types';

const MAX_EC_AMOUNT = 2_147_483_647;

@Component({
  selector: 'app-bundle-form',
  imports: [DecimalPipe, FormField, RouterLink],
  templateUrl: './bundle-form.html',
  styleUrl: './bundle-form.scss',
})
export class BundleForm implements OnInit {
  readonly initial = input<BundleDetailsDto>();
  readonly tours = input.required<EligibleBundleTourDto[]>();
  readonly pending = input(false);
  readonly error = input<string | null>(null);
  readonly save = output<SaveBundleDto>();

  private readonly model = signal({ name: '', description: '', priceInEc: null as number | null });
  protected readonly form = form(this.model, (path) => {
    validate(path.name, ({ value }) =>
      value().trim() ? null : { kind: 'blank', message: 'Enter a bundle name.' },
    );
    validate(path.description, ({ value }) =>
      value().trim() ? null : { kind: 'blank', message: 'Enter a description.' },
    );
    required(path.priceInEc, { message: 'Enter a bundle price.' });
    min(path.priceInEc, 0, { message: 'Enter a price of at least 0 EC.' });
    max(path.priceInEc, MAX_EC_AMOUNT, {
      message: 'Enter a price no greater than 2,147,483,647 EC.',
    });
    validate(path.priceInEc, ({ value }) => {
      const price = value();
      return price === null || Number.isInteger(price)
        ? null
        : { kind: 'integer', message: 'Enter a whole number.' };
    });
  });

  protected readonly search = form(signal({ name: '' }));
  protected readonly selectedTours = signal<BundleTourDto[]>([]);
  protected readonly selectedIds = computed(
    () => new Set(this.selectedTours().map((tour) => tour.productId)),
  );
  protected readonly matchingTours = computed(() => {
    const search = this.search.name().value().trim().toLowerCase();
    return this.tours().filter((tour) => tour.name.toLowerCase().includes(search));
  });
  protected readonly regularPrice = computed(() =>
    this.selectedTours().reduce((total, tour) => total + tour.priceInEc, 0),
  );
  protected readonly savings = computed(() => {
    const price = this.form.priceInEc().value();
    const regularPrice = this.regularPrice();
    if (price === null || !this.form.priceInEc().valid() || price >= regularPrice) {
      return null;
    }
    const amount = regularPrice - price;
    return { amount, percent: (amount / regularPrice) * 100 };
  });
  protected readonly canSave = computed(
    () => !this.pending() && this.form().valid() && this.savings() !== null,
  );

  ngOnInit(): void {
    const initial = this.initial();
    if (initial) {
      // The builder mounts this form after loading the draft. Seed it once to preserve unsaved edits.
      this.form().reset({
        name: initial.bundle.name,
        description: initial.bundle.description,
        priceInEc: initial.bundle.priceInEc,
      });
      this.selectedTours.set(initial.tours);
    }
  }

  protected addTour(tour: BundleTourDto): void {
    if (!this.selectedIds().has(tour.productId)) {
      this.selectedTours.update((current) => [...current, tour]);
    }
  }

  protected removeTour(productId: string): void {
    this.selectedTours.update((current) => current.filter((tour) => tour.productId !== productId));
  }

  protected submit(event: Event): void {
    event.preventDefault();
    const { name, description, priceInEc } = this.model();
    if (this.canSave() && priceInEc !== null) {
      this.save.emit({
        name: name.trim(),
        description: description.trim(),
        priceInEc,
        productIds: this.selectedTours().map((tour) => tour.productId),
      });
    }
  }
}
