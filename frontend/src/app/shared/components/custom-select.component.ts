// src/app/shared/components/custom-select.component.ts
import {
  Component,
  Input,
  Output,
  EventEmitter,
  forwardRef,
  signal,
  computed,
  ElementRef,
  HostListener,
  ChangeDetectionStrategy,
  viewChild,
  inject,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { FormsModule, ControlValueAccessor, NG_VALUE_ACCESSOR } from "@angular/forms";
import { BadgeComponent } from "./ui.components";

export interface CustomSelectOption {
  value: any;
  label: string;
  subtext?: string;
  icon?: string;
  badge?: string;
  badgeStatus?: string;
  disabled?: boolean;
}

@Component({
  selector: "ss-custom-select",
  standalone: true,
  imports: [CommonModule, FormsModule, BadgeComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => CustomSelectComponent),
      multi: true,
    },
  ],
  template: `
    <div
      class="ss-custom-select-wrap"
      [class.open]="isOpen()"
      [class.disabled]="disabled()"
      [class.size-sm]="size === 'sm'"
      [class.size-lg]="size === 'lg'"
    >
      <!-- Trigger Button / Box -->
      <button
        type="button"
        class="custom-select-trigger"
        [disabled]="disabled()"
        (click)="toggleOpen($event)"
        [title]="selectedLabel() || placeholder"
      >
        <div class="trigger-left-content ellipsis">
          @if (selectedOption()?.icon) {
            <span class="material-symbols-outlined trigger-prefix-icon">{{ selectedOption()?.icon }}</span>
          } @else if (icon) {
            <span class="material-symbols-outlined trigger-prefix-icon">{{ icon }}</span>
          }
          
          @if (selectedOption()) {
            <span class="selected-value-text ellipsis">{{ selectedLabel() }}</span>
            @if (selectedOption()?.badge) {
              <ss-badge [status]="selectedOption()?.badgeStatus || selectedOption()?.badge!" class="trigger-badge"></ss-badge>
            }
          } @else {
            <span class="placeholder-text ellipsis">{{ placeholder }}</span>
          }
        </div>

        <div class="trigger-right-actions">
          @if (clearable && selectedValue() !== null && selectedValue() !== undefined && selectedValue() !== '' && !disabled()) {
            <span
              class="material-symbols-outlined clear-btn"
              (click)="clearSelection($event)"
              title="Clear selection"
            >cancel</span>
          }
          <span class="material-symbols-outlined chevron-arrow" [class.rotated]="isOpen()">
            expand_more
          </span>
        </div>
      </button>

      <!-- Dropdown Floating Popover -->
      @if (isOpen()) {
        <div class="custom-select-popover animate-popover" [class.open-up]="openUpwards()" (click)="$event.stopPropagation()">
          
          <!-- Search Header if Searchable -->
          @if (searchable && normalizedOptions().length > 4) {
            <div class="popover-search-header">
              <span class="material-symbols-outlined search-icon">search</span>
              <input
                #searchInput
                type="text"
                class="popover-search-input"
                [placeholder]="searchPlaceholder"
                [ngModel]="searchTerm()"
                (ngModelChange)="searchTerm.set($event)"
                (keydown)="onSearchKeydown($event)"
              />
              @if (searchTerm()) {
                <span class="material-symbols-outlined clear-search" (click)="searchTerm.set('')">close</span>
              }
            </div>
          }

          <!-- Options List -->
          <div class="popover-options-list custom-scroll">
            @if (allowEmptyOption) {
              <div
                class="custom-option-item"
                [class.selected]="selectedValue() === null || selectedValue() === '' || selectedValue() === undefined"
                (click)="selectOption(null, $event)"
              >
                <div class="option-content">
                  <span class="option-label text-muted">{{ emptyOptionLabel }}</span>
                </div>
                @if (selectedValue() === null || selectedValue() === '' || selectedValue() === undefined) {
                  <span class="material-symbols-outlined option-check">check</span>
                }
              </div>
            }

            @if (filteredOptions().length === 0) {
              <div class="empty-options-state">
                <span class="material-symbols-outlined empty-icon">search_off</span>
                <span>No matching options found</span>
              </div>
            } @else {
              @for (opt of filteredOptions(); track opt.value) {
                <div
                  class="custom-option-item"
                  [class.selected]="isSelected(opt.value)"
                  [class.disabled]="opt.disabled"
                  (click)="selectOption(opt, $event)"
                >
                  @if (opt.icon) {
                    <span class="material-symbols-outlined option-icon">{{ opt.icon }}</span>
                  }
                  
                  <div class="option-content ellipsis">
                    <div class="option-main-row">
                      <span class="option-label ellipsis">{{ opt.label }}</span>
                      @if (opt.badge) {
                        <ss-badge [status]="opt.badgeStatus || opt.badge" class="option-badge"></ss-badge>
                      }
                    </div>
                    @if (opt.subtext) {
                      <span class="option-subtext ellipsis">{{ opt.subtext }}</span>
                    }
                  </div>

                  @if (isSelected(opt.value)) {
                    <span class="material-symbols-outlined option-check">check</span>
                  }
                </div>
              }
            }
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    :host {
      display: inline-block;
      width: 100%;
    }

    .ss-custom-select-wrap {
      position: relative;
      width: 100%;
      user-select: none;
      font-family: inherit;
    }

    .custom-select-trigger {
      width: 100%;
      min-height: 38px;
      padding: 6px 11px;
      background: var(--surface);
      border: 1px solid var(--border);
      border-radius: var(--r-sm);
      color: var(--text-primary);
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 8px;
      cursor: pointer;
      font-family: inherit;
      font-size: 13px;
      font-weight: 500;
      text-align: left;
      outline: none;
      transition: border-color 0.15s ease, box-shadow 0.15s ease;

      &:hover:not(:disabled) {
        border-color: var(--border-strong);
        background: var(--surface-hover);
      }

      &:focus,
      .ss-custom-select-wrap.open & {
        border-color: var(--brand-amber);
        box-shadow: 0 0 0 3px var(--brand-amber-subtle);
        background: var(--surface);
      }

      &:disabled {
        background: var(--bg-subtle);
        color: var(--text-muted);
        opacity: 0.65;
        cursor: not-allowed;
      }
    }

    .size-sm .custom-select-trigger {
      min-height: 32px;
      padding: 4px 8px;
      font-size: 12px;
    }

    .size-lg .custom-select-trigger {
      min-height: 44px;
      padding: 8px 14px;
      font-size: 14px;
    }

    .trigger-left-content {
      display: flex;
      align-items: center;
      gap: 7px;
      flex: 1;
      min-width: 0;

      .trigger-prefix-icon {
        font-size: 17px;
        color: var(--brand-amber);
        flex-shrink: 0;
      }

      .selected-value-text {
        font-weight: 600;
        color: var(--text-primary);
        white-space: nowrap;
        overflow: hidden;
        text-overflow: ellipsis;
        min-width: 0;
      }

      .placeholder-text {
        color: var(--text-muted);
        font-weight: 400;
        white-space: nowrap;
        overflow: hidden;
        text-overflow: ellipsis;
        min-width: 0;
      }

      .trigger-badge {
        margin-left: 4px;
        transform: scale(0.9);
      }
    }

    .trigger-right-actions {
      display: flex;
      align-items: center;
      gap: 3px;
      flex-shrink: 0;

      .clear-btn {
        font-size: 15px;
        color: var(--text-muted);
        cursor: pointer;
        padding: 2px;
        border-radius: 50%;
        transition: color 0.15s ease;

        &:hover {
          color: var(--danger);
        }
      }

      .chevron-arrow {
        font-size: 18px;
        color: var(--brand-amber);
        transition: transform 0.18s cubic-bezier(0.4, 0, 0.2, 1);

        &.rotated {
          transform: rotate(180deg);
        }
      }
    }

    /* ── POPOVER OVERLAY ── */
    .custom-select-popover {
      position: absolute;
      top: calc(100% + 4px);
      left: 0;
      width: 100%;
      min-width: 100%;
      max-width: 100%;
      box-sizing: border-box;
      max-height: 280px;
      background: var(--surface);
      border: 1px solid var(--border);
      border-radius: var(--r-md);
      box-shadow: var(--shadow-lg);
      z-index: 1050;
      display: flex;
      flex-direction: column;
      overflow: hidden;

      &.open-up {
        top: auto;
        bottom: calc(100% + 4px);
        animation: popoverSlideUp 0.14s cubic-bezier(0.16, 1, 0.3, 1);
      }
    }

    [data-theme="dark"] .custom-select-popover {
      background: var(--surface-raised);
      border-color: var(--border-strong);
      box-shadow: var(--shadow-dropdown);
    }

    .animate-popover {
      animation: popoverSlideIn 0.14s cubic-bezier(0.16, 1, 0.3, 1);
    }

    @keyframes popoverSlideIn {
      from {
        opacity: 0;
        transform: translateY(-6px) scale(0.98);
      }
      to {
        opacity: 1;
        transform: translateY(0) scale(1);
      }
    }

    @keyframes popoverSlideUp {
      from {
        opacity: 0;
        transform: translateY(6px) scale(0.98);
      }
      to {
        opacity: 1;
        transform: translateY(0) scale(1);
      }
    }

    @media (max-width: 640px) {
      .custom-select-popover {
        max-height: 220px;
      }
      .custom-option-item {
        padding: 9px 12px;
      }
    }

    .popover-search-header {
      display: flex;
      align-items: center;
      gap: 8px;
      padding: 10px 12px;
      border-bottom: 1px solid var(--border);
      background: var(--bg-subtle);
      flex-shrink: 0;

      .search-icon {
        font-size: 18px;
        color: var(--brand-amber);
        flex-shrink: 0;
      }

      .popover-search-input {
        flex: 1;
        min-width: 0;
        background: transparent;
        border: none;
        outline: none;
        font-family: inherit;
        font-size: 12.5px;
        color: var(--text-primary);

        &::placeholder {
          color: var(--text-muted);
        }
      }

      .clear-search {
        font-size: 16px;
        color: var(--text-muted);
        cursor: pointer;

        &:hover {
          color: var(--text-primary);
        }
      }
    }

    .popover-options-list {
      flex: 1;
      overflow-y: auto;
      padding: 6px;
      display: flex;
      flex-direction: column;
      gap: 2px;
      max-height: 240px;
    }

    .custom-option-item {
      display: flex;
      align-items: center;
      gap: 10px;
      padding: 8px 12px;
      border-radius: var(--r-sm);
      cursor: pointer;
      font-size: 13px;
      color: var(--text-primary);
      transition: all 0.12s ease;

      .option-icon {
        font-size: 18px;
        color: var(--text-muted);
        flex-shrink: 0;
      }

      .option-content {
        flex: 1;
        min-width: 0;
        display: flex;
        flex-direction: column;
        gap: 1px;
      }

      .option-main-row {
        display: flex;
        align-items: center;
        gap: 6px;
        min-width: 0;
      }

      .option-label {
        font-weight: 500;
        color: var(--text-primary);
        white-space: nowrap;
        overflow: hidden;
        text-overflow: ellipsis;
        min-width: 0;
      }

      .option-subtext {
        font-size: 11px;
        color: var(--text-muted);
        white-space: nowrap;
        overflow: hidden;
        text-overflow: ellipsis;
        min-width: 0;
      }

      .option-check {
        font-size: 18px;
        color: var(--brand-amber);
        flex-shrink: 0;
        margin-left: auto;
        animation: checkPop 0.15s ease;
      }

      &:hover:not(.disabled) {
        background: var(--brand-amber-subtle);
        color: var(--brand-amber);

        .option-icon {
          color: var(--brand-amber);
        }
        .option-label {
          color: var(--brand-amber);
          font-weight: 600;
        }
      }

      &.selected {
        background: var(--brand-amber-subtle);
        font-weight: 600;

        .option-label {
          color: var(--brand-amber);
          font-weight: 700;
        }
        .option-icon {
          color: var(--brand-amber);
        }
      }

      &.disabled {
        opacity: 0.5;
        cursor: not-allowed;
      }
    }

    @keyframes checkPop {
      0% { transform: scale(0.6); opacity: 0; }
      100% { transform: scale(1); opacity: 1; }
    }

    .empty-options-state {
      padding: 24px 16px;
      text-align: center;
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 6px;
      color: var(--text-muted);
      font-size: 12px;

      .empty-icon {
        font-size: 24px;
        color: var(--text-muted);
      }
    }
  `],
})
export class CustomSelectComponent implements ControlValueAccessor {
  private elementRef = inject(ElementRef);

