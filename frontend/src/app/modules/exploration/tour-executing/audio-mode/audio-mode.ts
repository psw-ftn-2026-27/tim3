import { Component, computed, input, output } from '@angular/core';

// The audio mode of the active tour: the reached key point's name, the recording's text, how far
// the recording has played and big controls for it. The page plays the recording and holds the
// exit timer, so this component only shows their state and reports what the explorer pressed.
@Component({
  imports: [],
  selector: 'app-audio-mode',
  styleUrl: './audio-mode.scss',
  templateUrl: './audio-mode.html',
})
export class AudioMode {
  readonly keyPointName = input.required<string>();
  readonly transcript = input.required<string>();
  readonly playing = input.required<boolean>();
  // Where the recording is and how long it is, in seconds; 0 until the browser knows.
  readonly currentTime = input(0);
  readonly duration = input(0);
  // The browser did not let the recording start on its own, so the explorer starts it.
  readonly autoplayBlocked = input(false);
  // The recording could not be loaded; its text stays visible.
  readonly error = input<string | null>(null);
  // The explorer is holding "Hold to exit" and has not held it long enough yet.
  readonly holding = input(false);

  readonly togglePlay = output();
  // How many seconds to move the recording: -10 back, 10 forward.
  readonly skip = output<number>();
  readonly restart = output();
  readonly holdStart = output();
  readonly holdEnd = output();

  protected readonly elapsed = computed(() => minutesAndSeconds(this.currentTime()));
  protected readonly total = computed(() => minutesAndSeconds(this.duration()));
}

// 75 seconds become "1:15".
function minutesAndSeconds(seconds: number): string {
  const whole = Math.floor(seconds);
  const rest = whole % 60;
  return `${Math.floor(whole / 60)}:${rest < 10 ? '0' : ''}${rest}`;
}
