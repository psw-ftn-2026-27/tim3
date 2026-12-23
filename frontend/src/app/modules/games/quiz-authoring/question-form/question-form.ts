import { Component, effect, input, output, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { AnswerDto, QuestionDto } from '../../api/games-api-types';

const MAX_ANSWERS = 4;

// The text and the offered answers of one question. The page opens it in the question's own row,
// or under the last question to add a new one.
@Component({
  imports: [FormField],
  selector: 'app-question-form',
  styleUrl: './question-form.scss',
  templateUrl: './question-form.html',
})
export class QuestionForm {
  // The question being edited, or null for a new one.
  readonly question = input<QuestionDto | null>(null);
  readonly pending = input(false);
  readonly error = input<string | null>(null);

  // Adding and editing send the same fields.
  readonly save = output<{ text: string; answers: AnswerDto[] }>();
  readonly cancelled = output<void>();

  protected readonly form = form(signal(questionModel(null)), (path) => {
    required(path.text, { message: 'Question text is required.' });
  });

  private prefilled = false;

  constructor() {
    effect(() => {
      // Seed the form once with the question the page passes in.
      const question = this.question();
      if (question !== null && !this.prefilled) {
        this.prefilled = true;
        this.form().reset(questionModel(question));
      }
    });
  }

  protected submitForm(event: Event): void {
    event.preventDefault();
    this.save.emit({
      text: this.form.text().value(),
      // An answer field left empty and unmarked is not one of the offered answers.
      answers: this.form
        .answers()
        .value()
        .filter((answer) => answer.text !== '' || answer.isCorrect),
    });
  }
}

// The form always has four answer fields; unused ones stay empty.
function questionModel(question: QuestionDto | null): { text: string; answers: AnswerDto[] } {
  const answers: AnswerDto[] = [];
  for (let index = 0; index < MAX_ANSWERS; index++) {
    const answer = question?.answers[index];
    answers.push({ text: answer?.text ?? '', isCorrect: answer?.isCorrect ?? false });
  }
  return { text: question?.text ?? '', answers };
}
