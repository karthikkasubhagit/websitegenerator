export interface SelectedImage {
  id: string;
  file: File;
  previewUrl: string;
}

const allowedTypes = new Set(['image/jpeg', 'image/png', 'image/webp', 'image/gif']);
const allowedExtensions = new Set(['jpg', 'jpeg', 'png', 'webp', 'gif']);
const maxImageBytes = 5 * 1024 * 1024;
const maxImages = 10;

export function selectImages(fileList: FileList | null, currentCount: number): { images: SelectedImage[]; errors: string[] } {
  const files = Array.from(fileList ?? []);
  const images: SelectedImage[] = [];
  const errors: string[] = [];

  for (const file of files) {
    if (currentCount + images.length >= maxImages) {
      errors.push(`Only ${maxImages} images can be attached to one website.`);
      break;
    }

    const error = validateImage(file);
    if (error) {
      errors.push(error);
      continue;
    }

    images.push({
      id: crypto.randomUUID(),
      file,
      previewUrl: URL.createObjectURL(file)
    });
  }

  return { images, errors };
}

export function validateImage(file: File): string | null {
  const extension = file.name.split('.').pop()?.toLowerCase() ?? '';

  if (extension === 'svg' || file.type === 'image/svg+xml') {
    return `${file.name}: SVG is blocked in Phase 1.`;
  }

  if (!allowedExtensions.has(extension)) {
    return `${file.name}: unsupported file extension.`;
  }

  if (!allowedTypes.has(file.type)) {
    return `${file.name}: unsupported image type.`;
  }

  if (file.size > maxImageBytes) {
    return `${file.name}: file size exceeds 5 MB.`;
  }

  return null;
}

export function revokeImage(image: SelectedImage) {
  URL.revokeObjectURL(image.previewUrl);
}

export function formatBytes(bytes: number) {
  if (bytes < 1024 * 1024) {
    return `${Math.max(1, Math.round(bytes / 1024))} KB`;
  }

  return `${(bytes / 1024 / 1024).toFixed(1)} MB`;
}
