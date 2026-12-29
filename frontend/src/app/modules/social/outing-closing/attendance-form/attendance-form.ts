import { Component, computed, effect, input, output, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { RecordAttendanceDto, WrapUpMemberDto } from '../../api/social-api-types';

interface AttendanceFormValue {
  description: string;
  members: { userId: string; displayName: string; hasParticipated: boolean; selected: boolean }[];
}

// The attendance of an outing: one card per club member, marked by a click, and a short
// description. Taking part in the gifts does not mark a member as present, because the form
// records who really came. The page sends the command and passes its error back here, above the
// button, so the typed values stay.
@Component({
  imports: [FormField],
  selector: 'app-attendance-form',
  styleUrl: './attendance-form.scss',
  templateUrl: './attendance-form.html',
})
export class AttendanceForm {
  readonly members = input.required<WrapUpMemberDto[]>();
  readonly pending = input(false);
  readonly error = input<string | null>(null);
  readonly save = output<RecordAttendanceDto>();

  protected readonly form = form(
    signal<AttendanceFormValue>({ description: '', members: [] }),
    (path) => {
      required(path.description, { message: 'Description is required.' });
    },
  );

  protected readonly selectedCount = computed(
    () =>
      this.form
        .members()
        .value()
        .filter((member) => member.selected).length,
  );

  // Only display: the server still checks the members and the description.
  protected readonly canPublish = computed(() => this.selectedCount() > 0 && this.form().valid());

  private prefilled = false;

  constructor() {
    effect(() => {
      // Seed the form once with the club's members, so a reload of the page keeps the marks.
      const members = this.members();
      if (!this.prefilled) {
        this.prefilled = true;
        this.form().reset({
          description: '',
          members: members.map((member) => ({ ...member, selected: false })),
        });
      }
    });
  }

  protected selectAll(): void {
    this.form
      .members()
      .value.update((members) => members.map((member) => ({ ...member, selected: true })));
  }

  // Disabling the button is only display; the server checks the members and the description.
  protected submitForm(event: Event): void {
    event.preventDefault();
    this.save.emit({
      participantIds: this.form
        .members()
        .value()
        .filter((member) => member.selected)
        .map((member) => member.userId),
      description: this.form.description().value(),
    });
  }
}
