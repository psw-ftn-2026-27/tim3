import { Component, computed, input, output, signal } from '@angular/core';
import { ClubMemberDto } from '../../api/social-api-types';
import { MemberAvatar } from '../member-avatar/member-avatar';

// What the signed-in user may do with one member; the page decides it from the roles.
export interface MemberCommands {
  promote: boolean;
  transfer: boolean;
  remove: boolean;
}

// One member of the crew: a large avatar, the name and the role. The commands the user may run are in
// a menu behind the three dots; Escape, a choice, or focus or a click leaving the menu closes it.
@Component({
  imports: [MemberAvatar],
  selector: 'app-member-card',
  styleUrl: './member-card.scss',
  templateUrl: './member-card.html',
  host: { '(document:keydown.escape)': 'close()' },
})
export class MemberCard {
  readonly member = input.required<ClubMemberDto>();
  readonly commands = input.required<MemberCommands>();
  readonly pending = input.required<boolean>();
  // The transfer of ownership asks first, in the card itself.
  readonly confirmingTransfer = input.required<boolean>();

  readonly promote = output<void>();
  readonly askTransfer = output<void>();
  readonly confirmTransfer = output<void>();
  readonly cancelTransfer = output<void>();
  readonly remove = output<void>();

  protected readonly open = signal(false);
  protected readonly hasCommands = computed(
    () => this.commands().promote || this.commands().transfer || this.commands().remove,
  );
  protected readonly menuId = computed(() => `member-menu-${this.member().userId}`);

  protected close(): void {
    this.open.set(false);
  }

  // The card's glass would hold a full-page backdrop inside the card, so the menu closes when the
  // focus moves out of it instead: a click beside the menu or Tab past its last item.
  protected leave(event: FocusEvent): void {
    const anchor = event.currentTarget as HTMLElement;
    if (!anchor.contains(event.relatedTarget as Node | null)) {
      this.close();
    }
  }

  protected choose(command: 'promote' | 'transfer' | 'remove'): void {
    this.close();
    if (command === 'promote') {
      this.promote.emit();
    } else if (command === 'transfer') {
      this.askTransfer.emit();
    } else {
      this.remove.emit();
    }
  }
}
