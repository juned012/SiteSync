// src/app/shared/components/workforce-config.component.ts
import {
  ChangeDetectionStrategy,
  Component,
  EventEmitter,
  Input,
  OnChanges,
  OnInit,
  Output,
  SimpleChanges,
  computed,
  inject,
  signal,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { FormsModule } from "@angular/forms";
import { ProjectResponseDto } from "../../core/models/domain.models";
import { ToastService } from "./ui.components";

export interface WagePreset {
  amount: number;
  label: string;
}

export interface WorkforceDefaults {
  projectId?: number | null;
  shiftHours: number;
  dailyWage: number;
  overtime: string;
  workDays: number;
}

const DEFAULT_WORKFORCE_CONFIG: WorkforceDefaults = {
  projectId: null,
  shiftHours: 8,
  dailyWage: 650,
  overtime: "1.5x Standard Hourly",
  workDays: 6,
};

export function getWorkforceDefaults(projectId?: number | null): WorkforceDefaults {
  try {
    if (projectId) {
      const projectRaw = localStorage.getItem(`sitesync_workforce_defaults_project_${projectId}`);
      if (projectRaw) {
        return { ...DEFAULT_WORKFORCE_CONFIG, ...JSON.parse(projectRaw), projectId };
      }
    }
    const orgRaw = localStorage.getItem("sitesync_workforce_defaults");
    if (orgRaw) {
      return { ...DEFAULT_WORKFORCE_CONFIG, ...JSON.parse(orgRaw), projectId: projectId ?? null };
    }
  } catch {}
  return { ...DEFAULT_WORKFORCE_CONFIG, projectId: projectId ?? null };
}

export function saveWorkforceDefaults(defaults: WorkforceDefaults): void {
  try {
    const payload = JSON.stringify(defaults);
    if (defaults.projectId) {
      localStorage.setItem(`sitesync_workforce_defaults_project_${defaults.projectId}`, payload);
    } else {
      localStorage.setItem("sitesync_workforce_defaults", payload);
    }
  } catch {}
}

@Component({
  selector: "ss-workforce-config",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="workforce-config-section" aria-label="Workforce Wage & Shift Rules">
      <div class="step-intro-header">
        <h2 class="intro-heading">Configure Workforce Wage & Shift Rules</h2>
        <p class="intro-desc">
          Set default work hours and labor wage benchmarks so daily attendance automatically calculates payroll accurately.
        </p>
      </div>

      <div class="split-setup-grid">
        <!-- Left: Shift & Wage Rules Controls -->
        <div class="setup-card">
          <div class="card-header-block">
            <h3 class="card-title">Standard Operating Benchmarks</h3>
            <p class="card-subtitle">
              @if (selectedProjectName()) {
                Applying wage & shift benchmarks for <strong>{{ selectedProjectName() }}</strong>.
              } @else {
                These benchmarks will apply as baseline defaults across your sites.
              }
            </p>
          </div>

          @if (projects.length > 0) {
            <div class="setting-section">
              <div class="setting-label-row">
                <label class="setting-title" for="wf-project-scope">Project / Site Scope</label>
                <span class="setting-desc">Configure organization-wide defaults or rules for a specific project workforce.</span>
              </div>
              <select
                id="wf-project-scope"
                class="form-select"
                [ngModel]="activeProjectId() ?? ''"
                (ngModelChange)="onProjectSelected($event)"
              >
                <option value="">All Projects (Default)</option>
                @for (p of projects; track p.id) {
                  <option [value]="p.id">{{ p.name }}</option>
                }
              </select>
            </div>
          }

          <!-- Standard Shift Length -->
          <div class="setting-section">
            <div class="setting-label-row">
              <label class="setting-title">Standard Shift Length</label>
              <span class="setting-desc">Working hours before overtime compensation applies.</span>
            </div>
            <div class="segmented-control">
              @for (h of shiftOptions; track h) {
                <button
                  type="button"
                  class="segment-btn"
                  [class.active]="shiftDuration() === h"
                  (click)="setShift(h)"
                >
                  <span class="segment-primary">{{ h }} Hours</span>
                  <span class="segment-secondary">Standard</span>
                </button>
              }
            </div>
          </div>

          <!-- Daily Wage Benchmark -->
          <div class="setting-section">
            <div class="setting-label-row">
              <label class="setting-title">Default Daily Labor Rate (General)</label>
              <span class="setting-desc">Base rate per full-day attendance. Skilled rates can be adjusted per worker.</span>
            </div>
            <div class="wage-presets-grid">
              @for (wp of wagePresets; track wp.amount) {
                <button
                  type="button"
                  class="wage-card-btn"
                  [class.active]="dailyWageRate() === wp.amount"
                  (click)="setWage(wp.amount)"
                >
                  <span class="wage-amount">{{ wp.label }}</span>
                  <span class="wage-unit">per worker</span>
                </button>
              }
            </div>
          </div>

          <!-- Overtime Multiplier -->
          <div class="setting-section">
            <div class="setting-label-row">
              <label class="setting-title">Overtime Calculation Multiplier</label>
              <span class="setting-desc">Multiplier applied when workers log hours beyond standard shift.</span>
            </div>
            <div class="segmented-control">
              <button
                type="button"
                class="segment-btn"
                [class.active]="overtimeRate() === '1.5x Standard Hourly'"
                (click)="setOvertime('1.5x Standard Hourly')"
              >
                <span class="segment-primary">1.5x Hourly</span>
                <span class="segment-secondary">Industry Standard</span>
              </button>
              <button
                type="button"
                class="segment-btn"
                [class.active]="overtimeRate() === '2.0x Standard Hourly'"
                (click)="setOvertime('2.0x Standard Hourly')"
              >
                <span class="segment-primary">2.0x Double</span>
                <span class="segment-secondary">Night / Premium</span>
              </button>
              <button
                type="button"
                class="segment-btn"
                [class.active]="overtimeRate() === '1.0x Flat Hourly'"
                (click)="setOvertime('1.0x Flat Hourly')"
              >
                <span class="segment-primary">1.0x Flat</span>
                <span class="segment-secondary">Pro-rata Base</span>
              </button>
            </div>
          </div>

          <!-- Actions -->
          <div class="setup-actions-row">
            <button type="button" class="btn btn-primary submit-action-btn" (click)="submitWorkforceDefaults()">
              <span>Save Workforce Rules</span>
              <span class="material-symbols-outlined">check</span>
            </button>
          </div>
        </div>

        <!-- Right: Payroll Outlay Simulator Card -->
        <div class="preview-sidebar-card">
          <div class="preview-header-label">
            <span class="material-symbols-outlined preview-ico">calculate</span>
            <span>Payroll Benchmark Preview</span>
          </div>

          <div class="summary-card simulator-card">
            <div class="sim-header">
              <span class="sim-tag">Example: 10 Site Workers</span>
              <span class="sim-shift-tag">{{ shiftDuration() }}h shift</span>
            </div>

            <div class="sim-metrics-list">
              <div class="sim-metric-row">
                <span class="metric-label">Daily Wage per Worker</span>
                <span class="metric-val">₹{{ dailyWageRate() | number:'1.0-0' }}</span>
              </div>

              <div class="sim-metric-row highlight">
                <span class="metric-label">Daily Outlay (10 Workers)</span>
                <span class="metric-val">₹{{ estimatedDailyPayroll() | number:'1.0-0' }}</span>
              </div>

              <div class="sim-divider"></div>

              <div class="sim-metric-row monthly-row">
                <span class="metric-label">Est. Monthly Payroll (6d/wk)</span>
                <span class="metric-val text-amber">₹{{ estimatedMonthlyPayroll() | number:'1.0-0' }}</span>
              </div>
            </div>

            <div class="sim-benefits-list">
              <div class="benefit-item">
                <span class="material-symbols-outlined check-ico">check_circle</span>
                <span>Fast Bulk Crew Attendance</span>
              </div>
              <div class="benefit-item">
                <span class="material-symbols-outlined check-ico">check_circle</span>
                <span>Automatic Wage Summary & Pay Stubs</span>
              </div>
              <div class="benefit-item">
                <span class="material-symbols-outlined check-ico">check_circle</span>
                <span>Advance Payment Deduction Tracking</span>
              </div>
            </div>
          </div>

          <div class="summary-tip-box">
            <span class="material-symbols-outlined tip-icon">help_outline</span>
            <p class="tip-text">
              You can adjust individual worker rates, overtime, or deductions anytime under the Employees tab.
            </p>
          </div>
        </div>
      </div>
    </section>
  `,
  styles: [`
    .workforce-config-section {
      width: 100%;
    }

    .step-intro-header {
      margin-bottom: 14px;
      text-align: left;

      .intro-heading {
        font-size: 19px;
        font-weight: 700;
        color: var(--text-primary);
        letter-spacing: -0.025em;
        line-height: 1.25;
        margin: 0 0 3px;

        @media (max-width: 640px) {
          font-size: 17px;
        }
      }

      .intro-desc {
        font-size: 12.5px;
        color: var(--text-muted);
        line-height: 1.45;
        margin: 0;
        max-width: 680px;
      }
    }

    .split-setup-grid {
      display: grid;
      grid-template-columns: 1.35fr 1fr;
      gap: 18px;
      align-items: start;

      @media (max-width: 860px) {
        grid-template-columns: 1fr;
        gap: 16px;
      }
    }

    .setup-card {
      background: var(--surface);
      border: 1px solid var(--border);
      border-radius: var(--r-lg);
      box-shadow: var(--shadow-sm);
      padding: 20px 22px;
      display: flex;
      flex-direction: column;
      gap: 14px;

      @media (max-width: 640px) {
        padding: 16px 14px;
        border-radius: var(--r-md);
      }
    }

    .card-header-block {
      text-align: left;
      padding-bottom: 10px;
      border-bottom: 1px solid var(--border);

      .card-title {
        font-size: 14.5px;
        font-weight: 700;
        color: var(--text-primary);
        letter-spacing: -0.015em;
        margin: 0 0 2px;
      }

      .card-subtitle {
        font-size: 12px;
        color: var(--text-muted);
        margin: 0;
        line-height: 1.35;
      }
    }

    .form-select {
      width: 100%;
      height: 38px;
      min-height: 38px;
      padding: 0 12px;
      font-size: 13px;
      color: var(--text-primary);
      background: var(--surface);
      border: 1px solid var(--border);
      border-radius: var(--r-sm);
      outline: none;
      cursor: pointer;
      transition: border-color 0.15s ease, box-shadow 0.15s ease;

      &:hover:not(:disabled) {
        border-color: var(--border-strong);
      }

      &:focus {
        border-color: var(--brand-amber);
        box-shadow: 0 0 0 3px var(--brand-amber-subtle);
      }
    }

    .setting-section {
      display: flex;
      flex-direction: column;
      gap: 6px;
      text-align: left;
    }

    .setting-label-row {
      display: flex;
      flex-direction: column;
      gap: 1px;

      .setting-title {
        font-size: 12.5px;
        font-weight: 700;
        color: var(--text-primary);
      }

      .setting-desc {
        font-size: 11.5px;
        color: var(--text-muted);
      }
    }

    .segmented-control {
      display: flex;
      gap: 6px;

      @media (max-width: 520px) {
        flex-direction: column;
      }
    }

    .segment-btn {
      flex: 1;
      padding: 7px 10px;
      border-radius: var(--r-sm);
      background: var(--bg-subtle);
      border: 1px solid var(--border);
      cursor: pointer;
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      gap: 1px;
      text-align: center;
      transition: all 0.15s ease;

      .segment-primary {
        font-size: 12.5px;
        font-weight: 700;
        color: var(--text-secondary);
      }

      .segment-secondary {
        font-size: 10px;
        color: var(--text-muted);
      }

      &:hover {
        background: var(--surface-hover);
        border-color: var(--border-strong);

        .segment-primary {
          color: var(--text-primary);
        }
      }

      &.active {
        background: var(--surface);
        border-color: var(--brand-amber);
        box-shadow: 0 0 0 2px var(--brand-amber-subtle);

        .segment-primary {
          color: var(--text-primary);
        }

        .segment-secondary {
          color: var(--brand-amber);
          font-weight: 600;
        }
      }
    }

    .wage-presets-grid {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: 6px;

      @media (max-width: 580px) {
        grid-template-columns: repeat(2, 1fr);
      }
    }

    .wage-card-btn {
      padding: 7px 6px;
      border-radius: var(--r-sm);
      background: var(--bg-subtle);
      border: 1px solid var(--border);
      cursor: pointer;
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      gap: 1px;
      text-align: center;
      transition: all 0.15s ease;

      .wage-amount {
        font-size: 12.5px;
        font-weight: 700;
        color: var(--text-secondary);
      }

      .wage-unit {
        font-size: 10px;
        color: var(--text-muted);
      }

      &:hover {
        background: var(--surface-hover);
        border-color: var(--border-strong);

        .wage-amount {
          color: var(--text-primary);
        }
      }

      &.active {
        background: var(--surface);
        border-color: var(--brand-amber);
        box-shadow: 0 0 0 2px var(--brand-amber-subtle);

        .wage-amount {
          color: var(--text-primary);
        }

        .wage-unit {
          color: var(--brand-amber);
          font-weight: 600;
        }
      }
    }

    .setup-actions-row {
      display: flex;
      align-items: center;
      justify-content: flex-end;
      gap: 10px;
      margin-top: 6px;
      padding-top: 10px;
      border-top: 1px solid var(--border);

      @media (max-width: 520px) {
        .btn {
          width: 100%;
        }
      }
    }

    .submit-action-btn {
      height: 38px;
      padding: 0 18px;
      font-size: 13px;
      font-weight: 600;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      gap: 7px;
      border-radius: var(--r-sm);
      background: var(--primary);
      color: var(--primary-text);
      border: 1px solid var(--primary-border);
      cursor: pointer;
      transition: background 0.15s ease;

      .material-symbols-outlined {
        font-size: 16px;
      }

      &:hover:not(:disabled) {
        background: var(--primary-hover);
      }
    }

    .preview-sidebar-card {
      display: flex;
      flex-direction: column;
      gap: 10px;
    }

    .preview-header-label {
      display: flex;
      align-items: center;
      gap: 5px;
      font-size: 11px;
      font-weight: 700;
      color: var(--text-muted);
      text-transform: uppercase;
      letter-spacing: 0.04em;
      text-align: left;

      .preview-ico {
        font-size: 15px;
        color: var(--brand-amber);
      }
    }

    .summary-card {
      background: var(--surface);
      border: 1px solid var(--border);
      border-radius: var(--r-lg);
      box-shadow: var(--shadow-sm);
      padding: 16px 18px;
      display: flex;
      flex-direction: column;
      gap: 12px;
      text-align: left;

      @media (max-width: 640px) {
        padding: 14px;
      }
    }

    .simulator-card {
      .sim-header {
        display: flex;
        align-items: center;
        justify-content: space-between;

        .sim-tag {
          font-size: 11px;
          font-weight: 700;
          color: var(--text-primary);
        }

        .sim-shift-tag {
          font-size: 11px;
          color: var(--brand-amber);
          font-weight: 600;
          background: var(--brand-amber-subtle);
          padding: 1px 6px;
          border-radius: var(--r-full);
        }
      }

      .sim-metrics-list {
        display: flex;
        flex-direction: column;
        gap: 6px;
        background: var(--bg-subtle);
        border: 1px solid var(--border);
        border-radius: var(--r-sm);
        padding: 8px 12px;
      }

      .sim-metric-row {
        display: flex;
        align-items: center;
        justify-content: space-between;
        font-size: 12px;

        .metric-label {
          color: var(--text-muted);
        }

        .metric-val {
          font-weight: 600;
          color: var(--text-primary);

          &.text-amber {
            color: var(--brand-amber);
            font-weight: 700;
            font-size: 13px;
          }
        }

        &.highlight {
          .metric-val {
            font-weight: 700;
          }
        }
      }

      .sim-divider {
        height: 1px;
        background: var(--border);
        margin: 1px 0;
      }

      .sim-benefits-list {
        display: flex;
        flex-direction: column;
        gap: 5px;

        .benefit-item {
          display: flex;
          align-items: center;
          gap: 5px;
          font-size: 11.5px;
          color: var(--text-secondary);

          .check-ico {
            font-size: 14px;
            color: var(--success);
            flex-shrink: 0;
          }
        }
      }
    }

    .summary-tip-box {
      display: flex;
      align-items: flex-start;
      gap: 6px;
      padding: 8px 12px;
      background: var(--bg-subtle);
      border: 1px solid var(--border);
      border-radius: var(--r-sm);

      .tip-icon {
        font-size: 15px;
        color: var(--brand-amber);
        margin-top: 1px;
        flex-shrink: 0;
      }

      .tip-text {
        font-size: 11.5px;
        color: var(--text-secondary);
        line-height: 1.35;
        margin: 0;
      }
    }
  `],
})
export class WorkforceConfigComponent implements OnInit, OnChanges {
  private toast = inject(ToastService);

  @Input() projects: ProjectResponseDto[] = [];
  @Input() projectId: number | null = null;

  @Output() projectIdChange = new EventEmitter<number | null>();
  @Output() configSaved = new EventEmitter<WorkforceDefaults>();

  activeProjectId = signal<number | null>(null);
  shiftDuration = signal<number>(8);
  dailyWageRate = signal<number>(650);
  overtimeRate = signal<string>("1.5x Standard Hourly");
  workDaysPerWeek = signal<number>(6);

  readonly wagePresets: WagePreset[] = [
    { amount: 500, label: "₹500 / day" },
    { amount: 650, label: "₹650 / day" },
    { amount: 800, label: "₹800 / day" },
    { amount: 1000, label: "₹1,000 / day" },
  ];

  readonly shiftOptions = [8, 9, 10];

  selectedProjectName = computed(() => {
    const pid = this.activeProjectId();
    if (!pid) return "";
    return this.projects.find((p) => p.id === pid)?.name || "";
  });

  estimatedDailyPayroll = computed(() => {
    return this.dailyWageRate() * 10;
  });

  estimatedMonthlyPayroll = computed(() => {
    return this.dailyWageRate() * 10 * this.workDaysPerWeek() * 4;
  });

  ngOnInit() {
    this.activeProjectId.set(this.projectId);
    this.loadSavedDefaults(this.projectId);
  }

  ngOnChanges(changes: SimpleChanges) {
    if (changes["projectId"] && !changes["projectId"].firstChange) {
      const nextId = changes["projectId"].currentValue ?? null;
      this.activeProjectId.set(nextId);
      this.loadSavedDefaults(nextId);
    }
  }

  loadSavedDefaults(projectId: number | null) {
    const saved = getWorkforceDefaults(projectId);
    this.shiftDuration.set(saved.shiftHours);
    this.dailyWageRate.set(saved.dailyWage);
    this.overtimeRate.set(saved.overtime);
    this.workDaysPerWeek.set(saved.workDays);
  }

  onProjectSelected(rawVal: string | number | null) {
    const nextId = rawVal === "" || rawVal === null || rawVal === undefined ? null : Number(rawVal);
    this.activeProjectId.set(nextId);
    this.loadSavedDefaults(nextId);
    this.projectIdChange.emit(nextId);
  }

  setShift(hours: number) {
    this.shiftDuration.set(hours);
  }

  setWage(amount: number) {
    this.dailyWageRate.set(amount);
  }

  setOvertime(rate: string) {
    this.overtimeRate.set(rate);
  }

  submitWorkforceDefaults() {
    const defaults: WorkforceDefaults = {
      projectId: this.activeProjectId(),
      shiftHours: this.shiftDuration(),
      dailyWage: this.dailyWageRate(),
      overtime: this.overtimeRate(),
      workDays: this.workDaysPerWeek(),
    };
    saveWorkforceDefaults(defaults);
    this.configSaved.emit(defaults);

    const projectName = this.selectedProjectName();
    this.toast.success(
      projectName
        ? `Workforce wage rules and shift defaults saved for "${projectName}".`
        : "Workforce wage rules and shift defaults saved."
    );
  }
}
