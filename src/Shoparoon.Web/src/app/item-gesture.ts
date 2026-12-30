import { Directive, ElementRef, inject, OnDestroy, output } from '@angular/core';

@Directive({
  selector: '[itemGesture]',
  host: {
    '(pointerdown)': 'start($event)',
    '(pointermove)': 'move($event)',
    '(pointerup)': 'end($event)',
    '(pointercancel)': 'reset()',
    '(lostpointercapture)': 'reset()',
    '(click)': 'click($event)',
    '(contextmenu)': '$event.preventDefault()',
  },
})
export class ItemGesture implements OnDestroy {
  readonly tap = output<void>();
  readonly hold = output<void>();
  readonly swipe = output<'left' | 'right'>();
  private readonly element = inject<ElementRef<HTMLButtonElement>>(ElementRef).nativeElement;
  private gesture?: { x: number; y: number; id: number; dx: number };
  private timer?: ReturnType<typeof setTimeout>;
  private suppressClick = false;

  start(event: PointerEvent) {
    if (event.button !== 0 || !event.isPrimary) return;
    this.reset();
    this.suppressClick = false;
    this.gesture = { x: event.clientX, y: event.clientY, id: event.pointerId, dx: 0 };
    this.element.setPointerCapture(event.pointerId);
    this.timer = setTimeout(() => {
      this.suppressClick = true;
      this.reset();
      this.hold.emit();
    }, 500);
  }

  move(event: PointerEvent) {
    const gesture = this.gesture;
    if (!gesture || gesture.id !== event.pointerId) return;
    const dx = event.clientX - gesture.x;
    const dy = event.clientY - gesture.y;
    if (Math.abs(dx) + Math.abs(dy) < 10) return;
    clearTimeout(this.timer);
    if (Math.abs(dy) > Math.abs(dx)) {
      this.suppressClick = true;
      this.reset();
      return;
    }
    gesture.dx = dx;
    this.element.style.transform = 'translateX(' + Math.max(-180, Math.min(180, dx)) + 'px)';
    this.element.parentElement?.setAttribute('data-swipe', dx < 0 ? 'left' : 'right');
  }

  end(event: PointerEvent) {
    const gesture = this.gesture;
    if (!gesture || gesture.id !== event.pointerId) return;
    this.reset();
    this.suppressClick = Math.abs(gesture.dx) > 10;
    if (Math.abs(gesture.dx) >= 64) this.swipe.emit(gesture.dx < 0 ? 'left' : 'right');
  }

  click(event: MouseEvent) {
    if (!this.suppressClick || event.detail === 0) this.tap.emit();
    this.suppressClick = false;
  }

  reset() {
    clearTimeout(this.timer);
    this.gesture = undefined;
    this.element.style.transform = '';
    this.element.parentElement?.removeAttribute('data-swipe');
  }

  ngOnDestroy() {
    this.reset();
  }
}
