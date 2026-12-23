import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { DocumentsService } from '../core/documents.service';
import { NewDocumentService } from './new-document.service';

const dropped = (...files: File[]) => files as unknown as FileList;

describe('NewDocumentService', () => {
  const api = { import: vi.fn(async () => ({ id: 'new' })) };
  const router = { navigate: vi.fn(async () => true) };
  let service: NewDocumentService;

  beforeEach(() => {
    vi.clearAllMocks();
    TestBed.configureTestingModule({
      providers: [
        NewDocumentService,
        { provide: DocumentsService, useValue: api },
        { provide: Router, useValue: router },
      ],
    });
    service = TestBed.inject(NewDocumentService);
  });

  it('imports a dropped file and opens it', async () => {
    await service.importDropped(dropped(new File(['# Hi'], 'notes.MD')));
    expect(api.import).toHaveBeenCalledOnce();
    expect(router.navigate).toHaveBeenCalledWith(['/documents', 'new']);
    expect(service.error()).toBe('');
  });

  it.each([
    ['the wrong type', [new File(['x'], 'photo.png')], '“photo.png” can\'t be imported'],
    ['a file over 1 MB', [new File(['a'.repeat(1024 * 1024 + 1)], 'big.txt')], '“big.txt” is too large'],
    ['several files', [new File(['a'], 'a.txt'), new File(['b'], 'b.txt')], 'one file at a time'],
  ])('refuses %s without uploading it', async (_name, files, message) => {
    await service.importDropped(dropped(...files));
    expect(api.import).not.toHaveBeenCalled();
    expect(service.error()).toContain(message);
  });
});