  // ── Inputs ──────────────────────────────────────────
  @Input() options: any[] = [];
  @Input() placeholder: string = "-- Select an option --";
  @Input() searchPlaceholder: string = "Type to search...";
  @Input() icon: string = "";
  @Input() searchable: boolean = true;
  @Input() clearable: boolean = false;
  @Input() allowEmptyOption: boolean = false;
  @Input() emptyOptionLabel: string = "All / None";
  @Input() size: "sm" | "md" | "lg" = "md";
  
  // Custom property mapping keys
  @Input() labelKey: string = "label";
  @Input() valueKey: string = "value";
  @Input() subtextKey: string = "subtext";
  @Input() iconKey: string = "icon";
  @Input() badgeKey: string = "badge";

  // ── Outputs ─────────────────────────────────────────
  @Output() valueChange = new EventEmitter<any>();
  @Output() optionSelected = new EventEmitter<any>();

  // ── Internal State ──────────────────────────────────
  isOpen = signal(false);
  disabled = signal(false);
  selectedValue = signal<any>(null);
  searchTerm = signal("");

  // Search input element reference
  searchInput = viewChild<ElementRef<HTMLInputElement>>("searchInput");

  // Normalized Options Signal
  normalizedOptions = computed<CustomSelectOption[]>(() => {
    if (!this.options || !Array.isArray(this.options)) return [];

    return this.options.map((opt) => {
      if (typeof opt === "string" || typeof opt === "number") {
        const strVal = String(opt);
        let defaultIcon: string | undefined = undefined;
        const upper = strVal.toUpperCase();
        if (upper === "DRAWING") defaultIcon = "architecture";
        else if (upper === "CONTRACT") defaultIcon = "contract";
        else if (upper === "BILL" || upper === "INVOICE") defaultIcon = "receipt_long";
        else if (upper === "RECEIPT") defaultIcon = "receipt";
        else if (upper === "PHOTO") defaultIcon = "photo_camera";
        else if (upper === "REPORT") defaultIcon = "description";
        else if (upper === "OTHER") defaultIcon = "folder";

        return {
          value: opt,
          label: strVal,
          icon: defaultIcon,
        };
      }

      return {
        value: opt[this.valueKey] !== undefined ? opt[this.valueKey] : opt.id !== undefined ? opt.id : opt,
        label: opt[this.labelKey] || opt.name || opt.title || opt.fullName || String(opt.value || opt.id || ""),
        subtext: opt[this.subtextKey] || opt.city || opt.clientName || opt.code || opt.email || opt.role || undefined,
        icon: opt[this.iconKey] || undefined,
        badge: opt[this.badgeKey] || opt.status || undefined,
        badgeStatus: opt.status || opt.priority || undefined,
        disabled: opt.disabled || false,
      };
    });
  });

