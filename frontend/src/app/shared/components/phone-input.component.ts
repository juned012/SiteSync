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
import {
  ControlValueAccessor,
  NG_VALUE_ACCESSOR,
  NG_VALIDATORS,
  Validator,
  AbstractControl,
  ValidationErrors,
  FormsModule,
} from "@angular/forms";

export interface CountryInfo {
  code: string;
  name: string;
  dialCode: string;
  flag: string;
  sample: string;
  minLength: number;
  maxLength: number;
  pattern?: RegExp;
  hint: string;
  stripLeadingZero?: boolean;
}

export const COUNTRIES: CountryInfo[] = [
  {
    code: "IN",
    name: "India",
    dialCode: "+91",
    flag: "🇮🇳",
    sample: "98765 43210",
    minLength: 10,
    maxLength: 10,
    pattern: /^[6-9]\d{9}$/,
    hint: "10 digits starting with 6, 7, 8, or 9",
    stripLeadingZero: true,
  },
  {
    code: "US",
    name: "United States / Canada",
    dialCode: "+1",
    flag: "🇺🇸",
    sample: "555 234 5678",
    minLength: 10,
    maxLength: 10,
    pattern: /^[2-9]\d{9}$/,
    hint: "10 digits (North America)",
    stripLeadingZero: false,
  },
  {
    code: "GB",
    name: "United Kingdom",
    dialCode: "+44",
    flag: "🇬🇧",
    sample: "7911 123456",
    minLength: 10,
    maxLength: 10,
    pattern: /^[1-9]\d{9}$/,
    hint: "10 digits (mobile starts with 7)",
    stripLeadingZero: true,
  },
  {
    code: "AE",
    name: "United Arab Emirates",
    dialCode: "+971",
    flag: "🇦🇪",
    sample: "50 123 4567",
    minLength: 9,
    maxLength: 9,
    pattern: /^5\d{8}$/,
    hint: "9 digits starting with 5",
    stripLeadingZero: true,
  },
  {
    code: "SA",
    name: "Saudi Arabia",
    dialCode: "+966",
    flag: "🇸🇦",
    sample: "50 123 4567",
    minLength: 9,
    maxLength: 9,
    pattern: /^5\d{8}$/,
    hint: "9 digits starting with 5",
    stripLeadingZero: true,
  },
  {
    code: "AU",
    name: "Australia",
    dialCode: "+61",
    flag: "🇦🇺",
    sample: "412 345 678",
    minLength: 9,
    maxLength: 9,
    pattern: /^4\d{8}$/,
    hint: "9 digits starting with 4",
    stripLeadingZero: true,
  },
  {
    code: "SG",
    name: "Singapore",
    dialCode: "+65",
    flag: "🇸🇬",
    sample: "8123 4567",
    minLength: 8,
    maxLength: 8,
    pattern: /^[89]\d{7}$/,
    hint: "8 digits starting with 8 or 9",
    stripLeadingZero: false,
  },
  {
    code: "QA",
    name: "Qatar",
    dialCode: "+974",
    flag: "🇶🇦",
    sample: "3312 3456",
    minLength: 8,
    maxLength: 8,
    pattern: /^[3567]\d{7}$/,
    hint: "8 digits",
    stripLeadingZero: false,
  },
  {
    code: "OM",
    name: "Oman",
    dialCode: "+968",
    flag: "🇴🇲",
    sample: "9123 4567",
    minLength: 8,
    maxLength: 8,
    pattern: /^[79]\d{7}$/,
    hint: "8 digits starting with 7 or 9",
    stripLeadingZero: false,
  },
  {
    code: "KW",
    name: "Kuwait",
    dialCode: "+965",
    flag: "🇰🇼",
    sample: "5123 4567",
    minLength: 8,
    maxLength: 8,
    pattern: /^[569]\d{7}$/,
    hint: "8 digits starting with 5, 6, or 9",
    stripLeadingZero: false,
  },
  {
    code: "BH",
    name: "Bahrain",
    dialCode: "+973",
    flag: "🇧🇭",
    sample: "3612 3456",
    minLength: 8,
    maxLength: 8,
    pattern: /^3\d{7}$/,
    hint: "8 digits starting with 3",
    stripLeadingZero: false,
  },
  {
    code: "DE",
    name: "Germany",
    dialCode: "+49",
    flag: "🇩🇪",
    sample: "151 23456789",
    minLength: 10,
    maxLength: 11,
    pattern: /^1[5-7]\d{8,9}$/,
    hint: "10-11 digits",
    stripLeadingZero: true,
  },
  {
    code: "FR",
    name: "France",
    dialCode: "+33",
    flag: "🇫🇷",
    sample: "6 12 34 56 78",
    minLength: 9,
    maxLength: 9,
    pattern: /^[67]\d{8}$/,
    hint: "9 digits starting with 6 or 7",
    stripLeadingZero: true,
  },
  {
    code: "MY",
    name: "Malaysia",
    dialCode: "+60",
    flag: "🇲🇾",
    sample: "12 345 6789",
    minLength: 9,
    maxLength: 10,
    pattern: /^1\d{8,9}$/,
    hint: "9-10 digits",
    stripLeadingZero: true,
  },
  {
    code: "PH",
    name: "Philippines",
    dialCode: "+63",
    flag: "🇵🇭",
    sample: "917 123 4567",
    minLength: 10,
    maxLength: 10,
    pattern: /^9\d{9}$/,
    hint: "10 digits starting with 9",
    stripLeadingZero: true,
  },
  {
    code: "ZA",
    name: "South Africa",
    dialCode: "+27",
    flag: "🇿🇦",
    sample: "71 123 4567",
    minLength: 9,
    maxLength: 9,
    pattern: /^[6-8]\d{8}$/,
    hint: "9 digits",
    stripLeadingZero: true,
  },
  {
    code: "NZ",
    name: "New Zealand",
    dialCode: "+64",
    flag: "🇳🇿",
    sample: "21 123 4567",
    minLength: 8,
    maxLength: 10,
    pattern: /^2\d{7,9}$/,
    hint: "8-10 digits",
    stripLeadingZero: true,
  },
  {
    code: "JP",
    name: "Japan",
    dialCode: "+81",
    flag: "🇯🇵",
    sample: "90 1234 5678",
    minLength: 10,
    maxLength: 10,
    pattern: /^[7-9]0\d{8}$/,
    hint: "10 digits",
    stripLeadingZero: true,
  },
  {
    code: "ES",
    name: "Spain",
    dialCode: "+34",
    flag: "🇪🇸",
    sample: "612 34 56 78",
    minLength: 9,
    maxLength: 9,
    pattern: /^[67]\d{8}$/,
    hint: "9 digits",
    stripLeadingZero: false,
  },
  {
    code: "IT",
    name: "Italy",
    dialCode: "+39",
    flag: "🇮🇹",
    sample: "312 345 6789",
    minLength: 9,
    maxLength: 10,
    pattern: /^3\d{8,9}$/,
    hint: "9-10 digits",
    stripLeadingZero: false,
  },
  {
    code: "BR",
    name: "Brazil",
    dialCode: "+55",
    flag: "🇧🇷",
    sample: "11 91234 5678",
    minLength: 10,
    maxLength: 11,
    pattern: /^[1-9]{2}9?\d{8}$/,
    hint: "10-11 digits",
    stripLeadingZero: false,
  },
  {
    code: "MX",
    name: "Mexico",
    dialCode: "+52",
    flag: "🇲🇽",
    sample: "55 1234 5678",
    minLength: 10,
    maxLength: 10,
    pattern: /^[1-9]\d{9}$/,
    hint: "10 digits",
    stripLeadingZero: false,
  },
  {
    code: "NL",
    name: "Netherlands",
    dialCode: "+31",
    flag: "🇳🇱",
    sample: "6 12345678",
    minLength: 9,
    maxLength: 9,
    pattern: /^6\d{8}$/,
    hint: "9 digits",
    stripLeadingZero: true,
  },
  {
    code: "SE",
    name: "Sweden",
    dialCode: "+46",
    flag: "🇸🇪",
    sample: "70 123 45 67",
    minLength: 9,
    maxLength: 9,
    pattern: /^7\d{8}$/,
    hint: "9 digits",
    stripLeadingZero: true,
  },
  {
    code: "CH",
    name: "Switzerland",
    dialCode: "+41",
    flag: "🇨🇭",
    sample: "78 123 45 67",
    minLength: 9,
    maxLength: 9,
    pattern: /^7\d{8}$/,
    hint: "9 digits",
    stripLeadingZero: true,
  },
  {
    code: "IE",
    name: "Ireland",
    dialCode: "+353",
    flag: "🇮🇪",
    sample: "83 123 4567",
    minLength: 9,
    maxLength: 9,
    pattern: /^8\d{8}$/,
    hint: "9 digits",
    stripLeadingZero: true,
  },
  {
    code: "TR",
    name: "Turkey",
    dialCode: "+90",
    flag: "🇹🇷",
    sample: "532 123 45 67",
    minLength: 10,
    maxLength: 10,
    pattern: /^5\d{9}$/,
    hint: "10 digits",
    stripLeadingZero: true,
  },
  {
    code: "CN",
    name: "China",
    dialCode: "+86",
    flag: "🇨🇳",
    sample: "138 0013 8000",
    minLength: 11,
    maxLength: 11,
    pattern: /^1[3-9]\d{9}$/,
    hint: "11 digits",
    stripLeadingZero: false,
  },
  {
    code: "ID",
    name: "Indonesia",
    dialCode: "+62",
    flag: "🇮🇩",
    sample: "812 3456 7890",
    minLength: 9,
    maxLength: 12,
    pattern: /^8\d{8,11}$/,
    hint: "9-12 digits",
    stripLeadingZero: true,
  },
  {
    code: "BD",
    name: "Bangladesh",
    dialCode: "+880",
    flag: "🇧🇩",
    sample: "1712 345678",
    minLength: 10,
    maxLength: 10,
    pattern: /^1[3-9]\d{8}$/,
    hint: "10 digits starting with 1",
    stripLeadingZero: true,
  },
  {
    code: "NP",
    name: "Nepal",
    dialCode: "+977",
    flag: "🇳🇵",
    sample: "984 1234567",
    minLength: 10,
    maxLength: 10,
    pattern: /^9[78]\d{8}$/,
    hint: "10 digits starting with 9",
    stripLeadingZero: false,
  },
  {
    code: "LK",
    name: "Sri Lanka",
    dialCode: "+94",
    flag: "🇱🇰",
    sample: "71 234 5678",
    minLength: 9,
    maxLength: 9,
    pattern: /^7[0-8]\d{7}$/,
    hint: "9 digits",
    stripLeadingZero: true,
  },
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
    {
      provide: NG_VALIDATORS,
      useExisting: forwardRef(() => SsPhoneInputComponent),
      multi: true,
    },
  ],
  template: `
    <div class="ss-phone-wrapper">
      <div
        class="ss-phone-input-container"
        [class.disabled]="disabled"
        [class.focused]="isFocused()"
        [class.is-invalid]="hasError()"
        [class.is-valid]="isValidNumber()"
      >
        <!-- Country Trigger Button -->
        <button
          type="button"
          class="country-picker-btn"
          (click)="toggleDropdown($event)"
          [disabled]="disabled"
          [attr.aria-label]="'Select country code: currently ' + selectedCountry().name"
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
          [attr.maxlength]="selectedCountry().maxLength"
          autocomplete="tel-national"
          (keydown)="onKeyDown($event)"
          (focus)="onInputFocus()"
          (blur)="onInputBlur()"
          (input)="onNumberChange($any($event.target).value)"
        />

        <!-- Digit Counter & Validation Status Icon -->
        <div class="status-indicator">
          @if (localNumber().length > 0) {
            <span class="digit-count-badge" [class.valid]="isValidNumber()" [class.invalid]="hasError()">
              {{ localNumber().length }}/{{ selectedCountry().maxLength }}
            </span>
          }
          @if (isValidNumber()) {
            <span class="material-symbols-outlined check-icon" title="Valid phone number">check_circle</span>
          } @else if (hasError()) {
            <span class="material-symbols-outlined error-icon" title="Invalid phone number">error</span>
          }
        </div>

        <!-- Dropdown Country Selector Menu -->
        @if (isOpen()) {
          <div class="country-dropdown-overlay" (click)="$event.stopPropagation()">
            <div class="country-search-box">
              <span class="material-symbols-outlined search-icon">search</span>
              <input
                type="text"
                class="country-filter-input"
                placeholder="Search country or dial code..."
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
              @if (filteredCountries().length === 0) {
                <div class="no-country-found">No country found</div>
              }
            </div>
          </div>
        }
      </div>

      <!-- Real-Time User-Friendly Feedback & Format Helper -->
      @if (showFeedback) {
        <div class="phone-helper-wrap">
          @if (hasError()) {
            <span class="phone-error-text">
              <span class="material-symbols-outlined helper-icon">error</span>
              {{ validationMessage() }}
            </span>
          } @else if (localNumber().length > 0 && isValidNumber()) {
            <span class="phone-success-text">
              <span class="material-symbols-outlined helper-icon">verified</span>
              Valid {{ selectedCountry().name }} mobile (Saved as: {{ selectedCountry().dialCode }}{{ localNumber() }})
            </span>
          } @else {
            <span class="phone-hint-text">
              <span class="c-hint-flag">{{ selectedCountry().flag }}</span>
              Enter {{ selectedCountry().maxLength }} digits (without {{ selectedCountry().dialCode }}). e.g. {{ selectedCountry().sample }}
            </span>
          }
        </div>
      }
    </div>
  `,
  styles: [`
    :host {
      display: block;
      width: 100%;
      box-sizing: border-box;
    }

    .ss-phone-wrapper {
      display: flex;
      flex-direction: column;
      gap: 5px;
      width: 100%;
      box-sizing: border-box;
    }

    .ss-phone-input-container {
      position: relative;
      display: flex;
      align-items: stretch;
      width: 100%;
      height: 38px;
      min-height: 38px;
      box-sizing: border-box;
      background: var(--surface);
      border: 1px solid var(--border);
      border-radius: var(--r-sm);
      transition: border-color 0.15s ease, box-shadow 0.15s ease;

      &:hover:not(.disabled) {
        border-color: var(--border-strong);
      }

      &.focused {
        border-color: var(--brand-amber) !important;
        box-shadow: 0 0 0 3px var(--brand-amber-subtle) !important;
      }

      &.is-invalid {
        border-color: var(--danger, #ef4444) !important;
        box-shadow: 0 0 0 3px rgba(239, 68, 68, 0.15) !important;
      }

      &.is-valid:not(.focused) {
        border-color: var(--success-border, rgba(34, 197, 94, 0.3));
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
      border-radius: var(--r-sm) 0 0 var(--r-sm);
      color: var(--text-primary);
      font-size: 13px;
      font-weight: 700;
      cursor: pointer;
      flex-shrink: 0;
      height: 100%;
      min-height: 36px;
      box-sizing: border-box;
      transition: background 0.15s ease;

      &:hover:not(:disabled) {
        background: var(--surface-hover);
      }

      .flag-icon {
        font-size: 16px;
        line-height: 1;
        flex-shrink: 0;
      }

      .dial-code-text {
        color: var(--text-secondary);
        font-size: 13px;
        font-weight: 600;
        letter-spacing: -0.01em;
        white-space: nowrap;
      }

      .arrow-icon {
        font-size: 18px;
        color: var(--text-muted);
        margin-left: -2px;
        flex-shrink: 0;
      }
    }

    .phone-text-input {
      flex: 1;
      min-width: 0;
      width: 100%;
      height: 100%;
      min-height: 36px;
      box-sizing: border-box;
      padding: 0 12px;
      border: none;
      background: transparent;
      color: var(--text-primary);
      font-size: 13px;
      font-weight: 500;
      font-family: inherit;
      outline: none;

      &::placeholder {
        color: var(--text-muted);
        opacity: 0.65;
      }
    }

    .status-indicator {
      display: flex;
      align-items: center;
      padding-right: 10px;
      flex-shrink: 0;
      gap: 4px;
      user-select: none;

      .digit-count-badge {
        font-size: 11px;
        font-weight: 600;
        color: var(--text-muted);
        font-variant-numeric: tabular-nums;
        padding: 2px 6px;
        border-radius: var(--r-xs);
        background: var(--bg-subtle);
        border: 1px solid var(--border);
        white-space: nowrap;

        &.valid {
          color: var(--success);
          background: var(--success-bg, rgba(34, 197, 94, 0.1));
          border-color: var(--success-border, rgba(34, 197, 94, 0.25));
        }

        &.invalid {
          color: var(--danger);
          background: var(--danger-bg, rgba(239, 68, 68, 0.1));
          border-color: var(--danger-border, rgba(239, 68, 68, 0.25));
        }
      }

      .check-icon {
        font-size: 18px;
        color: var(--success);
      }

      .error-icon {
        font-size: 18px;
        color: var(--danger);
      }
    }

    .country-dropdown-overlay {
      position: absolute;
      top: calc(100% + 4px);
      left: 0;
      width: 320px;
      max-width: min(320px, calc(100vw - 32px));
      max-height: 290px;
      background: var(--surface);
      border: 1px solid var(--border);
      border-radius: var(--r-md);
      box-shadow: var(--shadow-dropdown, 0 10px 25px -5px rgba(0, 0, 0, 0.25));
      z-index: 1050;
      display: flex;
      flex-direction: column;
      overflow: hidden;
      box-sizing: border-box;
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

    .no-country-found {
      padding: 16px;
      text-align: center;
      font-size: 12.5px;
      color: var(--text-muted);
    }

    .country-item {
      display: flex;
      align-items: center;
      gap: 10px;
      padding: 7px 10px;
      border-radius: var(--r-xs);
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
        color: var(--text-primary);
      }

      &.active {
        background: var(--brand-amber-subtle);
        color: var(--brand-amber);
      }
    }

    .phone-helper-wrap {
      display: flex;
      flex-wrap: wrap;
      align-items: flex-start;
      min-height: 18px;
      padding: 2px 2px 0;
      font-size: 11.5px;
      line-height: 1.35;
      word-break: break-word;
      gap: 4px;
    }

    .helper-icon {
      font-size: 13px;
      vertical-align: middle;
      margin-right: 3px;
      flex-shrink: 0;
    }

    .phone-error-text {
      display: inline-flex;
      flex-wrap: wrap;
      align-items: center;
      color: var(--danger);
      font-weight: 500;
    }

    .phone-success-text {
      display: inline-flex;
      flex-wrap: wrap;
      align-items: center;
      color: var(--success);
      font-weight: 500;
    }

    .phone-hint-text {
      display: inline-flex;
      flex-wrap: wrap;
      align-items: center;
      color: var(--text-muted);
      font-weight: 400;

      .c-hint-flag {
        margin-right: 4px;
        font-size: 12px;
      }
    }

    @media (max-width: 520px) {
      .country-picker-btn {
        padding: 0 8px;
        gap: 4px;

        .flag-icon {
          font-size: 15px;
        }

        .dial-code-text {
          font-size: 12px;
        }

        .arrow-icon {
          font-size: 16px;
          margin-left: -3px;
        }
      }

      .phone-text-input {
        padding: 0 8px;
        font-size: 12.5px;
      }

      .status-indicator {
        padding-right: 6px;

        .digit-count-badge {
          font-size: 10px;
          padding: 1px 4px;
        }

        .check-icon,
        .error-icon {
          font-size: 16px;
        }
      }

      .country-dropdown-overlay {
        width: 100%;
        min-width: 250px;
        max-width: 100%;
        left: 0;
        right: 0;
      }
    }

    @media (max-width: 380px) {
      .country-picker-btn {
        padding: 0 6px;
        gap: 3px;

        .arrow-icon {
          display: none;
        }
      }

      .status-indicator {
        .digit-count-badge {
          display: none;
        }
      }
    }
  `],
})
export class SsPhoneInputComponent implements ControlValueAccessor, Validator {
  private el = inject(ElementRef);

