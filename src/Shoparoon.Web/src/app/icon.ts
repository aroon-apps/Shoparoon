import { Directive, input } from '@angular/core';

// Keep this list in sync with the local Google Fonts icon_names subset.
const symbols = [
  'add',
  'archive',
  'arrow_downward',
  'arrow_forward',
  'arrow_upward',
  'bakery_dining',
  'check_box',
  'check_box_outline_blank',
  'close',
  'cloud_off',
  'delete',
  'done_all',
  'eco',
  'egg',
  'emoji_food_beverage',
  'event_upcoming',
  'expand_less',
  'expand_more',
  'grocery',
  'group',
  'history',
  'list',
  'local_cafe',
  'local_drink',
  'lunch_dining',
  'more_horiz',
  'more_vert',
  'nutrition',
  'person',
  'push_pin',
  'ramen_dining',
  'shopping_basket',
] as const;

type SymbolName = typeof symbols[number];

@Directive({
  selector: '[shopIcon]',
  host: {
    class: 'material-symbol',
    'aria-hidden': 'true',
    '[textContent]': 'shopIcon()',
  },
})
export class ShopIcon {
  readonly shopIcon = input.required<SymbolName>();
}

export function product(name: string): SymbolName {
  const match = name.toLowerCase();
  if (/apfel|äpfel|apple/.test(match)) return 'nutrition';
  if (/karotte|möhre|carrot/.test(match)) return 'grocery';
  if (/milch|milk|joghurt|yogurt/.test(match)) return 'local_drink';
  if (/brot|bread|brötchen/.test(match)) return 'bakery_dining';
  if (/banan/.test(match)) return 'nutrition';
  if (/kaffee|coffee/.test(match)) return 'local_cafe';
  if (/tomat|cherr/.test(match)) return 'nutrition';
  if (/eier|egg/.test(match)) return 'egg';
  if (/nudel|pasta/.test(match)) return 'ramen_dining';
  if (/tee|tea|salat/.test(match)) return 'eco';
  if (/käse|cheese/.test(match)) return 'lunch_dining';
  return 'shopping_basket';
}

export function category(name: string) {
  const icon = product(name);
  if (['nutrition', 'grocery', 'eco'].includes(icon)) return 0;
  if (['local_drink', 'egg', 'lunch_dining'].includes(icon)) return 1;
  if (icon === 'bakery_dining') return 2;
  if (['local_cafe', 'ramen_dining'].includes(icon)) return 3;
  return 4;
}
