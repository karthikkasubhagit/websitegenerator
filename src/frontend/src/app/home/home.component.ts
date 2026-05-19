import { CommonModule, isPlatformBrowser } from '@angular/common';
import { ChangeDetectorRef, Component, Inject, OnInit, PLATFORM_ID } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiService, GeneratedSiteDto } from '../api.service';
import { formatBytes, revokeImage, SelectedImage, selectImages } from '../shared/image-selection';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './home.component.html',
  styleUrl: './home.component.scss'
})
export class HomeComponent implements OnInit {
  adminAccessKey = '';
  prompt = '';
  selectedImages: SelectedImage[] = [];
  validationErrors: string[] = [];
  generatedSite: GeneratedSiteDto | null = null;
  history: GeneratedSiteDto[] = [];
  status = 'Idle';
  errorMessage = '';
  isBusy = false;

  readonly formatBytes = formatBytes;

  constructor(
    private readonly api: ApiService,
    private readonly changeDetector: ChangeDetectorRef,
    @Inject(PLATFORM_ID) private readonly platformId: object
  ) {}

  ngOnInit() {
    if (!isPlatformBrowser(this.platformId)) {
      return;
    }

    this.adminAccessKey = localStorage.getItem('ai-builder-admin-key') ?? '';
    setTimeout(() => this.loadHistory());
  }

  onFilesSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    const result = selectImages(input.files, this.selectedImages.length);
    this.selectedImages = [...this.selectedImages, ...result.images];
    this.validationErrors = result.errors;
    input.value = '';
  }

  removeImage(image: SelectedImage) {
    revokeImage(image);
    this.selectedImages = this.selectedImages.filter((item) => item.id !== image.id);
  }

  async generate() {
    this.errorMessage = '';
    this.generatedSite = null;
    this.validationErrors = [];

    if (!this.adminAccessKey.trim()) {
      this.errorMessage = 'Admin access is required.';
      return;
    }

    if (!this.prompt.trim()) {
      this.errorMessage = 'Prompt is required.';
      return;
    }

    this.isBusy = true;
    this.status = this.selectedImages.length > 0 ? 'Uploading images' : 'Generating website';
    this.storeAdminKey();

    const files = this.selectedImages.map((image) => image.file);
    try {
      let uploadedImageIds: string[] = [];
      if (files.length > 0) {
        const upload = await firstValueFrom(this.api.uploadImages(files, this.adminAccessKey));
        uploadedImageIds = upload.images.map((image) => image.id);
        this.status = 'Generating website';
      }

      const site = await firstValueFrom(this.api.createGeneratedSite(this.prompt, uploadedImageIds, this.adminAccessKey));
      this.generatedSite = site;
      this.status = site.status;
      this.selectedImages.forEach(revokeImage);
      this.selectedImages = [];
      this.loadHistory();
    } catch (error: any) {
      this.status = 'Failed';
      this.errorMessage = error?.error?.error ?? 'Generation failed.';
    } finally {
      this.isBusy = false;
      this.changeDetector.detectChanges();
    }
  }

  loadHistory() {
    this.api.getGeneratedSites().subscribe({
      next: (sites) => {
        this.history = sites;
        this.changeDetector.detectChanges();
      },
      error: () => {
        this.history = [];
        this.changeDetector.detectChanges();
      }
    });
  }

  archive(site: GeneratedSiteDto) {
    if (!this.adminAccessKey.trim()) {
      this.errorMessage = 'Admin access is required.';
      return;
    }

    this.storeAdminKey();
    this.api.archiveGeneratedSite(site.id, this.adminAccessKey).subscribe({
      next: () => this.loadHistory(),
      error: (error) => {
        this.errorMessage = error?.error?.error ?? 'Archive failed.';
        this.changeDetector.detectChanges();
      }
    });
  }

  private storeAdminKey() {
    if (isPlatformBrowser(this.platformId)) {
      localStorage.setItem('ai-builder-admin-key', this.adminAccessKey.trim());
    }
  }
}
