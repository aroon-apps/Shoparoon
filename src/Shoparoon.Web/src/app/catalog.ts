import { Change, Item, ShoppingList } from './shopping';

export interface Product {
  name: string;
  amount?: string;
  productId?: string;
  category: number;
  icon?: string;
}

interface CatalogEntry {
  id: string;
  english: string[];
  german: string[];
  category: number;
  icon: string;
}

export interface Catalog {
  products: CatalogEntry[];
  preferences: Product[];
  purchases: Product[];
}

export const emptyCatalog: Catalog = { products: [], preferences: [], purchases: [] };

export function catalogEntries(catalog: Catalog, german: boolean): Product[] {
  return catalog.products.flatMap(p => (german ? p.german : p.english)
    .map(name => ({ name, category: p.category, icon: p.icon, productId: p.id })));
}

export function projectCatalog(catalog: Catalog, queue: Change[], lists: ShoppingList[]): Catalog {
  const purchases = new Map(catalog.purchases.map(p => [p.name.toLowerCase(), p]));
  const preferences = new Map(catalog.preferences.map(p => [p.name.toLowerCase(), p]));
  const finished = new Set<string>();
  for (const change of queue) {
    for (const item of change.items ?? []) {
      if (change.kind === 'finish') finished.add(item.id);
      if (change.kind === 'personal' || (item.savePersonal && (change.kind === 'add' || change.kind === 'edit'))) {
        const {name, icon, category, productId} = item;
        preferences.set(name.toLowerCase(), {name, icon, category, productId});
      }
    }
  }
  const localPurchases = lists.flatMap(l => l.items)
    .filter(i => i.status === 'history' && i.checkedByMe && finished.has(i.id))
    .sort((a, b) => (a.purchasedAt ?? '').localeCompare(b.purchasedAt ?? ''));
  for (const item of localPurchases) {
    const {name, icon, category, productId, amount} = item;
    purchases.set(name.toLowerCase(), {name, icon, category, productId, amount});
  }
  return { ...catalog, preferences: [...preferences.values()], purchases: [...purchases.values()] };
}

export function personalItems(catalog: Catalog): Product[] {
  const result = new Map(catalog.purchases.map(p => [p.name.toLowerCase(), p]));
  for (const p of catalog.preferences) {
    const key = p.name.toLowerCase();
    result.set(key, { ...result.get(key), ...p });
  }
  return [...result.values()];
}

export function findProduct(name: string, entries: Product[]): Product | undefined {
  const key = name.toLowerCase();
  const exact = entries.find(p => p.name.toLowerCase() === key);
  if (exact) return exact;
  const words = key.split(/[^\p{L}\p{N}]+/u);
  const matches = entries.filter(p => words.includes(p.name.toLowerCase()));
  if (new Set(matches.map(p => p.productId ?? p.name)).size === 1) return matches[0];
  return undefined;
}

export function searchProducts(query: string, personal: Product[], entries: Product[], items: Item[]): Product[] {
  const term = query.trim().toLowerCase();
  const seen = new Set<string>();
  return [...personal, ...items, ...entries].filter(p => {
    const key = p.name.toLowerCase();
    if (!key.includes(term) || seen.has(key)) return false;
    seen.add(key);
    return true;
  });
}
