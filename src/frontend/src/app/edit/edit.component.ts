import { CommonModule, isPlatformBrowser } from '@angular/common';
import { ChangeDetectorRef, Component, Inject, OnInit, PLATFORM_ID } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiService, GeneratedSiteDto } from '../api.service';
import { formatBytes, revokeImage, SelectedImage, selectImages } from '../shared/image-selection';

@Component({
  selector: 'app-edit',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './edit.component.html',
  styleUrl: './edit.component.scss'
})
export class EditComponent implements OnInit {
  adminAccessKey = '';
  sites: GeneratedSiteDto[] = [];
  selectedSiteId = '';
  updateInstruction = '';
  keepExistingImages = true;
  selectedImages: SelectedImage[] = [];
  validationErrors: string[] = [];
  updatedSite: GeneratedSiteDto | null = null;
  status = 'Idle';
  errorMessage = '';
  isBusy = false;

  readonly formatBytes = formatBytes;

  constructor(
    private readonly api: ApiService,
    private readonly route: ActivatedRoute,
    private readonly changeDetector: ChangeDetectorRef,
    @Inject(PLATFORM_ID) private readonly platformId: object
  ) {}

  get selectedSite() {
    return this.sites.find((site) => site.id === this.selectedSiteId) ?? null;
  }

  ngOnInit() {
    if (!isPlatformBrowser(this.platformId)) {
      return;
    }

    this.adminAccessKey = localStorage.getItem('ai-builder-admin-key') ?? '';
    setTimeout(() => {
      this.api.getGeneratedSites().subscribe({
        next: (sites) => {
          this.sites = sites;
          const requestedId = this.route.snapshot.queryParamMap.get('siteId');
          this.selectedSiteId = requestedId && sites.some((site) => site.id === requestedId)
            ? requestedId
            : sites[0]?.id ?? '';
          this.changeDetector.detectChanges();
        },
        error: () => {
          this.errorMessage = 'Could not load generated website history.';
          this.changeDetector.detectChanges();
        }
      });
    });
  }

  onFilesSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    const currentCount = this.keepExistingImages ? (this.selectedSite?.images.length ?? 0) + this.selectedImages.length : this.selectedImages.length;
    const result = selectImages(input.files, currentCount);
    this.selectedImages = [...this.selectedImages, ...result.images];
    this.validationErrors = result.errors;
    input.value = '';
  }

  removeImage(image: SelectedImage) {
    revokeImage(image);
    this.selectedImages = this.selectedImages.filter((item) => item.id !== image.id);
  }

  async regenerate() {
    this.errorMessage = '';
    this.updatedSite = null;

    if (!this.adminAccessKey.trim()) {
      this.errorMessage = 'Admin access is required.';
      return;
    }

    if (!this.selectedSiteId) {
      this.errorMessage = 'Select a generated website.';
      return;
    }

    if (!this.updateInstruction.trim()) {
      this.errorMessage = 'Update instruction is required.';
      return;
    }

    this.isBusy = true;
    this.status = this.selectedImages.length > 0 ? 'Uploading images' : 'Regenerating website';
    this.storeAdminKey();

    const files = this.selectedImages.map((image) => image.file);
    try {
      let additionalUploadedImageIds: string[] = [];
      if (files.length > 0) {
        const upload = await firstValueFrom(this.api.uploadImages(files, this.adminAccessKey));
        additionalUploadedImageIds = upload.images.map((image) => image.id);
        this.status = 'Regenerating website';
      }

      const site = await firstValueFrom(this.api.regenerateGeneratedSite(
        this.selectedSiteId,
        this.updateInstruction,
        additionalUploadedImageIds,
        this.keepExistingImages,
        this.adminAccessKey
      ));
      this.updatedSite = site;
      this.status = site.status;
      this.selectedImages.forEach(revokeImage);
      this.selectedImages = [];
      this.replaceSite(site);
    } catch (error: any) {
      this.status = 'Failed';
      this.errorMessage = error?.error?.error ?? 'Regeneration failed.';
    } finally {
      this.isBusy = false;
      this.changeDetector.detectChanges();
    }
  }

  private replaceSite(site: GeneratedSiteDto) {
    this.sites = this.sites.map((item) => (item.id === site.id ? site : item));
  }

  private storeAdminKey() {
    if (isPlatformBrowser(this.platformId)) {
      localStorage.setItem('ai-builder-admin-key', this.adminAccessKey.trim());
    }
  }
}
