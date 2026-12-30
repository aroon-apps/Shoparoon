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