  @Input() placeholder = "";
  @Input() showFeedback = true;
  @Input() required = false;

  // Country state: default to India (code: "IN", dialCode: "+91")
  selectedCountry = signal<CountryInfo>(COUNTRIES[0]);
  localNumber = signal<string>("");
  isOpen = signal<boolean>(false);
  isFocused = signal<boolean>(false);
  isTouched = signal<boolean>(false);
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

  // Validation computed signals
  validationMessage = computed<string>(() => {
    const num = this.localNumber().trim();
    if (!num) return "";

    const c = this.selectedCountry();

    // India specific validation
    if (c.code === "IN") {
      if (num.length !== 10) {
        return `India mobile number must be exactly 10 digits (${num.length}/10 digits entered)`;
      }
      if (!/^[6-9]\d{9}$/.test(num)) {
        return "India mobile numbers must start with 6, 7, 8, or 9";
      }
      return "";
    }

    // Other countries validation
    if (c.minLength === c.maxLength) {
      if (num.length !== c.minLength) {
        return `${c.name} number must be exactly ${c.minLength} digits (${num.length}/${c.minLength})`;
      }
    } else {
      if (num.length < c.minLength || num.length > c.maxLength) {
        return `${c.name} number must be between ${c.minLength} and ${c.maxLength} digits`;
      }
    }

    if (c.pattern && !c.pattern.test(num)) {
      return `Invalid format for ${c.name}. Expected format: ${c.sample}`;
    }

    return "";
  });

