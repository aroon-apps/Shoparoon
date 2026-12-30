import { Change, Item, project, recentItems, ShoppingList } from './shopping';

describe('Shopping list changes', () => {
  const item: Item = {
    id: 'bread', name: 'Bread', amount: '2 ×', note: 'Sliced', category: 2, status: 'open', revision: 1,
  };
  const list: ShoppingList = {
    id: 'weekly', name: 'Weekly', owner: true, editable: true, grouped: true, archived: false,
    categoryOrder: '01234', members: [], items: [item],
  };
  const command: Change = { id: 'operation', userId: 'owner', listId: list.id, kind: 'status' };

  it('retains all deferred details and only records purchased items when finishing', () => {
    const bought: Item = { ...item, id: 'milk', name: 'Milk', status: 'done' };
    const open: Item = { ...item, id: 'eggs', name: 'Eggs' };
    const deferred: Item = { ...item, status: 'next' };
    const [result] = project([{ ...list, items: [deferred, bought, open] }], {
      ...command, kind: 'finish', items: [deferred, bought],
    });
    expect(result.items[0]).toEqual({ ...item, revision: 2 });
    expect(result.items[1].status).toBe('history');
    expect(result.items[2]).toEqual(open);
    expect(recentItems(result).map(x => x.name)).toEqual(['Milk']);
  });

  it('does not toggle the status back or increment the revision twice on replay', () => {
    const check: Change = { ...command, items: [{ ...item, status: 'done', previousStatus: 'open' }] };
    const once = project([list], check);
    expect(project(once, check)).toEqual(once);
    expect(list.items[0].status).toBe('open');
  });

  it('moves an item to another list with its details intact', () => {
    const target = { ...list, id: 'party', items: [] };
    const [source, destination] = project([list, target], {
      ...command, kind: 'move', destinationId: target.id, items: [item],
    });
    expect(source.items).toHaveLength(0);
    expect(destination.items).toEqual([{ ...item, revision: 2 }]);
  });
});
