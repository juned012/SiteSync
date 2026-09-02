// src/app/shared/components/phone-input.component.ts
import {
  Component,
  Input,
  forwardRef,
  signal,
  computed,
  ChangeDetectionStrategy,
  HostListener,
  ElementRef,
  inject,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { ControlValueAccessor, NG_VALUE_ACCESSOR, FormsModule } from "@angular/forms";

export interface CountryInfo {
  code: string;
  name: string;
  dialCode: string;
  flag: string;
  sample: string;
}

export const COUNTRIES: CountryInfo[] = [
  { code: "IN", name: "India", dialCode: "+91", flag: "🇮🇳", sample: "98765 43210" },
  { code: "US", name: "United States / Canada", dialCode: "+1", flag: "🇺🇸", sample: "(555) 234-5678" },
  { code: "GB", name: "United Kingdom", dialCode: "+44", flag: "🇬🇧", sample: "7911 123456" },
  { code: "AE", name: "United Arab Emirates", dialCode: "+971", flag: "🇦🇪", sample: "50 123 4567" },
  { code: "SA", name: "Saudi Arabia", dialCode: "+966", flag: "🇸🇦", sample: "50 123 4567" },
  { code: "AU", name: "Australia", dialCode: "+61", flag: "🇦🇺", sample: "412 345 678" },
  { code: "SG", name: "Singapore", dialCode: "+65", flag: "🇸🇬", sample: "8123 4567" },
  { code: "QA", name: "Qatar", dialCode: "+974", flag: "🇶🇦", sample: "3312 3456" },
  { code: "OM", name: "Oman", dialCode: "+968", flag: "🇴🇲", sample: "9123 4567" },
  { code: "KW", name: "Kuwait", dialCode: "+965", flag: "🇰🇼", sample: "5123 4567" },
  { code: "BH", name: "Bahrain", dialCode: "+973", flag: "🇧🇭", sample: "3612 3456" },
  { code: "DE", name: "Germany", dialCode: "+49", flag: "🇩🇪", sample: "151 23456789" },
  { code: "FR", name: "France", dialCode: "+33", flag: "🇫🇷", sample: "6 12 34 56 78" },
  { code: "MY", name: "Malaysia", dialCode: "+60", flag: "🇲🇾", sample: "12-345 6789" },
  { code: "PH", name: "Philippines", dialCode: "+63", flag: "🇵🇭", sample: "917 123 4567" },
  { code: "ZA", name: "South Africa", dialCode: "+27", flag: "🇿🇦", sample: "71 123 4567" },
  { code: "NZ", name: "New Zealand", dialCode: "+64", flag: "🇳🇿", sample: "21 123 4567" },
  { code: "JP", name: "Japan", dialCode: "+81", flag: "🇯🇵", sample: "90 1234 5678" },
  { code: "ES", name: "Spain", dialCode: "+34", flag: "🇪🇸", sample: "612 34 56 78" },
  { code: "IT", name: "Italy", dialCode: "+39", flag: "🇮🇹", sample: "312 345 6789" },
  { code: "BR", name: "Brazil", dialCode: "+55", flag: "🇧🇷", sample: "11 91234-5678" },
  { code: "MX", name: "Mexico", dialCode: "+52", flag: "🇲🇽", sample: "55 1234 5678" },
  { code: "NL", name: "Netherlands", dialCode: "+31", flag: "🇳🇱", sample: "6 12345678" },
  { code: "SE", name: "Sweden", dialCode: "+46", flag: "🇸🇪", sample: "70 123 45 67" },
  { code: "CH", name: "Switzerland", dialCode: "+41", flag: "🇨🇭", sample: "78 123 45 67" },
  { code: "IE", name: "Ireland", dialCode: "+353", flag: "🇮🇪", sample: "83 123 4567" },
  { code: "TR", name: "Turkey", dialCode: "+90", flag: "🇹🇷", sample: "532 123 45 67" },
  { code: "CN", name: "China", dialCode: "+86", flag: "🇨🇳", sample: "138 0013 8000" },
  { code: "ID", name: "Indonesia", dialCode: "+62", flag: "🇮🇩", sample: "812-3456-7890" },
  { code: "BD", name: "Bangladesh", dialCode: "+880", flag: "🇧🇩", sample: "1712-345678" },
  { code: "NP", name: "Nepal", dialCode: "+977", flag: "🇳🇵", sample: "984-1234567" },
  { code: "LK", name: "Sri Lanka", dialCode: "+94", flag: "🇱🇰", sample: "71 234 5678" },
];

@Component({
  selector: "ss-phone-input",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule],
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => SsPhoneInputComponent),
      multi: true,
    },
  ],
  template: `
    <div class="ss-phone-input-container" [class.disabled]="disabled" [class.focused]="isFocused()">
      <!-- Country Trigger Button -->
      <button
        type="button"
        class="country-picker-btn"
        (click)="toggleDropdown($event)"
        [disabled]="disabled"
        [title]="selectedCountry().name + ' (' + selectedCountry().dialCode + ')'"
      >
        <span class="flag-icon">{{ selectedCountry().flag }}</span>
        <span class="dial-code-text">{{ selectedCountry().dialCode }}</span>
        <span class="material-symbols-outlined arrow-icon">arrow_drop_down</span>
      </button>

      <!-- Number Input Field -->
      <input
        type="tel"
        class="phone-text-input"
        [placeholder]="placeholder || selectedCountry().sample"
        [value]="localNumber()"
        [disabled]="disabled"
        (focus)="isFocused.set(true)"
        (blur)="onInputBlur()"
        (input)="onNumberChange($any($event.target).value)"
      />

      <!-- Dropdown Country Selector Menu -->
      @if (isOpen()) {
        <div class="country-dropdown-overlay" (click)="$event.stopPropagation()">
          <div class="country-search-box">
            <span class="material-symbols-outlined search-icon">search</span>
            <input
              type="text"
              class="country-filter-input"
              placeholder="Search country or code..."
              [value]="searchQuery()"
              (input)="searchQuery.set($any($event.target).value)"
              autofocus
            />
          </div>

          <div class="countries-list custom-scroll">
            @for (c of filteredCountries(); track c.code) {
              <div
                class="country-item"
                [class.active]="c.code === selectedCountry().code"
                (click)="selectCountry(c, $event)"
              >
                <span class="c-flag">{{ c.flag }}</span>
                <span class="c-name">{{ c.name }}</span>
                <span class="c-code">{{ c.dialCode }}</span>
              </div>
            }
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    :host {
      display: block;
      width: 100%;
    }

    .ss-phone-input-container {
      position: relative;
      display: flex;
      align-items: stretch;
      width: 100%;
      background: var(--surface);
      border: 1px solid var(--border);
      border-radius: var(--r-md);
      transition: all 0.15s cubic-bezier(0.4, 0, 0.2, 1);

      &:hover:not(.disabled) {
        border-color: var(--border-subtle);
      }

      &.focused {
        border-color: var(--brand-amber);
        box-shadow: 0 0 0 3px var(--brand-amber-subtle);
      }

      &.disabled {
        opacity: 0.6;
        cursor: not-allowed;
      }
    }

    .country-picker-btn {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      padding: 0 10px;
      background: var(--bg-subtle);
      border: none;
      border-right: 1px solid var(--border);
      border-radius: var(--r-md) 0 0 var(--r-md);
      color: var(--text-primary);
      font-size: 13.5px;
      font-weight: 700;
      cursor: pointer;
      flex-shrink: 0;
      transition: background 0.15s ease;

      &:hover:not(:disabled) {
        background: var(--surface-hover);
      }

      .flag-icon {
        font-size: 17px;
        line-height: 1;
      }

      .dial-code-text {
        color: var(--text-secondary);
        font-size: 13px;
        letter-spacing: -0.01em;
      }

      .arrow-icon {
        font-size: 18px;
        color: var(--text-muted);
        margin-left: -2px;
      }
    }

    .phone-text-input {
      flex: 1;
      min-width: 0;
      height: 40px;
      padding: 0 12px;
      border: none;
      background: transparent;
      color: var(--text-primary);
      font-size: 13.5px;
      font-weight: 500;
      font-family: inherit;
      outline: none;

      &::placeholder {
        color: var(--text-muted);
        opacity: 0.7;
      }
    }

    .country-dropdown-overlay {
      position: absolute;
      top: calc(100% + 6px);
      left: 0;
      width: 290px;
      max-width: 90vw;
      max-height: 280px;
      background: var(--surface);
      border: 1px solid var(--border-subtle);
      border-radius: var(--r-lg);
      box-shadow: var(--shadow-xl);
      z-index: 1050;
      display: flex;
      flex-direction: column;
      overflow: hidden;
      animation: popIn 0.14s cubic-bezier(0.16, 1, 0.3, 1);
    }

    @keyframes popIn {
      from { opacity: 0; transform: translateY(-4px) scale(0.98); }
      to { opacity: 1; transform: translateY(0) scale(1); }
    }

    .country-search-box {
      display: flex;
      align-items: center;
      gap: 8px;
      padding: 8px 12px;
      border-bottom: 1px solid var(--border);
      background: var(--bg-subtle);

      .search-icon {
        font-size: 18px;
        color: var(--text-muted);
      }

      .country-filter-input {
        flex: 1;
        background: transparent;
        border: none;
        outline: none;
        color: var(--text-primary);
        font-size: 12.5px;
        font-family: inherit;

        &::placeholder {
          color: var(--text-muted);
        }
      }
    }

    .countries-list {
      flex: 1;
      overflow-y: auto;
      padding: 4px;
      display: flex;
      flex-direction: column;
      gap: 2px;
    }

    .country-item {
      display: flex;
      align-items: center;
      gap: 10px;
      padding: 7px 10px;
      border-radius: var(--r-sm);
      cursor: pointer;
      font-size: 13px;
      color: var(--text-secondary);
      transition: all 0.12s ease;

      .c-flag {
        font-size: 16px;
        line-height: 1;
      }

      .c-name {
        flex: 1;
        white-space: nowrap;
        overflow: hidden;
        text-overflow: ellipsis;
        font-weight: 500;
        color: var(--text-primary);
      }

      .c-code {
        font-size: 12px;
        font-weight: 700;
        color: var(--brand-amber);
      }

      &:hover {
        background: var(--surface-hover);
      }

      &.active {
        background: var(--brand-amber-subtle);
        color: var(--brand-amber);
      }
    }
  `],
})
export class SsPhoneInputComponent implements ControlValueAccessor {
  private el = inject(ElementRef);

