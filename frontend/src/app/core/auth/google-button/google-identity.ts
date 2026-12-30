import { environment } from '../../../../environments/environment';

// The application is in English, so Google's texts are too, whatever the browser's language. The
// button's own label takes the language from `locale` in renderButton.
const SCRIPT_URL = 'https://accounts.google.com/gsi/client?hl=en';

// The part of Google Identity Services that this application uses.
interface GoogleIdentity {
  initialize(settings: {
    client_id: string;
    ux_mode: 'popup';
    callback: (response: { credential: string }) => void;
  }): void;
  renderButton(
    host: HTMLElement,
    settings: { type: 'standard'; text: 'signin_with'; locale: string },
  ): void;
}

type CredentialListener = (credential: string) => void;

let loading: Promise<GoogleIdentity> | null = null;
// Google takes one callback for the whole run of the application, so it passes the credential on
// to the button that is on the screen now.
let listener: CredentialListener | null = null;

// Draws Google's button in the given element. Without a client ID nothing is loaded or drawn, and
// if the script cannot load there is no button, while the rest of the page works as usual.
export async function showGoogleButton(
  host: HTMLElement,
  onCredential: CredentialListener,
): Promise<void> {
  if (environment.googleClientId === '') {
    return;
  }
  listener = onCredential;
  try {
    loading ??= load();
    const google = await loading;
    google.renderButton(host, { type: 'standard', text: 'signin_with', locale: 'en' });
  } catch {
    // Blocked or offline: the user can still use the email and password, and the next page with the
    // button tries again.
    loading = null;
  }
}

// After the user leaves the page, a choice in a Google window that is still open changes nothing.
export function stopListening(onCredential: CredentialListener): void {
  if (listener === onCredential) {
    listener = null;
  }
}

// Loads the script and sets it up, once per run of the application.
async function load(): Promise<GoogleIdentity> {
  await new Promise<void>((resolve, reject) => {
    const script = document.createElement('script');
    script.async = true;
    script.src = SCRIPT_URL;
    script.onload = () => resolve();
    script.onerror = () => reject(new Error('The Google sign-in script could not load.'));
    document.head.appendChild(script);
  });
  const google = (window as unknown as { google: { accounts: { id: GoogleIdentity } } }).google
    .accounts.id;
  google.initialize({
    client_id: environment.googleClientId,
    ux_mode: 'popup',
    callback: (response) => listener?.(response.credential),
  });
  return google;
}
