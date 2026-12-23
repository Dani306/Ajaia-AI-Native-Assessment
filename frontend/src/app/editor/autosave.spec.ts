import { HttpErrorResponse } from '@angular/common/http';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { Autosave } from './autosave';

const failure = (status: number) => new HttpErrorResponse({ status, error: { detail: `status ${status}` } });

describe('Autosave', () => {
  let text: string;
  const save = vi.fn();
  const create = () => new Autosave(1, () => ({ type: 'doc', text }), save);
  const type = (autosave: Autosave, value: string) => {
    text = value;
    autosave.changed();
  };

  beforeEach(() => {
    vi.useFakeTimers();
    save.mockReset();
    save.mockImplementation(async (_content, base: number) => ({ version: base + 1 }));
  });
  afterEach(() => vi.useRealTimers());

  it('saves once after typing stops, not on every keystroke', async () => {
    const autosave = create();
    for (const value of ['h', 'he', 'hey']) {
      type(autosave, value);
      await vi.advanceTimersByTimeAsync(300);
    }
    expect(save).not.toHaveBeenCalled();
    await vi.advanceTimersByTimeAsync(1000);
    expect(save).toHaveBeenCalledExactlyOnceWith({ type: 'doc', text: 'hey' }, 1);
    expect(autosave.state()).toBe('saved');
  });

  it('never overlaps saves, and saves edits made while one is running', async () => {
    let finishFirst!: (result: { version: number }) => void;
    save.mockImplementationOnce(() => new Promise((resolve) => (finishFirst = resolve)));
    const autosave = create();
    type(autosave, 'first');
    await vi.advanceTimersByTimeAsync(1000);
    type(autosave, 'second');
    await vi.advanceTimersByTimeAsync(5000);
    expect(save).toHaveBeenCalledTimes(1);

    finishFirst({ version: 2 });
    await vi.advanceTimersByTimeAsync(1000);
    expect(save).toHaveBeenCalledTimes(2);
    expect(save).toHaveBeenLastCalledWith({ type: 'doc', text: 'second' }, 2);
    expect(autosave.hasUnsavedChanges).toBe(false);
  });

  it('keeps the edit and retries by itself when the network fails', async () => {
    save.mockRejectedValueOnce(failure(0));
    const autosave = create();
    type(autosave, 'offline edit');
    await vi.advanceTimersByTimeAsync(1000);
    expect(autosave.state()).toBe('offline');
    expect(autosave.hasUnsavedChanges).toBe(true);

    await vi.advanceTimersByTimeAsync(5000);
    expect(save).toHaveBeenLastCalledWith({ type: 'doc', text: 'offline edit' }, 1);
    expect(autosave.state()).toBe('saved');
  });

  it('stops saving after a conflict so nobody is overwritten', async () => {
    save.mockRejectedValue(failure(409));
    const autosave = create();
    type(autosave, 'mine');
    await vi.advanceTimersByTimeAsync(1000);
    type(autosave, 'mine, more');
    await vi.advanceTimersByTimeAsync(20_000);
    expect(autosave.state()).toBe('conflict');
    expect(save).toHaveBeenCalledTimes(1);
    expect(await autosave.flush()).toBe(false);
  });

  it('flush saves immediately and reports whether everything is saved', async () => {
    const autosave = create();
    type(autosave, 'leaving');
    expect(await autosave.flush()).toBe(true);
    save.mockRejectedValueOnce(failure(403));
    type(autosave, 'no longer allowed');
    expect(await autosave.flush()).toBe(false);
    expect(autosave.state()).toBe('refused');
    expect(autosave.error()).toBe('status 403');
  });
});
