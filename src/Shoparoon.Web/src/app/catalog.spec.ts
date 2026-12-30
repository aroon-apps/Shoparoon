import { catalogEntries, emptyCatalog, findProduct, personalItems, projectCatalog, searchProducts } from './catalog';
import { Change, Item, project, ShoppingList } from './shopping';

describe('Product catalog', () => {
  const catalog = {
    ...emptyCatalog,
    products: [{id: 'carrot', english: ['Carrot'], german: ['Karotten', 'Möhren'], icon: 'Carrot', category: 0}],
  };

  it('keeps both names selectable and recognises the product in a longer description', () => {
    const entries = catalogEntries(catalog, true);
    expect(searchProducts('mö', [], entries, []).map(p => p.name)).toEqual(['Möhren']);
    expect(entries.map(p => p.productId)).toEqual(['carrot', 'carrot']);
    expect(findProduct('Möhren vom Hof', entries)?.icon).toBe('Carrot');
  });

  it('only adds purchases checked by the current user, retaining the chosen name without notes', () => {
    const item: Item = {
      id: 'one', name: 'Möhren', amount: '1 kg', category: 0, note: 'Organic',
      productId: 'carrot', status: 'done', revision: 1, checkedByMe: true,
    };
    const other = {...item, id: 'two', name: 'Karotten', checkedByMe: false};
    const list: ShoppingList = {
      id: 'weekly', name: 'Weekly', owner: true, editable: true, grouped: true, archived: false,
      categoryOrder: '01234', members: [], items: [item, other],
    };
    const finish: Change = { id: 'op', userId: 'owner', listId: list.id, kind: 'finish', items: list.items };
    const result = projectCatalog(catalog, [finish], project([list], finish));
    expect(personalItems(result)).toEqual([{name: 'Möhren', productId: 'carrot', amount: '1 kg', category: 0, icon: undefined}]);
  });

  it('keeps the last amount when a personal icon overrides the catalog', () => {
    const product = { name: 'Karotten', category: 0, productId: 'carrot' };
    const result = personalItems({
      ...catalog, purchases: [{ ...product, amount: '500 g' }], preferences: [{ ...product, icon: 'Leaf' }],
    });
    expect(result).toEqual([{ ...product, amount: '500 g', icon: 'Leaf' }]);
  });
});
