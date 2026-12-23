import { HttpInterceptorFn, HttpResponse } from '@angular/common/http';
import { Injector, inject } from '@angular/core';
import { tap } from 'rxjs';
import { ExplorerStatus } from './explorer-status';

// After every successful Payment command (a purchase, a change of the cart, a deposit) the header
// reads the wallet and the cart again. The pages of the Payment module do not have to know about
// the header.
export const statusInterceptor: HttpInterceptorFn = (request, next) => {
  if (request.method === 'GET' || !request.url.startsWith('/api/payment/')) {
    return next(request);
  }
  // ExplorerStatus sends requests itself, so it is looked up only once the answer arrives.
  const injector = inject(Injector);
  return next(request).pipe(
    tap((event) => {
      if (event instanceof HttpResponse) {
        injector.get(ExplorerStatus).reload();
      }
    }),
  );
};
