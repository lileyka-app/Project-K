import { ignoreBenignWindowErrors } from './benign-window-errors.function';

describe('ignoreBenignWindowErrors', () => {
  let target: EventTarget;
  let reached: string[];

  beforeEach(() => {
    target = new EventTarget();
    ignoreBenignWindowErrors(target as unknown as Window);
    reached = [];
    target.addEventListener('error', event => reached.push((event as ErrorEvent).message));
  });

  it('stops the ResizeObserver loop report before later listeners', () => {
    target.dispatchEvent(new ErrorEvent('error', { message: 'ResizeObserver loop completed with undelivered notifications.' }));

    expect(reached).toEqual([]);
  });

  it('lets every other error through', () => {
    target.dispatchEvent(new ErrorEvent('error', { message: 'TypeError: x is undefined' }));

    expect(reached).toEqual(['TypeError: x is undefined']);
  });
});