  @Input() placeholder = "";

  // Country state: default to India (code: "IN", dialCode: "+91")
  selectedCountry = signal<CountryInfo>(COUNTRIES[0]);
  localNumber = signal<string>("");
  isOpen = signal<boolean>(false);
  isFocused = signal<boolean>(false);
  searchQuery = signal<string>("");
  disabled = false;

  filteredCountries = computed(() => {
    const q = this.searchQuery().trim().toLowerCase();
    if (!q) return COUNTRIES;
    return COUNTRIES.filter(
      (c) =>
        c.name.toLowerCase().includes(q) ||
        c.dialCode.toLowerCase().includes(q) ||
        c.code.toLowerCase().includes(q)
    );
  });

  private onChange: (val: string) => void = () => {};
  private onTouched: () => void = () => {};

  @HostListener("document:click", ["$event"])
  onDocumentClick(event: MouseEvent) {
    if (!this.el.nativeElement.contains(event.target)) {
      this.isOpen.set(false);
      this.searchQuery.set("");
    }
  }

  toggleDropdown(event: MouseEvent) {
    event.stopPropagation();
    if (this.disabled) return;
    this.isOpen.update((v) => !v);
    if (!this.isOpen()) {
      this.searchQuery.set("");
    }
  }

  selectCountry(country: CountryInfo, event: MouseEvent) {
    event.stopPropagation();
    this.selectedCountry.set(country);
    this.isOpen.set(false);
    this.searchQuery.set("");
    this.emitValue();
  }

