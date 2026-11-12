import { Injectable, inject } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { RouterStateSnapshot, TitleStrategy } from '@angular/router';

export const APP_NAME = 'Digipac';

export function pageTitle(viewTitle: string | undefined | null): string {
  return viewTitle?.trim() ? `${viewTitle.trim()} · ${APP_NAME}` : APP_NAME;
}

@Injectable({ providedIn: 'root' })
export class DigipacTitleStrategy extends TitleStrategy {
  private readonly title = inject(Title);

  override updateTitle(snapshot: RouterStateSnapshot): void {
    this.title.setTitle(pageTitle(this.buildTitle(snapshot)));
  }
}
