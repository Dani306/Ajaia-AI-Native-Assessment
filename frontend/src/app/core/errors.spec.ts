import { HttpErrorResponse } from '@angular/common/http';
import { describe, expect, it } from 'vitest';
import { messageFrom } from './errors';

describe('messageFrom', () => {
  it.each([
    ['the API explanation', { status: 403, error: { detail: 'Only the owner can do this.' } }, 'Only the owner can do this.'],
    ['the first field error', { status: 400, error: { errors: { Title: ['Enter a document name.'] } } }, 'Enter a document name.'],
    ['a connection problem', { status: 0 }, "Can't reach the server"],
    ['an ended session', { status: 401, error: { title: 'Unauthorized' } }, "You've been signed out"],
    ['anything unexpected', { status: 500, error: '<html>' }, 'Something went wrong'],
  ])('shows %s', (_name, response, expected) => {
    expect(messageFrom(new HttpErrorResponse(response))).toContain(expected);
  });
});
