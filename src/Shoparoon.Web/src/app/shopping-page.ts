import { HttpClient } from '@angular/common/http';
import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, DestroyRef, ElementRef, inject, input, OnInit, output, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatTabsModule } from '@angular/material/tabs';
import { SwUpdate } from '@angular/service-worker';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { firstValueFrom } from 'rxjs';
import { ShopIcon } from './icon';
import { catalogEntries, findProduct, Product, searchProducts } from './catalog';
import { ProductIcon, productIcons } from './product-icon';
import { ItemGesture } from './item-gesture';
import { Account, ListStore } from './list-store';
import { Change, Item, Member, ShoppingList, Status } from './shopping';

type Panel = 'lists' | 'new' | 'settings' | 'share' | 'edit' | 'move' | 'copy' | 'finish' | 'history' | 'archive' | 'invite' | 'logout' | 'duplicate' | 'catalog' | 'personal';
type Command = Omit<Change, 'id' | 'userId'>;
const quantity = /^([0-9.,]+\s*(?:kg|g|l|ml|x|×|pcs|Stück))\s+(.+)$/i;

@Component({
  selector: 'shopping-page',
  imports: [FormsModule, MatButtonModule, MatTabsModule, NgTemplateOutlet, ShopIcon, ItemGesture, ProductIcon],
  providers: [ListStore],
  templateUrl: './shopping-page.html',
  styleUrl: './shopping-page.scss',
})
export class ShoppingPage implements OnInit {
  readonly account = input.required<Account>();
  readonly invitation = input<string | null>(null);
  readonly invitationHandled = output<void>();
  readonly profile = output<void>();
  protected readonly store = inject(ListStore);
  private readonly http = inject(HttpClient);
  private readonly destroy = inject(DestroyRef);
  private readonly updates = inject(SwUpdate, { optional: true });
  protected readonly updateReady = signal(false);
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');
  protected readonly icons = productIcons;
  protected readonly entries = computed(() => catalogEntries(this.store.catalog(), document.documentElement.lang === 'de'));
  protected readonly catalogQuery = signal('');
  protected readonly catalogResults = computed(() => searchProducts(this.catalogQuery(), this.store.personal(), this.entries(), []));
  protected duplicate!: Item;
  protected candidate!: Item;
  protected showIcons = false;
  protected readonly editLabel = $localize`:@@editor:Can edit`;
  protected readonly readLabel = $localize`:@@reader:Read only`;
  protected readonly isArchived = (list: ShoppingList) => list.archived && list.owner;
  protected readonly destinationLists = computed(() => this.lists().filter(l => l.editable && l.id !== this.active()?.id));
  protected readonly categories = [
    $localize`:@@produce:Fruit and vegetables`, $localize`:@@chilled:Chilled food`,
    $localize`:@@bakery:Bakery`, $localize`:@@pantry:Pantry`, $localize`:@@other:Other`,
  ];
  protected readonly currentId = signal('');
  protected readonly pinned = signal<string[]>([]);
  protected readonly lists = computed(() => this.store.lists().filter(l => !l.archived)
    .sort((a, b) => Number(this.pinned().includes(b.id)) - Number(this.pinned().includes(a.id))));
  protected readonly active = computed(() => this.lists().find(l => l.id === this.currentId()) ?? this.lists()[0]);
  protected readonly open = computed(() => this.active()?.items.filter(i => i.status === 'open') ?? []);
  protected readonly next = computed(() => this.active()?.items.filter(i => i.status === 'next') ?? []);
  protected readonly done = computed(() => this.active()?.items.filter(i => i.status === 'done') ?? []);
  protected readonly history = computed(() => this.active()?.items.filter(i => i.status === 'history')
    .sort((a, b) => (b.purchasedAt ?? '').localeCompare(a.purchasedAt ?? '')) ?? []);
  protected readonly recent = computed(() => this.store.personal());
  protected readonly groups = computed(() => {
    const list = this.active();
    if (!list?.grouped) return [{ name: '', items: this.open() }];
    return [...list.categoryOrder].map(c => ({
      name: this.categories[+c], items: this.open().filter(i => i.category === +c),
    })).filter(group => group.items.length);
  });
  protected readonly selection = signal<string[]>([]);
  protected readonly panel = signal<Panel | null>(null);
  protected readonly notice = signal('');
  protected readonly undo = signal<Command | null>(null);
  protected readonly ready = signal(false);
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly query = signal('');
  protected readonly suggestions = computed(() => {
    const term = this.query().trim().replace(quantity, '$2');
    return term ? searchProducts(term, this.recent(), this.entries(), this.active()?.items ?? []).slice(0, 5) : [];
  });
  protected tab = 0;
  protected showRecent = false;
  protected draft!: Item;
  protected name = '';
  protected email = '';
  protected canEdit = true;
  protected order = '';
  protected grouped = true;
  private targets: Item[] = [];
  private timer?: ReturnType<typeof setTimeout>;

  private get preferences() {
    return 'shoparoon:preferences:' + this.account().userId;
  }

