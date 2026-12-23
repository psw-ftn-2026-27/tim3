import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { Analytics } from '../../../../shared/analytics/analytics';
import { PageResult } from '../../../../shared/api/page-result';
import { ImagePicker } from '../../../../shared/images/image-picker/image-picker';
import { ImageUploading } from '../../../../shared/images/image-uploading';
import { serverMessage } from '../../../../shared/util/server-message';
import { AvailableTourDto } from '../../api/social-api-types';
import { BlogAuthoring } from '../blog-authoring';

const TOUR_PAGE_SIZE = 20;

@Component({
  imports: [FormField, ImagePicker, RouterLink],
  selector: 'app-create-blog',
  styleUrl: './create-blog.scss',
  templateUrl: './create-blog.html',
})
export class CreateBlog {
  private readonly blogAuthoring = inject(BlogAuthoring);
  private readonly imageUploading = inject(ImageUploading);
  private readonly analytics = inject(Analytics);
  private readonly router = inject(Router);

  protected readonly form = form(signal({ title: '', description: '', tourSearch: '' }), (path) => {
    required(path.title, { message: 'Title is required.' });
    required(path.description, { message: 'Description is required.' });
  });

  // The typed search text; a picked tour is kept apart so it survives while the list is hidden.
  protected readonly tourSearch = computed(() => this.form.tourSearch().value().trim());
  protected readonly selectedTour = signal<AvailableTourDto | null>(null);

  // A pick counts only while the box still shows its name; editing or emptying the box unlinks
  // it, matching "Remove". This keeps box and selection in step without an effect.
  protected readonly effectiveTour = computed(() => {
    const tour = this.selectedTour();
    return tour !== null && tour.name === this.tourSearch() ? tour : null;
  });

  protected readonly tours = httpResource<PageResult<AvailableTourDto>>(() => {
    const text = this.tourSearch();
    // No request while the box is empty or a tour is already picked (its name fills the box).
    if (text.length === 0 || this.effectiveTour() !== null) {
      return undefined;
    }
    return `/api/social/tour-linking/available-tours?text=${encodeURIComponent(text)}&page=1&pageSize=${TOUR_PAGE_SIZE}`;
  });

  protected selectTour(tour: AvailableTourDto): void {
    this.selectedTour.set(tour);
    this.form.tourSearch().value.set(tour.name);
  }

  protected removeTour(): void {
    this.selectedTour.set(null);
    this.form.tourSearch().value.set('');
  }

  protected readonly images = signal<string[]>([]);

  protected readonly selected = signal<File | null>(null);
  protected readonly uploading = signal(false);

  // The draft the server already has when only its publishing failed.
  protected readonly savedBlogId = signal<string | null>(null);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  // A rejected tour link is shown next to the tour field, apart from other command errors.
  protected readonly tourError = signal<string | null>(null);

  protected pickImage(file: File | null): void {
    this.error.set(null);
    this.selected.set(file);
  }

  protected async uploadImage(): Promise<void> {
    const file = this.selected();
    if (file === null) {
      return;
    }
    this.uploading.set(true);
    this.error.set(null);
    try {
      const saved = await this.imageUploading.upload(file);
      this.images.update((list) => [...list, saved.address]);
      this.selected.set(null);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not upload the image.'));
    } finally {
      this.uploading.set(false);
    }
  }

  protected removeImage(index: number): void {
    this.images.update((list) => list.filter((_, position) => position !== index));
  }

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    await this.save(true);
  }

  protected async saveDraft(): Promise<void> {
    await this.save(false);
  }

  private async save(publish: boolean): Promise<void> {
    this.error.set(null);
    this.tourError.set(null);

    // Leftover search text with no tour picked is ambiguous: make the author pick one or clear
    // the field, so the blog is never saved without the tour they were still typing.
    if (this.effectiveTour() === null && this.tourSearch().length > 0) {
      this.tourError.set('Pick a tour from the list or clear the field.');
      return;
    }

    this.pending.set(true);
    const linkedTour = this.effectiveTour() !== null;
    try {
      const dto = {
        title: this.form.title().value(),
        description: this.form.description().value(),
        images: this.images(),
        tourId: this.effectiveTour()?.tourId ?? null,
      };
      // After a failed publish the draft exists, so a second try changes it instead of adding one.
      let blogId = this.savedBlogId();
      if (blogId === null) {
        blogId = (await this.blogAuthoring.create(dto)).id;
        this.savedBlogId.set(blogId);
      } else {
        await this.blogAuthoring.update(blogId, dto);
      }
      if (publish) {
        await this.blogAuthoring.publish(blogId);
        this.analytics.record('blog_published', { blog_id: blogId });
        await this.router.navigate(['/social', blogId]);
      } else {
        await this.router.navigate(['/social/mine']);
      }
    } catch (failure) {
      if (this.savedBlogId() !== null) {
        this.error.set(
          `${serverMessage(failure, 'Could not publish the blog.')} It is saved as a draft in My blogs.`,
        );
      } else if (linkedTour && failure instanceof HttpErrorResponse && failure.status === 400) {
        // The server rejects an unavailable tour (P2) with 400; show that next to the tour field.
        this.tourError.set(serverMessage(failure, 'This blog cannot be linked to that tour.'));
      } else {
        this.error.set(serverMessage(failure, 'Could not create the blog.'));
      }
    } finally {
      this.pending.set(false);
    }
  }
}
