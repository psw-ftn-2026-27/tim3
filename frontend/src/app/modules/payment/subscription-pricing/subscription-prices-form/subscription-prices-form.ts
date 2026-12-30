import { Component, OnInit, input, output, signal } from '@angular/core';
import { FormField, form, min, required, validate } from '@angular/forms/signals';
import { SubscriptionPricesDto } from '../../api/payment-api-types';

const MAX_EC_AMOUNT = 2_147_483_647;

// The two prices in one form, because the rule that Rare costs less than Epic covers both.
@Component({
  selector: 'app-subscription-prices-form',
  imports: [FormField],
  templateUrl: './subscription-prices-form.html',
})
export class SubscriptionPricesForm implements OnInit {
  readonly initial = input.required<SubscriptionPricesDto>();
  readonly pending = input(false);
  readonly saved = output<SubscriptionPricesDto>();

  protected readonly form = form(
    signal<{ rareInEc: number | null; epicInEc: number | null }>({
      rareInEc: null,
      epicInEc: null,
    }),
    (path) => {
      for (const price of [path.rareInEc, path.epicInEc]) {
        required(price, { message: 'Enter a price in EC.' });
        min(price, 1, { message: 'Enter a price greater than zero.' });
        validate(price, ({ value }) => {
          const amount = value();
          return amount === null || (Number.isInteger(amount) && amount <= MAX_EC_AMOUNT)
            ? null
            : { kind: 'integer', message: 'Enter a whole number of EC.' };
        });
      }
      validate(path.rareInEc, ({ value, valueOf }) => {
        const rare = value();
        const epic = valueOf(path.epicInEc);
        return rare === null || epic === null || rare < epic
          ? null
          : { kind: 'rareBelowEpic', message: 'Rare must cost less than Epic.' };
      });
    },
  );

  ngOnInit(): void {
    // The page mounts this form after loading the prices, so it is seeded once.
    const initial = this.initial();
    this.form().reset({ rareInEc: initial.rareInEc, epicInEc: initial.epicInEc });
  }

  protected submit(event: Event): void {
    event.preventDefault();
    const rareInEc = this.form.rareInEc().value();
    const epicInEc = this.form.epicInEc().value();
    if (this.pending() || !this.form().valid() || rareInEc === null || epicInEc === null) {
      return;
    }
    this.saved.emit({ rareInEc, epicInEc });
  }
}
