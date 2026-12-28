import { Injectable, signal } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';

export interface Language {
  code: string;
  label: string;
}

export const LANGUAGES: Language[] = [
  { code: 'en', label: 'English' },
  { code: 'es', label: 'Español' }
];

export const DEFAULT_LANGUAGE = 'es';

const STORAGE_KEY = 'chosenLanguage';

@Injectable({ providedIn: 'root' })
export class LanguageService {
  readonly languages = LANGUAGES;
  readonly current = signal(DEFAULT_LANGUAGE);

  constructor(private translate: TranslateService) {}

  async init(): Promise<void> {
    await this.apply(this.stored() ?? DEFAULT_LANGUAGE);
  }

  async use(code: string): Promise<void> {
    const language = await this.apply(code);
    try {
      localStorage.setItem(STORAGE_KEY, language);
    } catch {
    }
  }

  private async apply(code: string): Promise<string> {
    const language = LANGUAGES.some(l => l.code === code) ? code : DEFAULT_LANGUAGE;
    await firstValueFrom(this.translate.use(language));
    this.current.set(language);
    document.documentElement.lang = language;
    return language;
  }

  private stored(): string | null {
    try {
      return localStorage.getItem(STORAGE_KEY);
    } catch {
      return null;
    }
  }
}