  async ngOnInit() {
    if (this.updates?.isEnabled) {
      const updates = this.updates;
      updates.versionUpdates.pipe(takeUntilDestroyed(this.destroy)).subscribe(event => {
        if (event.type === 'VERSION_READY') this.updateReady.set(true);
      });
      const check = () => {
        if (!document.hidden && !this.updateReady()) void updates.checkForUpdate().catch(() => {});
      };
      const interval = setInterval(check, 60000);
      document.addEventListener('visibilitychange', check);
      this.destroy.onDestroy(() => {
        clearInterval(interval);
        document.removeEventListener('visibilitychange', check);
      });
      check();
    }
    const prefs = JSON.parse(localStorage.getItem(this.preferences) ?? '{}');
    this.currentId.set(prefs.current ?? '');
    this.pinned.set(prefs.pinned ?? []);
    this.destroy.onDestroy(() => clearTimeout(this.timer));
    try {
      await this.store.start(this.account().userId!);
      if (this.invitation()) this.show('invite');
    } catch {
      this.error.set($localize`:@@localFailure:Local storage is unavailable. Check your browser settings.`);
    } finally {
      this.ready.set(true);
    }
  }

  protected count(list: ShoppingList) {
    return list.items.filter(i => i.status === 'open').length;
  }

  protected reload() {
    if (!this.store.pending()) location.reload();
  }

  private remember() {
    localStorage.setItem(this.preferences, JSON.stringify({current: this.currentId(), pinned: this.pinned()}));
  }

  protected select(id: string) {
    this.close();
    this.currentId.set(id);
    this.selection.set([]);
    this.query.set('');
    this.tab = 0;
    this.undo.set(null);
    this.notice.set('');
    this.remember();
  }

  protected show(panel: Panel, item?: Item) {
    this.error.set('');
    this.panel.set(panel);
    this.showIcons = false;
    if (panel === 'catalog') this.catalogQuery.set('');
    this.name = panel === 'settings' ? this.active().name : '';
    this.order = this.active()?.categoryOrder ?? '01234';
    this.grouped = this.active()?.grouped ?? true;
    if (item) {
      this.draft = {...item, icon: this.iconFor(item), savePersonal: false};
      this.targets = [item];
    } else if (panel === 'move' || panel === 'copy') {
      this.targets = this.open().filter(i => this.selection().includes(i.id));
    }
    if (!this.dialog().nativeElement.open) this.dialog().nativeElement.showModal();
  }

  protected close() {
    this.dialog().nativeElement.close();
    this.panel.set(null);
    this.error.set('');
  }

  protected async save(command: Command, message = '', reverse: Command | null = null) {
    try {
      await this.store.change(command);
      this.close();
      this.selection.set([]);
      this.notice.set(message);
      this.undo.set(reverse);
      clearTimeout(this.timer);
      this.timer = setTimeout(() => {
        this.notice.set('');
        this.undo.set(null);
      }, 6500);
      return true;
    } catch {
      this.error.set($localize`:@@localFailure:Local storage is unavailable. Check your browser settings.`);
      return false;
    }
  }

  protected async create() {
    const name = this.name.trim();
    if (!name) return;
    const listId = crypto.randomUUID();
    if (await this.save({ kind: 'create', listId, name })) this.select(listId);
  }

  protected pin() {
    const id = this.active().id;
    this.pinned.update(ids => ids.includes(id) ? ids.filter(x => x !== id) : [id, ...ids]);
    this.remember();
  }

  protected reorder(index: number, offset: number) {
    const order = [...this.order];
    const [value] = order.splice(index, 1);
    order.splice(index + offset, 0, value);
    this.order = order.join('');
  }

  protected async settings(list: ShoppingList, archived: boolean) {
    const name = list.archived ? list.name : this.name.trim();
    if (!name) return;
    const saved = await this.save({
      kind: 'settings', listId: list.id, name, archived,
      grouped: list.archived ? list.grouped : this.grouped,
      categoryOrder: list.archived ? list.categoryOrder : this.order,
    });
    if (saved && !archived) this.select(list.id);
  }

  protected iconFor(item: Product) {
    return item.icon ?? findProduct(item.name, this.entries())?.icon ?? 'BasketOutline';
  }

  protected customize(product: Product) {
    this.show('personal', {
      ...product, id: crypto.randomUUID(), amount: '', note: '', status: 'open', revision: 0,
    });
  }

  protected add(previous?: Product) {
    const text = this.query().trim();
    if (!previous && !text) return;
    const match = text.match(quantity);
    const name = previous?.name ?? match?.[2] ?? text;
    const key = name.toLowerCase();
    const personal = this.recent().find(p => p.name.toLowerCase() === key);
    const last = this.history().find(i => i.name.toLowerCase() === key);
    const product = personal ?? previous ?? last ?? findProduct(name, this.entries());
    const exact = product?.name.toLowerCase() === key;
    const item: Item = {
      id: crypto.randomUUID(), name, amount: match?.[1] ?? (exact ? product?.amount : '') ?? '', note: '',
      category: product?.category ?? 4, icon: product?.icon ?? 'BasketOutline',
      productId: exact ? product?.productId : undefined, status: 'open', revision: 0,
    };
    const existing = this.active().items.find(i => i.status !== 'history' && (i.name.toLowerCase() === key
      || (item.productId && (i.productId ?? findProduct(i.name, this.entries())?.productId) === item.productId)));
    if (existing) {
      this.candidate = item;
      this.duplicate = existing;
      this.show('duplicate');
      return;
    }
    this.insert(item);
  }

