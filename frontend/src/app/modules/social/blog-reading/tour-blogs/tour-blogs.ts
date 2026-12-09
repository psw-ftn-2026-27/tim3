import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { BlogDto } from '../../api/social-api-types';
import { BlogCard } from '../blog-card/blog-card';

@Component({
  imports: [BlogCard, RouterLink],
  selector: 'app-tour-blogs',
  styleUrl: './tour-blogs.scss',
  templateUrl: './tour-blogs.html',
})
export class TourBlogs {
  readonly tourId = input.required<string>();

  protected readonly blogs = httpResource<PageResult<BlogDto>>(
    () => `/api/social/blogs/by-tour/${this.tourId()}?page=1&pageSize=20`,
  );

  protected readonly blogsErrorStatus = computed(() => {
    const failure = this.blogs.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // The shared tour name travels on each blog; the first one is enough for the header.
  protected readonly tourName = computed(
    () => this.blogs.value()?.items[0]?.tourName ?? 'this tour',
  );
}