  isValidNumber = computed<boolean>(() => {
    const num = this.localNumber().trim();
    if (!num) return false;
    return this.validationMessage() === "";
  });

  hasError = computed<boolean>(() => {
    const num = this.localNumber().trim();
    if (!num) {
      return this.required && this.isTouched();
    }
    return (this.isTouched() || num.length >= this.selectedCountry().minLength) && !this.isValidNumber();
  });

  private onChange: (val: string) => void = () => {};
  private onTouched: () => void = () => {};
  private onValidatorChange: () => void = () => {};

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

    // Re-sanitize current local number with new country rule
    let current = this.localNumber();
    if (country.stripLeadingZero && current.startsWith("0")) {
      current = current.replace(/^0+/, "");
      this.localNumber.set(current);
    }
    this.emitValue();
    this.onValidatorChange();
  }

  onKeyDown(event: KeyboardEvent) {
    // Allow control keys: Backspace, Tab, Enter, Escape, Arrow keys, Delete, Ctrl+A/C/V/X
    if (
      [
        "Backspace",
        "Tab",
        "Enter",
        "Escape",
        "ArrowLeft",
        "ArrowRight",
        "ArrowUp",
        "ArrowDown",
        "Delete",
        "Home",
        "End",
      ].includes(event.key) ||
      (event.ctrlKey || event.metaKey)
    ) {
      return;
    }

    // Only allow digits 0-9
    if (!/^\d$/.test(event.key)) {
      event.preventDefault();
    }
  }

  onNumberChange(val: string) {
    if (!val) {
      this.localNumber.set("");
      this.emitValue();
      this.onValidatorChange();
      return;
    }

    let raw = val.trim();

    // 1. If user pasted a number with a leading '+', detect and switch country
    if (raw.startsWith("+")) {
      const sorted = [...COUNTRIES].sort((a, b) => b.dialCode.length - a.dialCode.length);
      for (const c of sorted) {
        if (raw.startsWith(c.dialCode)) {
          this.selectedCountry.set(c);
          raw = raw.substring(c.dialCode.length);
          break;
        }
      }
    }

    // 2. Filter to digits only
    let digits = raw.replace(/\D/g, "");

    // 3. If user typed or pasted the dial code without '+', e.g. "919876543210":
    // Only strip dial digits if digits.length > maxLength AND starts with dialDigits!
    // If length <= maxLength (e.g. 10 digits "9123456789"), do NOT strip!
    const country = this.selectedCountry();
    const dialDigits = country.dialCode.replace(/\D/g, "");
    if (digits.startsWith(dialDigits) && digits.length > country.maxLength) {
      digits = digits.substring(dialDigits.length);
    }

    // 4. Strip leading trunk zero if applicable (e.g. 09876543210 -> 9876543210)
    if (country.stripLeadingZero && digits.startsWith("0")) {
      digits = digits.replace(/^0+/, "");
    }

    // Check again if 091... was entered and now starts with dialDigits with length > maxLength
    if (digits.startsWith(dialDigits) && digits.length > country.maxLength) {
      digits = digits.substring(dialDigits.length);
    }

    // 5. Cap at exact country maxLength
    if (digits.length > country.maxLength) {
      digits = digits.slice(0, country.maxLength);
    }

    this.localNumber.set(digits);
    this.emitValue();
    this.onValidatorChange();
  }

  onInputFocus() {
    this.isFocused.set(true);
  }

  onInputBlur() {
    this.isFocused.set(false);
    this.isTouched.set(true);
    this.onTouched();
    this.onValidatorChange();
  }

  private emitValue() {
    const num = this.localNumber().trim();
    if (!num) {
      this.onChange("");
      return;
    }
    // Standard E.164: +<countryCode><nationalDigits> (e.g. +919876543210)
    const dial = this.selectedCountry().dialCode;
    const combined = `${dial}${num}`;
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
    const sorted = [...COUNTRIES].sort((a, b) => b.dialCode.length - a.dialCode.length);
    for (const c of sorted) {
      if (trimmed.startsWith(c.dialCode)) {
        this.selectedCountry.set(c);
        let national = trimmed.substring(c.dialCode.length).replace(/\D/g, "");
        const dialDigits = c.dialCode.replace(/\D/g, "");
        if (national.startsWith(dialDigits) && national.length > c.maxLength) {
          national = national.substring(dialDigits.length);
        }
        if (c.stripLeadingZero && national.startsWith("0")) {
          national = national.replace(/^0+/, "");
        }
        if (national.length > c.maxLength) {
          national = national.slice(0, c.maxLength);
        }
        this.localNumber.set(national);
        matched = true;
        break;
      }
    }

    if (!matched) {
      // Default to India (+91)
      this.selectedCountry.set(COUNTRIES[0]);
      let national = trimmed.replace(/\D/g, "");
      if (national.startsWith("91") && national.length > 10) {
        national = national.substring(2);
      }
      if (national.startsWith("0")) {
        national = national.replace(/^0+/, "");
      }
      if (national.length > 10) {
        national = national.slice(0, 10);
      }
      this.localNumber.set(national);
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

  // Validator interface
  validate(control: AbstractControl): ValidationErrors | null {
    const val = control.value;
    if (!val || typeof val !== "string" || !val.trim()) {
      return this.required ? { required: true } : null;
    }

    const err = this.validationMessage();
    if (err) {
      return { invalidPhone: true, message: err };
    }
    return null;
  }

  registerOnValidatorChange?(fn: () => void): void {
    this.onValidatorChange = fn;
  }
}
