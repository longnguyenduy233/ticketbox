import { TestBed } from '@angular/core/testing';
import {
  HttpClient,
  provideHttpClient,
  withInterceptors,
} from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { errorNotificationInterceptor } from './error-notification.interceptor';

function setup() {
  const open = vi.fn();
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(withInterceptors([errorNotificationInterceptor])),
      provideHttpClientTesting(),
      { provide: MatSnackBar, useValue: { open } },
    ],
  });
  return {
    open,
    http: TestBed.inject(HttpClient),
    httpMock: TestBed.inject(HttpTestingController),
  };
}

describe('errorNotificationInterceptor', () => {
  it('shows a snackbar on a 5xx server error', () => {
    const { open, http, httpMock } = setup();
    http.get('/api/test').subscribe({ next: () => {}, error: () => {} });

    httpMock.expectOne('/api/test').flush('boom', { status: 500, statusText: 'Server Error' });

    expect(open).toHaveBeenCalledOnce();
    expect(open.mock.calls[0][0]).toContain('Something went wrong');
    httpMock.verify();
  });

  it('shows a network-error snackbar when the request never reaches the server (status 0)', () => {
    const { open, http, httpMock } = setup();
    http.get('/api/test').subscribe({ next: () => {}, error: () => {} });

    httpMock.expectOne('/api/test').error(new ProgressEvent('error'));

    expect(open).toHaveBeenCalledOnce();
    expect(open.mock.calls[0][0]).toContain('Network error');
    httpMock.verify();
  });

  it('does not notify for domain 4xx errors (handled inline by features)', () => {
    const { open, http, httpMock } = setup();
    http.get('/api/test').subscribe({ next: () => {}, error: () => {} });

    httpMock
      .expectOne('/api/test')
      .flush({ message: 'Tickets Sold Out.' }, { status: 409, statusText: 'Conflict' });

    expect(open).not.toHaveBeenCalled();
    httpMock.verify();
  });
});
