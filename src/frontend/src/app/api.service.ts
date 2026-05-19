import { Injectable } from '@angular/core';
import { from } from 'rxjs';

function resolveApiBaseUrl() {
  if (typeof window !== 'undefined'
    && (window.location.hostname === 'localhost' || window.location.hostname === '127.0.0.1')
    && window.location.port === '4200') {
    return `http://${window.location.hostname}:5002/api`;
  }

  return '/api';
}

export interface UploadedImageDto {
  id: string;
  originalFileName: string;
  contentType: string;
  sizeBytes: number;
  publicUrl: string;
}

export interface UploadImagesResponse {
  tempRequestId: string;
  images: UploadedImageDto[];
}

export interface GeneratedFileDto {
  id: string;
  fileName: string;
  fileType: string;
  filePath: string;
  createdAt: string;
}

export interface GeneratedSiteVersionDto {
  id: string;
  versionNumber: number;
  updateInstruction: string | null;
  filesSnapshotPath: string;
  createdAt: string;
}

export interface GeneratedSiteDto {
  id: string;
  prompt: string;
  slug: string;
  title: string;
  status: string;
  publicUrl: string;
  architectureSummary: string;
  errorMessage: string | null;
  isDeleted: boolean;
  deletedAt: string | null;
  createdAt: string;
  updatedAt: string;
  images: UploadedImageDto[];
  files: GeneratedFileDto[];
  versions: GeneratedSiteVersionDto[];
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly apiBaseUrl = resolveApiBaseUrl();

  uploadImages(files: File[], adminAccessKey: string, tempRequestId?: string) {
    const formData = new FormData();
    files.forEach((file) => formData.append('files', file, file.name));
    if (tempRequestId) {
      formData.append('tempRequestId', tempRequestId);
    }

    return from(this.request<UploadImagesResponse>('/uploads/images', {
      method: 'POST',
      headers: this.adminHeaders(adminAccessKey),
      body: formData
    }));
  }

  createGeneratedSite(prompt: string, uploadedImageIds: string[], adminAccessKey: string) {
    return from(this.request<GeneratedSiteDto>('/generated-sites', {
      method: 'POST',
      headers: this.jsonAdminHeaders(adminAccessKey),
      body: JSON.stringify({ prompt, uploadedImageIds })
    }));
  }

  getGeneratedSites() {
    return from(this.request<GeneratedSiteDto[]>('/generated-sites'));
  }

  getGeneratedSite(id: string) {
    return from(this.request<GeneratedSiteDto>(`/generated-sites/${id}`));
  }

  regenerateGeneratedSite(
    id: string,
    updateInstruction: string,
    additionalUploadedImageIds: string[],
    keepExistingImages: boolean,
    adminAccessKey: string
  ) {
    return from(this.request<GeneratedSiteDto>(`/generated-sites/${id}/regenerate`, {
      method: 'PUT',
      headers: this.jsonAdminHeaders(adminAccessKey),
      body: JSON.stringify({ updateInstruction, additionalUploadedImageIds, keepExistingImages })
    }));
  }

  archiveGeneratedSite(id: string, adminAccessKey: string) {
    return from(this.request<void>(`/generated-sites/${id}`, {
      method: 'DELETE',
      headers: this.adminHeaders(adminAccessKey)
    }));
  }

  private adminHeaders(adminAccessKey: string) {
    const value = adminAccessKey.trim();
    return {
      'X-Admin-Api-Key': value,
      'X-Admin-Password': value
    };
  }

  private jsonAdminHeaders(adminAccessKey: string) {
    return {
      ...this.adminHeaders(adminAccessKey),
      'Content-Type': 'application/json'
    };
  }

  private async request<T>(path: string, init?: RequestInit): Promise<T> {
    const response = await fetch(`${this.apiBaseUrl}${path}`, init);
    if (!response.ok) {
      let message = `Request failed with status ${response.status}.`;
      try {
        const body = await response.json();
        message = body?.error ?? message;
      } catch {
      }

      throw { error: { error: message }, status: response.status };
    }

    if (response.status === 204) {
      return undefined as T;
    }

    return await response.json() as T;
  }
}
