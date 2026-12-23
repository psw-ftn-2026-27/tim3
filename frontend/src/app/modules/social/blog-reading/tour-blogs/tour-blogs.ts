import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TourBlogsDto } from '../../api/social-api-types';
import { BlogCard } from '../blog-card/blog-card';

@Component({
  imports: [BlogCard, RouterLink],
  selector: 'app-tour-blogs',
  styleUrl: './tour-blogs.scss',
  templateUrl: './tour-blogs.html',
})
export class TourBlogs {
  readonly tourId = input.required<string>();

  protected readonly tourBlogs = httpResource<TourBlogsDto>(
    () => `/api/social/blogs/by-tour/${this.tourId()}?page=1&pageSize=20`,
  );

  protected readonly tourBlogsErrorStatus = computed(() => {
    const failure = this.tourBlogs.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // The value of a failed request cannot be read, so hasValue() is asked first; the title is
  // shown even then.
  protected readonly tourName = computed(() =>
    this.tourBlogs.hasValue() ? this.tourBlogs.value().tourName : 'this tour',
  );

  protected readonly highlighted = computed(() =>
    this.tourBlogs.hasValue() ? this.tourBlogs.value().highlighted : [],
  );

  protected readonly blogs = computed(() =>
    this.tourBlogs.hasValue() ? this.tourBlogs.value().blogs.items : [],
  );
}
