import 'fake-indexeddb/auto';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { App } from './app';

describe('Shoparoon account', () => {
  it.each([true, false])('shows the invitation form only for an administrator (%s)', async (administrator) => {
    TestBed.configureTestingModule({
      imports: [App],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const fixture = TestBed.createComponent(App);
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/account/').flush({ email: 'user@example.org', administrator });
    await fixture.whenStable();
    expect(!!fixture.nativeElement.querySelector('form')).toBe(administrator);
    http.verify();
  });
});
