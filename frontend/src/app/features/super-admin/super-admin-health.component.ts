// src/app/features/super-admin/super-admin-health.component.ts
import {
  Component,
  OnInit,
  inject,
  signal,
  ChangeDetectionStrategy,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { HttpClient } from "@angular/common/http";
import { environment } from "../../../environments/environment";
import { ToastService, SkeletonComponent } from "../../shared/components/ui.components";

interface SystemHealthData {
  status: string;
  database: {
    status: string;
    latencyMs: number;
    engine: string;
    tableCounts: {
      organizations: number;
      users: number;
      projects: number;
      tasks: number;
      materials: number;
      expenses: number;
      dailyReports: number;
      auditLogs: number;
      subscriptionPlans: number;
      activeSubscriptions: number;
    };
  };
  server: {
    dotNetVersion: string;
    osVersion: string;
    processMemoryMb: number;
    uptimeFormatted: string;
    serverTimeUtc: string;
  };
}

@Component({
  selector: "ss-super-admin-health",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, SkeletonComponent],
  template: `
    <div class="health-page animate-page">
      <!-- Top Action Toolbar -->
      <div class="health-toolbar">
        <div class="toolbar-left">
          <div class="live-status-pill" [class.healthy]="data()?.status === 'Healthy'">
            <span class="pulse-dot"></span>
            <span class="status-text">{{ data()?.status === 'Healthy' ? 'Telemetry Live' : 'Checking System' }}</span>
          </div>
          @if (lastChecked()) {
            <span class="last-checked-tag">
              <span>Updated {{ lastChecked() | date:'mediumTime' }}</span>
            </span>
          }
        </div>

        <div class="toolbar-actions">
          <button class="btn btn-secondary" (click)="loadHealth()" [disabled]="loading()">
            <span class="material-symbols-outlined" [class.spin-icon]="loading()">refresh</span>
            <span>Refresh Diagnostics</span>
          </button>
        </div>
      </div>

      <!-- Loading Skeleton -->
      @if (loading() && !data()) {
        <div class="status-hero-card">
          <div class="d-flex align-items-center gap-3">
            <ss-skeleton width="24px" height="24px" radius="50%"></ss-skeleton>
            <div class="d-flex flex-column gap-2">
              <ss-skeleton width="220px" height="18px"></ss-skeleton>
              <ss-skeleton width="320px" height="13px"></ss-skeleton>
            </div>
          </div>
          <div class="d-flex gap-4">
            <ss-skeleton width="110px" height="38px" radius="6px"></ss-skeleton>
            <ss-skeleton width="110px" height="38px" radius="6px"></ss-skeleton>
          </div>
        </div>

        <div class="section-title">
          <h3>Database Table Row Counts</h3>
        </div>

        <div class="kpi-grid">
          @for (i of [1, 2, 3, 4, 5, 6, 7, 8, 9, 10]; track i) {
            <div class="ss-card metric-card">
              <ss-skeleton width="42px" height="42px" radius="8px"></ss-skeleton>
              <div class="d-flex flex-column gap-2 flex-1">
                <ss-skeleton width="50px" height="22px"></ss-skeleton>
                <ss-skeleton width="110px" height="12px"></ss-skeleton>
              </div>
            </div>
          }
        </div>

        <div class="section-title mt-6">
          <h3>Runtime & Infrastructure</h3>
        </div>

        <div class="runtime-grid">
          <div class="ss-card runtime-card">
            <div class="d-flex flex-column gap-3">
              <ss-skeleton width="100%" height="18px"></ss-skeleton>
              <ss-skeleton width="100%" height="18px"></ss-skeleton>
              <ss-skeleton width="100%" height="18px"></ss-skeleton>
              <ss-skeleton width="100%" height="18px"></ss-skeleton>
            </div>
          </div>
          <div class="ss-card runtime-card">
            <div class="d-flex flex-column gap-3">
              <ss-skeleton width="100%" height="18px"></ss-skeleton>
              <ss-skeleton width="100%" height="18px"></ss-skeleton>
              <ss-skeleton width="100%" height="18px"></ss-skeleton>
              <ss-skeleton width="100%" height="18px"></ss-skeleton>
            </div>
          </div>
        </div>
      }

      @if (error()) {
        <div class="alert-box alert-danger">
          <span class="material-symbols-outlined">error</span>
          <div class="alert-msg">{{ error() }}</div>
          <button class="btn btn-sm btn-danger" (click)="loadHealth()">Retry</button>
        </div>
      }

      @if (data(); as d) {
        <!-- Status Hero Banner -->
        <div class="status-hero-card" [class.healthy]="d.status === 'Healthy'">
          <div class="status-left">
            <div class="status-indicator-dot"></div>
            <div>
              <div class="status-title">All Core Services Operational</div>
              <div class="status-sub">
                PostgreSQL pool connection responding in 
                <span class="latency-highlight" [class.latency-good]="d.database.latencyMs < 300">
                  {{ d.database.latencyMs }}ms
                </span>
                • Engine: {{ d.database.engine }}
              </div>
            </div>
          </div>

          <div class="status-right">
            <div class="status-metric">
              <span class="metric-lbl">Process Memory</span>
              <span class="metric-val">{{ d.server.processMemoryMb }} MB</span>
            </div>
            <div class="status-metric">
              <span class="metric-lbl">Uptime</span>
              <span class="metric-val text-amber">{{ d.server.uptimeFormatted }}</span>
            </div>
          </div>
        </div>

        <!-- Database Table Records Grid (All 10 Tables) -->
        <div class="section-title">
          <h3>Database Table Row Counts</h3>
        </div>

        <div class="kpi-grid">
          <div class="ss-card metric-card">
            <div class="card-icon-wrap icon-purple">
              <span class="material-symbols-outlined">domain</span>
            </div>
            <div class="metric-content">
              <div class="metric-number">{{ d.database.tableCounts.organizations }}</div>
              <div class="metric-name">Organizations</div>
            </div>
          </div>

          <div class="ss-card metric-card">
            <div class="card-icon-wrap icon-blue">
              <span class="material-symbols-outlined">group</span>
            </div>
            <div class="metric-content">
              <div class="metric-number">{{ d.database.tableCounts.users }}</div>
              <div class="metric-name">Platform Users</div>
            </div>
          </div>

          <div class="ss-card metric-card">
            <div class="card-icon-wrap icon-teal">
              <span class="material-symbols-outlined">card_membership</span>
            </div>
            <div class="metric-content">
              <div class="metric-number">{{ d.database.tableCounts.activeSubscriptions }}</div>
              <div class="metric-name">Active Subscriptions</div>
            </div>
          </div>

          <div class="ss-card metric-card">
            <div class="card-icon-wrap icon-gold">
              <span class="material-symbols-outlined">layers</span>
            </div>
            <div class="metric-content">
              <div class="metric-number">{{ d.database.tableCounts.subscriptionPlans }}</div>
              <div class="metric-name">Subscription Plans</div>
            </div>
          </div>

          <div class="ss-card metric-card">
            <div class="card-icon-wrap icon-amber">
              <span class="material-symbols-outlined">construction</span>
            </div>
            <div class="metric-content">
              <div class="metric-number">{{ d.database.tableCounts.projects }}</div>
              <div class="metric-name">Projects & Sites</div>
            </div>
          </div>

          <div class="ss-card metric-card">
            <div class="card-icon-wrap icon-green">
              <span class="material-symbols-outlined">task_alt</span>
            </div>
            <div class="metric-content">
              <div class="metric-number">{{ d.database.tableCounts.tasks }}</div>
              <div class="metric-name">Tasks & Work Orders</div>
            </div>
          </div>

          <div class="ss-card metric-card">
            <div class="card-icon-wrap icon-cyan">
              <span class="material-symbols-outlined">inventory_2</span>
            </div>
            <div class="metric-content">
              <div class="metric-number">{{ d.database.tableCounts.materials }}</div>
              <div class="metric-name">Materials in Inventory</div>
            </div>
          </div>

          <div class="ss-card metric-card">
            <div class="card-icon-wrap icon-red">
              <span class="material-symbols-outlined">receipt_long</span>
            </div>
            <div class="metric-content">
              <div class="metric-number">{{ d.database.tableCounts.expenses }}</div>
              <div class="metric-name">Expense Records</div>
            </div>
          </div>

          <div class="ss-card metric-card">
            <div class="card-icon-wrap icon-purple">
              <span class="material-symbols-outlined">history_edu</span>
            </div>
            <div class="metric-content">
              <div class="metric-number">{{ d.database.tableCounts.dailyReports }}</div>
              <div class="metric-name">Daily Site Logs</div>
            </div>
          </div>

          <div class="ss-card metric-card">
            <div class="card-icon-wrap icon-gold">
              <span class="material-symbols-outlined">history</span>
            </div>
            <div class="metric-content">
              <div class="metric-number">{{ d.database.tableCounts.auditLogs }}</div>
              <div class="metric-name">Audit Trail Events</div>
            </div>
          </div>
        </div>

        <!-- Runtime & Environment Specifications (No Repetition) -->
        <div class="section-title mt-6">
          <span class="material-symbols-outlined">terminal</span>
          <h3>Runtime & Infrastructure</h3>
        </div>

        <div class="runtime-grid">
          <div class="ss-card runtime-card">
            <div class="runtime-row">
              <span class="runtime-lbl">.NET Core Runtime</span>
              <span class="runtime-val badge-mono">v{{ d.server.dotNetVersion }}</span>
            </div>
            <div class="runtime-row">
              <span class="runtime-lbl">Host Operating System</span>
              <span class="runtime-val">{{ d.server.osVersion }}</span>
            </div>
            <div class="runtime-row">
              <span class="runtime-lbl">Process Working Memory</span>
              <span class="runtime-val">{{ d.server.processMemoryMb }} MB Allocated</span>
            </div>
            <div class="runtime-row">
              <span class="runtime-lbl">Server UTC Clock</span>
              <span class="runtime-val">{{ d.server.serverTimeUtc | date:'medium' }}</span>
            </div>
          </div>

          <div class="ss-card runtime-card">
            <div class="runtime-row">
              <span class="runtime-lbl">Database Cluster</span>
              <span class="runtime-val text-success">Supabase Pooler</span>
            </div>
            <div class="runtime-row">
              <span class="runtime-lbl">Database Engine</span>
              <span class="runtime-val">{{ d.database.engine }}</span>
            </div>
            <div class="runtime-row">
              <span class="runtime-lbl">Ping Latency</span>
              <span class="runtime-val text-success">{{ d.database.latencyMs }} ms (Operational)</span>
            </div>
            <div class="runtime-row">
              <span class="runtime-lbl">Total Service Uptime</span>
              <span class="runtime-val text-amber">{{ d.server.uptimeFormatted }}</span>
            </div>
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    .health-page {
      display: flex;
      flex-direction: column;
      gap: 1.5rem;
      width: 100%;
    }

    .health-toolbar {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 1rem;
      flex-wrap: wrap;
      padding-bottom: 0.5rem;
    }

    .toolbar-left {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      flex-wrap: wrap;
    }

    .live-status-pill {
      display: inline-flex;
      align-items: center;
      gap: 0.5rem;
      padding: 0.35rem 0.85rem;
      border-radius: var(--r-full);
      background: var(--surface);
      border: 1px solid var(--border);
      font-size: 0.8rem;
      font-weight: 700;
      color: var(--text-secondary);
      &.online,
      &.healthy {
        background: var(--success-bg);
        border-color: var(--success-border);
        color: var(--success);
      }
    }

    .pulse-dot {
      width: 8px;
      height: 8px;
      border-radius: var(--r-full);
      background: var(--success);
      box-shadow: 0 0 0 3px var(--success-subtle);
      animation: pulseDot 2s infinite ease-in-out;
    }

    @keyframes pulseDot {
      0%, 100% { box-shadow: 0 0 0 3px var(--success-subtle); }
      50% { box-shadow: 0 0 0 6px var(--success-border); }
    }

    .last-checked-tag {
      font-size: 0.8rem;
      color: var(--text-muted);
      display: flex;
      align-items: center;
      gap: 0.4rem;
    }

    .toolbar-actions {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      margin-left: auto;
    }

    @media (max-width: 640px) {
      .health-toolbar {
        flex-direction: column;
        align-items: stretch;
      }
      .toolbar-actions {
        width: 100%;
        margin-left: 0;

        .btn {
          width: 100%;
          justify-content: center;
        }
      }
    }

    .status-hero-card {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 16px 20px;
      border-radius: var(--r-md);
      background: var(--surface);
      border: 1px solid var(--border);
      box-shadow: var(--shadow-sm);
      margin-bottom: 24px;
      flex-wrap: wrap;
      gap: 16px;
      transition: all 0.2s ease;

      &.healthy {
        border-color: rgba(16, 185, 129, 0.35);
        background: linear-gradient(90deg, rgba(16, 185, 129, 0.05) 0%, var(--surface) 35%);
      }
    }

    .status-left {
      display: flex;
      align-items: center;
      gap: 14px;
    }

    .status-indicator-dot {
      width: 12px;
      height: 12px;
      border-radius: var(--r-full);
      background: var(--success);
      box-shadow: 0 0 0 3px var(--success-subtle);
      animation: pulseIndicator 2s infinite ease-in-out;
      flex-shrink: 0;
    }

    @keyframes pulseIndicator {
      0%, 100% {
        box-shadow: 0 0 0 3px var(--success-subtle);
        transform: scale(1);
      }
      50% {
        box-shadow: 0 0 0 7px rgba(16, 185, 129, 0.15);
        transform: scale(1.06);
      }
    }

    .status-title {
      font-family: var(--font-heading);
      font-size: 15px;
      font-weight: 700;
      color: var(--text-primary);
      letter-spacing: -0.015em;
    }

    .status-sub {
      font-size: 12.5px;
      color: var(--text-muted);
      margin-top: 2px;
      line-height: 1.45;
    }

    .latency-highlight {
      font-weight: 700;
      font-family: var(--font-mono);
      padding: 1px 6px;
      border-radius: var(--r-xs);
      font-size: 11.5px;
    }

    .latency-good {
      background: var(--success-bg);
      color: var(--success);
      border: 1px solid var(--success-border);
    }

    .status-right {
      display: flex;
      align-items: center;
      gap: 24px;
    }

    .status-metric {
      display: flex;
      flex-direction: column;
      align-items: flex-end;
      gap: 2px;
    }

    .metric-lbl {
      font-size: 11px;
      font-weight: 600;
      color: var(--text-muted);
      text-transform: uppercase;
      letter-spacing: 0.05em;
    }

    .metric-val {
      font-family: var(--font-heading);
      font-size: 16px;
      font-weight: 800;
      color: var(--text-primary);
      font-variant-numeric: tabular-nums;
    }

    .section-title {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      margin-top: 0.5rem;
      color: var(--text-primary);

      span {
        color: var(--accent-amber);
        font-size: 1.3rem;
      }

      h3 {
        font-size: 1rem;
        font-weight: 700;
        margin: 0;
      }
    }

    .kpi-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(220px, 1fr));
      gap: 1rem;
    }

    .metric-card {
      display: flex;
      align-items: center;
      gap: 1rem;
      padding: 1rem 1.25rem;
      transition: transform 0.2s, box-shadow 0.2s;

      &:hover {
        transform: translateY(-2px);
      }
    }

    .card-icon-wrap {
      width: 44px;
      height: 44px;
      border-radius: var(--r-md);
      display: flex;
      align-items: center;
      justify-content: center;

      span {
        font-size: 1.4rem;
      }
    }

    .icon-purple { background: var(--info-bg); color: var(--info); }
    .icon-blue { background: var(--info-bg); color: var(--info); }
    .icon-amber { background: var(--brand-amber-subtle); color: var(--brand-amber); }
    .icon-green { background: var(--success-bg); color: var(--success); }
    .icon-teal { background: var(--info-bg); color: var(--info); }
    .icon-red { background: var(--danger-bg); color: var(--danger); }
    .icon-cyan { background: var(--info-bg); color: var(--info); }
    .icon-gold { background: var(--brand-amber-subtle); color: var(--brand-amber); }

    .metric-number {
      font-size: 1.4rem;
      font-weight: 800;
      color: var(--text-primary);
      line-height: 1.1;
    }

    .metric-name {
      font-size: 0.78rem;
      color: var(--text-muted);
      margin-top: 3px;
    }

    .runtime-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(260px, 1fr));
      gap: 1rem;
    }

    .runtime-card {
      padding: 1.25rem;
      display: flex;
      flex-direction: column;
      gap: 0.85rem;
      min-width: 0;
    }

    .runtime-row {
      display: flex;
      justify-content: space-between;
      align-items: center;
      border-bottom: 1px solid var(--border-color);
      padding-bottom: 0.65rem;
      gap: 0.5rem;
      flex-wrap: wrap;

      &:last-child {
        border-bottom: none;
        padding-bottom: 0;
      }
    }

    .runtime-lbl {
      font-size: 0.85rem;
      color: var(--text-muted);
    }

    .runtime-val {
      font-size: 0.875rem;
      font-weight: 600;
      color: var(--text-primary);
    }

    .badge-mono {
      font-family: monospace;
      background: rgba(255, 255, 255, 0.06);
      padding: 2px 8px;
      border-radius: 4px;
    }

    .spin-icon {
      animation: spin 1s infinite linear;
    }

    @keyframes spin {
      from { transform: rotate(0deg); }
      to { transform: rotate(360deg); }
    }

    @media (max-width: 768px) {
      .status-hero-card {
        flex-direction: column;
        align-items: flex-start;
      }
      .status-right {
        width: 100%;
        justify-content: space-between;
      }
      .status-metric {
        align-items: flex-start;
      }
    }
  `]
})
export class SuperAdminHealthComponent implements OnInit {
  private http = inject(HttpClient);
  private toast = inject(ToastService);

  loading = signal(false);
  error = signal("");
  data = signal<SystemHealthData | null>(null);
  lastChecked = signal<Date | null>(null);

  ngOnInit() {
    this.loadHealth();
  }

  loadHealth() {
    this.loading.set(true);
    this.error.set("");

    this.http.get<any>(`${environment.apiUrl}/system/health`).subscribe({
      next: (res) => {
        this.data.set(res.data);
        this.lastChecked.set(new Date());
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(err?.error?.message || "Failed to load system diagnostics.");
        this.loading.set(false);
      },
    });
  }
}
