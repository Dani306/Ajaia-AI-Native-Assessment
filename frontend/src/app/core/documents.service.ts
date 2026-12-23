import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import type { JSONContent } from '@tiptap/core';
import { firstValueFrom, type Observable } from 'rxjs';
import type { DocumentDetail, DocumentSummary, Permission, SaveResult, Share, User } from './models';
import { STAY_ON_PAGE } from './session.interceptor';

/** Every call to the documents API. Components never use HttpClient directly. */
@Injectable({ providedIn: 'root' })
export class DocumentsService {
  private readonly http = inject(HttpClient);

  list = () => send(this.http.get<DocumentSummary[]>('/api/documents'));

  get = (id: string) => send(this.http.get<DocumentDetail>(`/api/documents/${id}`));

  create = (title?: string, content?: JSONContent) =>
    send(this.http.post<DocumentDetail>('/api/documents', { title, content }));

  import(file: File) {
    const form = new FormData();
    form.append('file', file);
    return send(this.http.post<DocumentDetail>('/api/documents/import', form));
  }

  rename = (id: string, title: string) =>
    send(this.http.patch<DocumentSummary>(`/api/documents/${id}`, { title }));

  saveContent = (id: string, content: JSONContent, baseVersion: number) =>
    send(
      this.http.put<SaveResult>(
        `/api/documents/${id}/content`,
        { content, baseVersion },
        { context: new HttpContext().set(STAY_ON_PAGE, true) },
      ),
    );

  delete = (id: string) => send(this.http.delete<void>(`/api/documents/${id}`));

  otherUsers = () => send(this.http.get<User[]>('/api/users'));

  shares = (id: string) => send(this.http.get<Share[]>(`/api/documents/${id}/shares`));

  share = (id: string, userId: string, permission: Permission) =>
    send(this.http.put<Share>(`/api/documents/${id}/shares/${userId}`, { permission }));

  revoke = (id: string, userId: string) =>
    send(this.http.delete<void>(`/api/documents/${id}/shares/${userId}`));
}

const send = <T>(request: Observable<T>) => firstValueFrom(request);
