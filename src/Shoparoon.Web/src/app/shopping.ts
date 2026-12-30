export type Status = 'open' | 'done' | 'next' | 'history';

export interface Item {
  id: string;
  name: string;
  amount: string;
  note: string;
  category: number;
  status: Status;
  revision: number;
  purchasedAt?: string;
  productId?: string;
  icon?: string;
  checkedByMe?: boolean;
  savePersonal?: boolean;
}

export interface Member {
  email: string;
  canEdit: boolean;
  pending: boolean;
}

export interface ShoppingList {
  id: string;
  name: string;
  owner: boolean;
  editable: boolean;
  archived: boolean;
  grouped: boolean;
  categoryOrder: string;
  members: Member[] | null;
  items: Item[];
}

export interface Change {
  id: string;
  userId: string;
  listId: string;
  kind: 'create' | 'settings' | 'add' | 'edit' | 'delete' | 'move' | 'status' | 'finish' | 'personal';
  name?: string;
  grouped?: boolean;
  categoryOrder?: string;
  archived?: boolean;
  destinationId?: string;
  items?: (Item & {previousStatus?: Status})[];
}

export function project(lists: ShoppingList[], change: Change): ShoppingList[] {
  if (change.kind === 'personal') return lists;
  const result = structuredClone(lists);
  const list = result.find(l => l.id === change.listId);
  if (change.kind === 'create' && !list) {
    result.push({
      id: change.listId, name: change.name!, owner: true, editable: true, archived: false,
      categoryOrder: '01234', grouped: true, members: [], items: [],
    });
  }
  if (!list) return result;
  if (change.kind === 'settings') {
    list.name = change.name!;
    list.archived = change.archived!;
    list.grouped = change.grouped!;
    list.categoryOrder = change.categoryOrder!;
  }
  for (const input of change.items ?? []) {
    const item = list.items.find(i => i.id === input.id);
    if (change.kind === 'add' && !item) {
      list.items.push({...input, revision: 1});
      continue;
    }
    if (!item) continue;
    if (change.kind === 'delete' || change.kind === 'move') {
      list.items = list.items.filter(i => i.id !== item.id);
      if (change.kind === 'move') {
        result.find(l => l.id === change.destinationId)?.items.push({...item, revision: item.revision + 1});
      }
      continue;
    }
    if (change.kind === 'status' && item.status === input.status) continue;
    if (change.kind === 'edit') Object.assign(item, input);
    if (change.kind === 'status') {
      item.status = input.status;
      item.checkedByMe = input.status === 'done';
    }
    if (change.kind === 'finish') {
      item.status = item.status === 'done' ? 'history' : 'open';
      if (item.status === 'history') item.purchasedAt = new Date().toISOString();
    }
    item.revision++;
  }
  return result;
}

export function recentItems(list: ShoppingList): Item[] {
  const seen = new Set(list.items.filter(i => i.status !== 'history').map(i => i.name.toLowerCase()));
  return list.items.filter(i => i.status === 'history')
    .sort((a, b) => (b.purchasedAt ?? '').localeCompare(a.purchasedAt ?? ''))
    .filter(i => {
      const key = i.name.toLowerCase();
      if (seen.has(key)) return false;
      seen.add(key);
      return true;
    });
}
