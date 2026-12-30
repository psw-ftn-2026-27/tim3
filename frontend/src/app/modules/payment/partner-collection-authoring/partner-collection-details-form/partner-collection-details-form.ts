import { Component, input, output, WritableSignal } from '@angular/core';
import { FieldTree, FormField, form, validate } from '@angular/forms/signals';
import { SavePartnerCollectionDto } from '../../api/payment-api-types';

export function partnerCollectionDetailsForm(model: WritableSignal<SavePartnerCollectionDto>) {
  return form(model, (path) => {
    validate(path.name, ({ value }) =>
      value().trim() ? null : { kind: 'blank', message: 'Enter a collection name.' },
    );
    validate(path.description, ({ value }) =>
      value().trim() ? null : { kind: 'blank', message: 'Enter a description.' },
    );
  });
}

@Component({
  selector: 'app-partner-collection-details-form',
  imports: [FormField],
  templateUrl: './partner-collection-details-form.html',
})
export class PartnerCollectionDetailsForm {
  readonly details = input.required<FieldTree<SavePartnerCollectionDto>>();
  readonly saveLabel = input.required<string>();
  readonly pending = input(false);
  readonly error = input<string | null>(null);
  readonly save = output<SavePartnerCollectionDto>();
  readonly cancelEdit = output<void>();

  protected submit(event: Event): void {
    event.preventDefault();
    const fields = this.details();
    const details = fields();
    if (details.valid() && !this.pending()) {
      const { name, description } = details.value();
      this.save.emit({ name: name.trim(), description: description.trim() });
    }
  }
}
