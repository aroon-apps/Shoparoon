import { Component, input } from '@angular/core';
import {
  mdiBasketOutline,
  mdiFoodAppleOutline,
  mdiCarrot,
  mdiLeaf,
  mdiMushroomOutline,
  mdiFruitCitrus,
  mdiFruitPear,
  mdiFruitGrapesOutline,
  mdiFruitCherries,
  mdiFruitPineapple,
  mdiFruitWatermelon,
  mdiCheese,
  mdiFoodOutline,
  mdiEggOutline,
  mdiFoodDrumstickOutline,
  mdiFoodSteak,
  mdiFish,
  mdiIceCream,
  mdiBreadSliceOutline,
  mdiFoodCroissant,
  mdiCakeVariantOutline,
  mdiCoffeeOutline,
  mdiTeaOutline,
  mdiPasta,
  mdiRice,
  mdiCookieOutline,
  mdiPeanutOutline,
  mdiCupWater,
  mdiCupOutline,
  mdiBottleSodaOutline,
  mdiBeerOutline,
  mdiBottleWineOutline,
  mdiToothbrush,
  mdiToothbrushPaste,
  mdiBottleTonicOutline,
  mdiLotionOutline,
  mdiRazorSingleEdge,
  mdiRazorDoubleEdge,
  mdiDiaperOutline,
  mdiPaperRollOutline,
  mdiSprayBottle,
  mdiTrashCanOutline,
  mdiBatteryOutline,
  mdiCat,
  mdiDog,
} from '@mdi/js';

const mdi: Record<string, string> = {
  BasketOutline: mdiBasketOutline,
  FoodAppleOutline: mdiFoodAppleOutline,
  Carrot: mdiCarrot,
  Leaf: mdiLeaf,
  MushroomOutline: mdiMushroomOutline,
  FruitCitrus: mdiFruitCitrus,
  FruitPear: mdiFruitPear,
  FruitGrapesOutline: mdiFruitGrapesOutline,
  FruitCherries: mdiFruitCherries,
  FruitPineapple: mdiFruitPineapple,
  FruitWatermelon: mdiFruitWatermelon,
  Cheese: mdiCheese,
  FoodOutline: mdiFoodOutline,
  EggOutline: mdiEggOutline,
  FoodDrumstickOutline: mdiFoodDrumstickOutline,
  FoodSteak: mdiFoodSteak,
  Fish: mdiFish,
  IceCream: mdiIceCream,
  BreadSliceOutline: mdiBreadSliceOutline,
  FoodCroissant: mdiFoodCroissant,
  CakeVariantOutline: mdiCakeVariantOutline,
  CoffeeOutline: mdiCoffeeOutline,
  TeaOutline: mdiTeaOutline,
  Pasta: mdiPasta,
  Rice: mdiRice,
  CookieOutline: mdiCookieOutline,
  PeanutOutline: mdiPeanutOutline,
  CupWater: mdiCupWater,
  CupOutline: mdiCupOutline,
  BottleSodaOutline: mdiBottleSodaOutline,
  BeerOutline: mdiBeerOutline,
  BottleWineOutline: mdiBottleWineOutline,
  Toothbrush: mdiToothbrush,
  ToothbrushPaste: mdiToothbrushPaste,
  BottleTonicOutline: mdiBottleTonicOutline,
  LotionOutline: mdiLotionOutline,
  RazorSingleEdge: mdiRazorSingleEdge,
  RazorDoubleEdge: mdiRazorDoubleEdge,
  DiaperOutline: mdiDiaperOutline,
  PaperRollOutline: mdiPaperRollOutline,
  SprayBottle: mdiSprayBottle,
  TrashCanOutline: mdiTrashCanOutline,
  BatteryOutline: mdiBatteryOutline,
  Cat: mdiCat,
  Dog: mdiDog,
};

const custom: Record<string, string> = {
  'banana': 'M5 4c1 7 6 13 16 11C16 25 2 21 5 4ZM5 4 4 2M8 16q5 5 11 1',
  'tomato': 'M12 8C1 3 1 21 12 21S23 3 12 8ZM12 8V3M7 5l5 3 5-3M9 10l3-2 3 2',
  'potato': 'M9 4Q20 0 21 12T9 21Q0 20 4 10Q5 6 9 4ZM9 9h.1M15 14h.1M9 17h.1',
  'cucumber': 'M4 13 13 4a5 5 0 0 1 7 7l-9 9a5 5 0 0 1-7-7ZM7 15l.1-.1M13 10l.1-.1M16 7l.1-.1M12 15l.1-.1',
  'pepper': 'M12 7c-12-5-10 15-3 14l3-1 3 1c7 1 9-19-3-14ZM12 7q-2-4 3-5M9 8q-3 6 0 12m6-12q3 6 0 12',
  'onion': 'M11 3h2l1 4c11 7 5 14-2 14S-1 14 10 7ZM12 7q-8 9 0 14 8-5 0-14',
  'garlic': 'M10 3h4v4q10 3 6 10-2 4-8 4T4 17q-4-7 6-10ZM12 8q-7 7 0 13 7-6 0-13',
  'milk': 'M5 8 9 3h8l2 5v13H5ZM5 8h9l3-5M14 8v13M8 13h3',
  'yogurt': 'M4 6h16M6 6l2 15h8l2-15M7 11h10M4 6q0-3 4-3h9l3 3',
  'butter': 'M3 11 10 6h11v7l-7 5H3ZM3 11h11l7-5M14 11v7',
  'shampoo': 'M9 3h6v4H9ZM9 7q-4 1-4 6v8h14v-8q0-5-4-6M5 14h14M5 18h14',
  'soap': 'M3 12q0-3 4-3h10q4 0 4 3v5q0 3-4 3H7q-4 0-4-3ZM8 5a2 2 0 1 0-4 0 2 2 0 1 0 4 0M15 4h.1M7 14h10',
  'shower-gel': 'M7 3h10v4H7ZM7 7l-2 4v10h14V11l-2-4M12 11q-5 6 0 7 5-1 0-7',
  'deodorant': 'M6 9h12v12H6ZM6 9q0-6 6-6t6 6M6 16h12',
  'laundry': 'M4 21V8l4-2V3h6v3l6 3v12ZM13 10h4v5h-4ZM7 12h3M7 16h3',
  'dish-soap': 'M10 3h4v4h-4ZM10 7l-4 4v10h12V11l-4-4M9 14h6m-6 3h6',
  'sponge': 'M3 8h18v11H3ZM3 11h18M7 15h.1M11 17h.1M16 14h.1M16 4h.1M9 4h.1',
};

export const productIcons = [...Object.keys(custom), ...Object.keys(mdi)];

@Component({
  selector: 'product-icon',
  template: `
    <svg width="20" height="20" viewBox="0 0 24 24" aria-hidden="true">
      @if (custom[icon()]; as path) {
        <path [attr.d]="path" fill="none" stroke="currentColor" stroke-width="1.8"
          stroke-linejoin="round" stroke-linecap="round" />
      } @else {
        <path [attr.d]="mdi[icon()] || mdi['BasketOutline']" fill="currentColor" />
      }
    </svg>
  `,
  styles: ':host { display: inline-flex; }',
})
export class ProductIcon {
  readonly icon = input.required<string>();
  protected readonly custom = custom;
  protected readonly mdi = mdi;
}
