import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { computed, DestroyRef, inject, Injectable, signal } from '@angular/core';
import { get, update } from 'idb-keyval';
import { firstValueFrom, timeout } from 'rxjs';
import { Change, project, ShoppingList } from './shopping';
import { Catalog, emptyCatalog, personalItems, projectCatalog } from './catalog';

interface Cache {
  lists: ShoppingList[];
  queue: Change[];
  catalog?: Catalog;
}

export interface Account {
  email: string | null;
  userId: string | null;
  administrator: boolean;
}

@Injectable()
export class ListStore {
  private readonly http = inject(HttpClient);
  private readonly destroy = inject(DestroyRef);
  private readonly cache = signal<Cache>({ lists: [], queue: [] });
  readonly lists = computed(() => this.cache().queue.reduce(project, this.cache().lists));
  readonly pending = computed(() => this.cache().queue.length);
  readonly catalog = computed(() => this.cache().catalog ?? emptyCatalog);
  readonly personal = computed(() => personalItems(projectCatalog(this.catalog(), this.cache().queue, this.lists())));
  readonly offline = signal(false);
  readonly error = signal('');
  readonly expired = signal(false);
  private userId = '';
  private syncing?: Promise<void>;
  private requested = false;
  private disposed = false;

  async start(userId: string) {
    this.userId = userId;
    const resume = () => { if (!document.hidden) void this.sync(); };
    const timer = setInterval(resume, 12000);
    window.addEventListener('online', resume);
    document.addEventListener('visibilitychange', resume);
    this.destroy.onDestroy(() => {
      this.disposed = true;
      clearInterval(timer);
      window.removeEventListener('online', resume);
      document.removeEventListener('visibilitychange', resume);
    });
    await this.sync();
  }

  private get key() {
    return 'shoparoon:lists:' + this.userId;
  }

  async change(input: Omit<Change, 'id' | 'userId'>) {
    const entry = { ...input, id: crypto.randomUUID(), userId: this.userId };
    await this.save(state => ({ ...state, queue: [...state.queue, entry] }));
    void this.sync();
  }

  private async save(apply: (state: Cache) => Cache) {
    let next!: Cache;
    await update<Cache>(this.key, state => {
      next = apply(state ?? this.cache());
      return next;
    });
    this.cache.set(next);
  }

  async sync() {
    if (this.disposed || !this.userId) return;
    this.requested = true;
    if (this.syncing) return this.syncing;
    this.syncing = this.drain();
    try {
      await this.syncing;
    } finally {
      this.syncing = undefined;
      if (this.requested && !this.disposed) void this.sync();
    }
  }

  private async drain() {
    while (this.requested && !this.disposed) {
      this.requested = false;
      await this.refresh();
    }
  }

  private async refresh() {
    try {
      const account = await firstValueFrom(this.http.get<Account>('/api/account/').pipe(timeout(10000)));
      if (account.userId !== this.userId) {
        this.expired.set(true);
        return;
      }
      this.expired.set(false);
      const state = await get<Cache>(this.key) ?? this.cache();
      if (state.queue.length) this.cache.set(state);
      while (this.cache().queue.length && !this.disposed) {
        const change = this.cache().queue[0];
        try {
          await firstValueFrom(this.http.post('/api/lists/changes', change).pipe(timeout(10000)));
          if (this.disposed) return;
          await this.save(state => {
            if (!state.queue.some(c => c.id === change.id)) return state;
            const lists = project(state.lists, change);
            const catalog = projectCatalog(state.catalog ?? emptyCatalog, [change], lists);
            return {
              lists,
              catalog,
              queue: state.queue.filter(c => c.id !== change.id),
            };
          });
        } catch (error) {
          if (!(error instanceof HttpErrorResponse) || ![400, 403, 409].includes(error.status)) throw error;
          this.error.set($localize`:@@conflict:This change could not be applied. Check the latest list and try again.`);
          await this.save(state => ({...state, queue: state.queue.filter(c => c.id !== change.id)}));
        }
      }
      if (this.disposed) return;
      const lists = await firstValueFrom(this.http.get<ShoppingList[]>('/api/lists/').pipe(timeout(10000)));
      const catalog = await firstValueFrom(this.http.get<Catalog>('/api/lists/catalog').pipe(timeout(10000)));
      if (!this.disposed) await this.save(current => ({ lists, catalog, queue: current.queue }));
      this.offline.set(false);
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 401) this.expired.set(true);
      else {
        this.offline.set(true);
        this.cache.set(await get<Cache>(this.key) ?? this.cache());
      }
    }
  }
}
