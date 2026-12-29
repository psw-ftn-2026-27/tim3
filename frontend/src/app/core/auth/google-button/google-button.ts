import { Component, DestroyRef, ElementRef, inject, input, output } from '@angular/core';
import { showGoogleButton, stopListening } from './google-identity';

// Google's "Sign in with Google" button. Google draws it inside this element, so the template is
// empty. The page gets the credential and sends it to the server; it is never stored or logged.
@Component({
  host: { '[inert]': 'disabled()' },
  selector: 'app-google-button',
  styleUrl: './google-button.scss',
  template: '',
})
export class GoogleButton {
  // The button is Google's, so it has no `disabled` of its own; `inert` stops clicks and focus.
  readonly disabled = input(false);
  readonly credential = output<string>();

  constructor() {
    const host: HTMLElement = inject(ElementRef).nativeElement;
    const onCredential = (credential: string) => this.credential.emit(credential);
    void showGoogleButton(host, onCredential);
    inject(DestroyRef).onDestroy(() => stopListening(onCredential));
  }
}
