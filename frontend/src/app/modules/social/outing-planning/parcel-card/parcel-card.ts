import { Component, input, output } from '@angular/core';
import { FieldTree, FormField } from '@angular/forms/signals';
import { PuzzleKind } from '../../api/social-api-types';

// One parcel as the planning form holds it; answers left empty are not sent.
export interface ParcelValue {
  kind: PuzzleKind;
  text: string;
  answers: string[];
}

// The card of one parcel on the planning form: the puzzle kind, its text and the accepted
// answers. The page owns the form and adds or removes the answers.
@Component({
  selector: 'app-parcel-card',
  imports: [FormField],
  templateUrl: './parcel-card.html',
  styleUrl: './parcel-card.scss',
})
export class ParcelCard {
  readonly parcel = input.required<FieldTree<ParcelValue>>();
  readonly index = input.required<number>();
  readonly label = input.required<string>();
  readonly addAnswer = output<void>();
  readonly removeAnswer = output<number>();

  protected readonly puzzleKinds: { kind: PuzzleKind; label: string }[] = [
    { kind: 'Question', label: 'Question' },
    { kind: 'ForeignLanguageMessage', label: 'Foreign language' },
    { kind: 'ScrambledLetters', label: 'Scrambled letters' },
    { kind: 'Riddle', label: 'Riddle' },
  ];
}