  protected insert(item: Item) {
    void this.save({kind:'add', listId:this.active().id, items:[item]});
    this.query.set('');
    this.tab = 0;
  }

  protected edit() {
    if (!this.draft.name.trim()) return;
    const match = this.entries().find(p => p.name.toLowerCase() === this.draft.name.trim().toLowerCase());
    if (match) this.draft.productId = match.productId;
    else if (this.panel() === 'edit' && this.draft.name !== this.targets[0].name) this.draft.productId = undefined;
    this.query.set('');
    const kind = this.panel() === 'personal' ? 'personal' : 'edit';
    void this.save({ kind, listId: this.active().id, items: [this.draft] });
  }

  protected toggle(item: Item) {
    if (!this.active().editable) return;
    if (this.selection().length) {
      this.selection.update(ids => ids.includes(item.id) ? ids.filter(id => id !== item.id) : [...ids, item.id]);
      return;
    }
    this.status([item], item.status === 'open' ? 'done' : 'open');
  }

  protected hold(item: Item) {
    if (this.active().editable && item.status === 'open' && !this.selection().includes(item.id))
      this.selection.update(ids => [...ids, item.id]);
  }

  protected swipe(item: Item, direction: 'left' | 'right') {
    if (!this.active().editable || this.selection().length || item.status !== 'open') return;
    if (direction === 'left') this.status([item], 'next');
    else this.show('move', item);
  }

  protected get selected() {
    return this.open().filter(i => this.selection().includes(i.id));
  }

  protected status(items: Item[], status: Status) {
    const listId = this.active().id;
    const message = status === 'next' ? $localize`:@@deferred:Saved for next time`
      : status === 'done' ? $localize`:@@checked:Marked as purchased` : $localize`:@@reopened:Back on the list`;
    const change: Command = { kind: 'status', listId, items: items.map(i => ({...i, previousStatus:i.status, status})) };
    const reverse: Command = { kind: 'status', listId, items: items.map(i => ({...i, previousStatus:status, revision:i.revision+1})) };
    void this.save(change, message, reverse);
  }

  protected transfer(destinationId: string) {
    const copying = this.panel() === 'copy';
    if (copying) {
      const items = this.targets.map(i => ({...i, id:crypto.randomUUID(), revision:0, status:'open' as const}));
      void this.save({kind:'add', listId:destinationId, items}, $localize`:@@copied:Items copied`);
    } else {
      const listId = this.active().id;
      void this.save({kind:'move', listId, destinationId, items:this.targets}, $localize`:@@moved:Items moved`,
        {kind:'move', listId:destinationId, destinationId:listId, items:this.targets.map(i => ({...i, revision:i.revision+1}))});
    }
  }

  protected remove(items: Item[]) {
    const listId = this.active().id;
    const restore = items.map(i => ({...i, id:crypto.randomUUID(), revision:0, status:'open' as const}));
    void this.save({kind:'delete', listId, items}, $localize`:@@deleted:Items removed`, {kind:'add', listId, items:restore});
  }

  protected async finish() {
    if (await this.save({kind:'finish', listId:this.active().id, items:[...this.done(), ...this.next()]}))
      this.tab = 0;
  }

  protected async share(member?: Member, remove = false) {
    if (this.busy()) return;
    const email = member?.email ?? this.email.trim();
    if (!email) return;
    this.busy.set(true);
    try {
      await firstValueFrom(this.http.post('/api/lists/' + this.active().id + (remove ? '/remove' : '/members'),
        {email, canEdit: member ? !member.canEdit : this.canEdit},
        {headers:{'Accept-Language':document.documentElement.lang}}));
      this.email = '';
      await this.store.sync();
    } catch {
      this.error.set($localize`:@@sharingFailed:Sharing failed. Check the email address and connection.`);
    } finally {
      this.busy.set(false);
    }
  }

  protected async accept() {
    if (this.busy()) return;
    this.busy.set(true);
    try {
      const result = await firstValueFrom(this.http.post<{listId: string}>('/api/lists/accept', {token:this.invitation()}));
      await this.store.sync();
      this.select(result.listId);
      this.clearInvitation();
    } catch {
      this.error.set($localize`:@@inviteFailed:Check that you signed in with the invited address and that the link is still valid.`);
    } finally {
      this.busy.set(false);
    }
  }

  protected clearInvitation() {
    this.invitationHandled.emit();
    history.replaceState(null, '', location.pathname);
    this.close();
  }

  protected showProfile() {
    if (this.store.pending()) this.show('logout');
    else this.profile.emit();
  }
}
