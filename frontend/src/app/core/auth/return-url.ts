// Where to go after a login or a registration: the page the user came from, given in the address
// as returnUrl, or home. Anyone can write that part of a link, so only an address inside this
// application is accepted; "//example.com" also starts with a slash, but leads to another site.
export function returnAddress(returnUrl: string | undefined): string {
  if (returnUrl === undefined || !/^\/(?![/\\])/.test(returnUrl)) {
    return '/';
  }
  try {
    // Throws for a damaged address, such as "/%zz", which the router could not open.
    decodeURIComponent(returnUrl);
    return returnUrl;
  } catch {
    return '/';
  }
}
