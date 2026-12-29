// Replaces environment.ts in the development build (see fileReplacements in angular.json).
// analyticsMeasurementId is the Google Analytics 4 measurement ID; an empty string means
// analytics is off. To try analytics locally, put the ID of a separate test property here,
// and do not commit it.
// googleClientId is the OAuth client ID of "Sign in with Google" from the Google Cloud console; an
// empty string means the button is not shown. This one is shared by the whole team for
// development and is not a secret. The server has the same one in appsettings.Development.json.
export const environment = {
  analyticsMeasurementId: '',
  googleClientId: '627841596005-bv6vg9ro3ls1n9i4i1v207nuaan3qnbh.apps.googleusercontent.com',
};