  onNumberChange(val: string) {
    this.localNumber.set(val);
    this.emitValue();
  }

  onInputBlur() {
    this.isFocused.set(false);
    this.onTouched();
  }

  private emitValue() {
    const num = this.localNumber().trim();
    if (!num) {
      this.onChange("");
      return;
    }
    // Formatted value: e.g. "+91 9876543210" or "+1 (555) 234-5678"
    const dial = this.selectedCountry().dialCode;
    const combined = num.startsWith("+") ? num : `${dial} ${num}`;
    this.onChange(combined);
  }

  // ControlValueAccessor methods
  writeValue(value: any): void {
    if (!value || typeof value !== "string") {
      this.localNumber.set("");
      return;
    }

    const trimmed = value.trim();
    // Check if incoming value starts with any known country dial code
    let matched = false;
    // Sort countries by dial code length descending so +971 matches before +9
    const sorted = [...COUNTRIES].sort((a, b) => b.dialCode.length - a.dialCode.length);
    for (const c of sorted) {
      if (trimmed.startsWith(c.dialCode)) {
        this.selectedCountry.set(c);
        const rest = trimmed.substring(c.dialCode.length).trim();
        this.localNumber.set(rest);
        matched = true;
        break;
      }
    }

    if (!matched) {
      // Default to India (+91)
      this.selectedCountry.set(COUNTRIES[0]);
      this.localNumber.set(trimmed);
    }
  }

  registerOnChange(fn: any): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: any): void {
    this.onTouched = fn;
  }

  setDisabledState?(isDisabled: boolean): void {
    this.disabled = isDisabled;
  }
}