  // Filtered Options Signal
  filteredOptions = computed(() => {
    const list = this.normalizedOptions();
    const query = this.searchTerm().trim().toLowerCase();
    if (!query) return list;

    return list.filter(
      (opt) =>
        opt.label.toLowerCase().includes(query) ||
        (opt.subtext && opt.subtext.toLowerCase().includes(query)) ||
        (opt.badge && opt.badge.toLowerCase().includes(query))
    );
  });

  // Selected Option Computed
  selectedOption = computed(() => {
    const val = this.selectedValue();
    if (val === null || val === undefined || val === "") return null;
    return this.normalizedOptions().find((o) => o.value === val || String(o.value) === String(val)) || null;
  });

  // Selected Label Computed
  selectedLabel = computed(() => {
    const opt = this.selectedOption();
    if (opt) return opt.label;
    if (this.selectedValue() !== null && this.selectedValue() !== undefined && this.selectedValue() !== "") {
      return String(this.selectedValue());
    }
    return "";
  });

  // ── ControlValueAccessor ────────────────────────────
  private onChange: (val: any) => void = () => {};
  private onTouched: () => void = () => {};

  writeValue(value: any): void {
    this.selectedValue.set(value);
  }

  registerOnChange(fn: any): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: any): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.disabled.set(isDisabled);
  }

  openUpwards = signal(false);

  // ── Interaction Methods ─────────────────────────────
  toggleOpen(event?: Event) {
    if (event) event.stopPropagation();
    if (this.disabled()) return;

    const nextState = !this.isOpen();
    if (nextState) {
      try {
        const hostEl = this.elementRef.nativeElement as HTMLElement;
        const rect = hostEl.getBoundingClientRect();
        const spaceBelow = window.innerHeight - rect.bottom;
        this.openUpwards.set(spaceBelow < 250 && rect.top > spaceBelow);
      } catch {
        this.openUpwards.set(false);
      }
    }
    this.isOpen.set(nextState);

    if (nextState) {
      this.searchTerm.set("");
      setTimeout(() => {
        const input = this.searchInput();
        if (input?.nativeElement) {
          input.nativeElement.focus();
        }
      }, 50);
    } else {
      this.onTouched();
    }
  }

  selectOption(option: CustomSelectOption | null, event?: Event) {
    if (event) event.stopPropagation();
    if (option && option.disabled) return;

    const val = option ? option.value : null;
    this.selectedValue.set(val);
    this.isOpen.set(false);
    this.searchTerm.set("");

    this.onChange(val);
    this.onTouched();
    this.valueChange.emit(val);
    this.optionSelected.emit(option);
  }

  clearSelection(event: Event) {
    event.stopPropagation();
    this.selectOption(null);
  }

  isSelected(val: any): boolean {
    const current = this.selectedValue();
    return current === val || String(current) === String(val);
  }

  onSearchKeydown(event: KeyboardEvent) {
    if (event.key === "Escape") {
      this.isOpen.set(false);
      this.onTouched();
    } else if (event.key === "Enter") {
      const list = this.filteredOptions();
      if (list.length > 0) {
        this.selectOption(list[0]);
      }
    }
  }

  @HostListener("document:click", ["$event"])
  onDocumentClick(event: MouseEvent) {
    if (this.isOpen() && !this.elementRef.nativeElement.contains(event.target)) {
      this.isOpen.set(false);
      this.onTouched();
    }
  }

  @HostListener("document:keydown.escape")
  onEscape() {
    if (this.isOpen()) {
      this.isOpen.set(false);
      this.onTouched();
    }
  }
}
