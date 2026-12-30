import { HttpClient } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { del, get, set } from 'idb-keyval';
import { firstValueFrom, timeout } from 'rxjs';
import { Account } from './list-store';
import { ShoppingPage } from './shopping-page';

@Component({
  imports: [FormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, ShoppingPage],
  selector: 'app-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {
  private readonly http = inject(HttpClient);
  protected readonly account = signal<Account | null>(null);
  protected readonly busy = signal(false);
  protected readonly message = signal('');
  protected token = new URLSearchParams(location.hash.slice(1)).get('invite');
  protected listToken = new URLSearchParams(location.hash.slice(1)).get('list');
  protected readonly profile = signal(false);
  protected email = '';
  protected password = '';

  constructor() {
    this.refresh();
  }

  private async refresh() {
    try {
      const current = await firstValueFrom(this.http.get<Account>('/api/account/').pipe(timeout(10000)));
      this.account.set(current);
      if (current.userId) await set('shoparoon:account', current);
      else await del('shoparoon:account');
    } catch {
      const cached = await get<Account>('shoparoon:account').catch(() => undefined);
      if (cached?.userId) this.account.set(cached);
      else this.message.set($localize`:@@unavailable:Shoparoon is temporarily unavailable.`);
    }
  }

  protected async submit(action: 'login' | 'register' | 'logout' | 'invitations') {
    if (this.busy()) return;
    this.busy.set(true);
    this.message.set('');
    const userId = this.account()?.userId;
    const body = {
      login: { email: this.email, password: this.password },
      register: { token: this.token, password: this.password },
      logout: {},
      invitations: { email: this.email },
    }[action];

    try {
      await firstValueFrom(this.http.post('/api/account/' + action, body, {
        headers: { 'Accept-Language': document.documentElement.lang },
      }));
      this.email = '';
      this.password = '';
      if (action === 'logout') {
        this.account.set(null);
        this.profile.set(false);
        await del('shoparoon:account');
        if (userId) {
          await del('shoparoon:lists:' + userId);
          localStorage.removeItem('shoparoon:preferences:' + userId);
        }
      }
      if (action === 'register') {
        this.token = null;
        history.replaceState(null, '', location.pathname + (this.listToken ? '#list=' + this.listToken : ''));
        this.message.set($localize`:@@created:Your account is ready. Sign in with your email address.`);
      } else if (action === 'invitations') {
        this.message.set($localize`:@@sent:Invitation sent.`);
      }
      await this.refresh();
    } catch {
      this.message.set({
        login: $localize`:@@loginFailed:Sign-in failed. Check your email and password.`,
        register: $localize`:@@registrationFailed:This invitation is invalid, expired or already used.`,
        invitations: $localize`:@@sendFailed:The invitation could not be sent.`,
        logout: $localize`:@@logoutFailed:Sign-out failed. Try again.`,
      }[action]);
    } finally {
      this.busy.set(false);
    }
  }
}
