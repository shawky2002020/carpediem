// The incoming view fades in without changing the geometry of fixed or sticky controls.
export class RouteMotion {
  private current: Animation | undefined;
  private frame: number | undefined;
  private preference: MediaQueryList | undefined;

  enter(main: HTMLElement): void {
    this.cancel();
    if (!this.preference && typeof window.matchMedia === 'function') {
      this.preference = window.matchMedia('(prefers-reduced-motion: reduce)');
      this.preference.addEventListener('change', this.onPreferenceChange);
    }
    if (this.preference?.matches) return;

    this.frame = requestAnimationFrame(() => {
      this.frame = undefined;
      const view = main.querySelector<HTMLElement>('router-outlet + *');
      if (!view || !view.animate) return;
      const style = getComputedStyle(main);
      const duration = Number.parseFloat(style.getPropertyValue('--cd-motion-route-duration'));
      const opacity = style.getPropertyValue('--cd-motion-route-opacity').trim();
      const easing = style.getPropertyValue('--cd-ease-enter').trim();
      if (duration > 0) this.current = view.animate([{ opacity }, { opacity: 1 }], { duration, easing });
    });
  }

  destroy(): void {
    this.cancel();
    this.preference?.removeEventListener('change', this.onPreferenceChange);
  }

  private readonly onPreferenceChange = (event: MediaQueryListEvent): void => {
    if (event.matches) this.cancel();
  };

  private cancel(): void {
    if (this.frame !== undefined) cancelAnimationFrame(this.frame);
    this.frame = undefined;
    this.current?.cancel();
    this.current = undefined;
  }
}
