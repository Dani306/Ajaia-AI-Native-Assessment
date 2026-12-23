import type { JSONContent } from '@tiptap/core';

export type Permission = 'viewer' | 'editor';
export type AccessLevel = Permission | 'owner';

export interface User {
  id: string;
  name: string;
  email: string;
}

export interface DocumentSummary {
  id: string;
  title: string;
  access: AccessLevel;
  owner: User;
  shareCount: number;
  createdAt: string;
  updatedAt: string;
}

export interface DocumentDetail extends DocumentSummary {
  version: number;
  content: JSONContent;
}

export interface SaveResult {
  version: number;
  updatedAt: string;
}

export interface Share {
  user: User;
  permission: Permission;
  createdAt: string;
}
