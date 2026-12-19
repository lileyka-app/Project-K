/**
 * Keeps the browser's harmless «ResizeObserver loop completed with undelivered notifications» out
 * of Angular's error handler. FullCalendar 7 resizes inside its own observer, the browser reports
 * the skipped frame as a window error, and Angular would log it as an ERROR that is no fault.
 */
export function ignoreBenignWindowErrors(target: Pick<Window, 'addEventListener'> = window): void {
  target.addEventListener('error', event => {
    if (event.message?.startsWith('ResizeObserver loop')) {
      event.stopImmediatePropagation();
    }
  }, { capture: true });
}
