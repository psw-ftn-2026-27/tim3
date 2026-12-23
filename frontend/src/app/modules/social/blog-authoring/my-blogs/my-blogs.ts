import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Analytics } from '../../../../shared/analytics/analytics';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import { BlogDto } from '../../api/social-api-types';
import { BlogAuthoring } from '../blog-authoring';

@Component({
  imports: [RouterLink],
  selector: 'app-my-blogs',
  styleUrl: './my-blogs.scss',
  templateUrl: './my-blogs.html',
})
export class MyBlogs {
  private readonly blogAuthoring = inject(BlogAuthoring);
  private readonly analytics = inject(Analytics);

  protected readonly blogs = httpResource<BlogDto[]>(() => '/api/social/blogs/mine');

  protected readonly blogsErrorStatus = computed(() => {
    const failure = this.blogs.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly pending = signal(false);
  // A failed command shows under the row whose button started it.
  protected readonly rowError = signal<{ rowId: string; message: string } | null>(null);

  // The blog whose row asks the author to confirm, because an archived blog never opens again.
  protected readonly confirmingArchiveId = signal<string | null>(null);

  protected askToArchive(blogId: string): void {
    this.rowError.set(null);
    this.confirmingArchiveId.set(blogId);
    focusElement('archive-question');
  }

  protected async publish(blogId: string): Promise<void> {
    this.pending.set(true);
    this.rowError.set(null);
    try {
      await this.blogAuthoring.publish(blogId);
      this.analytics.record('blog_published', { blog_id: blogId });
      this.blogs.reload();
    } catch (failure) {
      this.rowError.set({
        rowId: blogId,
        message: serverMessage(failure, 'Could not publish the blog.'),
      });
    } finally {
      this.pending.set(false);
    }
  }

  protected async archive(blogId: string): Promise<void> {
    this.confirmingArchiveId.set(null);
    this.pending.set(true);
    this.rowError.set(null);
    try {
      await this.blogAuthoring.archive(blogId);
      this.blogs.reload();
    } catch (failure) {
      this.rowError.set({
        rowId: blogId,
        message: serverMessage(failure, 'Could not archive the blog.'),
      });
    } finally {
      this.pending.set(false);
    }
  }
}
