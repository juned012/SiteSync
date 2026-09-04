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
              <span class="material-symbols-outlined fs-13">schedule</span>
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
          <span class="material-symbols-outlined">database</span>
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
          <span class="material-symbols-outlined">terminal</span>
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
          <span class="material-symbols-outlined">database</span>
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

      &.healthy {
        background: rgba(16, 185, 129, 0.1);
        border-color: rgba(16, 185, 129, 0.3);
        color: #10b981;
      }
    }

    .pulse-dot {
      width: 8px;
      height: 8px;
      border-radius: 50%;
      background: #10b981;
      box-shadow: 0 0 0 3px rgba(16, 185, 129, 0.25);
      animation: pulseDot 2s infinite ease-in-out;
    }

    @keyframes pulseDot {
      0%, 100% { box-shadow: 0 0 0 3px rgba(16, 185, 129, 0.25); }
      50% { box-shadow: 0 0 0 6px rgba(16, 185, 129, 0.45); }
    }

    .last-checked-tag {
      display: inline-flex;
      align-items: center;
      gap: 0.35rem;
      font-size: 0.8rem;
      color: var(--text-muted);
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
      padding: 1.25rem 1.5rem;
      border-radius: var(--r-lg);
      background: linear-gradient(135deg, rgba(16, 185, 129, 0.08), rgba(16, 185, 129, 0.02));
      border: 1px solid rgba(16, 185, 129, 0.25);
      gap: 1.5rem;
      flex-wrap: wrap;
    }

    .status-left {
      display: flex;
      align-items: center;
      gap: 1rem;
    }

    .status-indicator-dot {
      width: 14px;
      height: 14px;
      border-radius: 50%;
      background: #10b981;
      box-shadow: 0 0 0 4px rgba(16, 185, 129, 0.2);
      animation: pulse 2s infinite ease-in-out;
    }

    @keyframes pulse {
      0%, 100% { box-shadow: 0 0 0 4px rgba(16, 185, 129, 0.2); }
      50% { box-shadow: 0 0 0 8px rgba(16, 185, 129, 0.4); }
    }

    .status-title {
      font-size: 1.1rem;
      font-weight: 700;
      color: #10b981;
    }

    .status-sub {
      font-size: 0.85rem;
      color: var(--text-secondary);
      margin-top: 2px;
    }

    .latency-highlight {
      font-weight: 600;
      padding: 2px 6px;
      border-radius: 4px;
    }

    .latency-good {
      background: rgba(16, 185, 129, 0.15);
      color: #10b981;
    }

    .status-right {
      display: flex;
      gap: 1.5rem;
    }

    .status-metric {
      display: flex;
      flex-direction: column;
      align-items: flex-end;
    }

    .metric-lbl {
      font-size: 0.72rem;
      color: var(--text-muted);
      text-transform: uppercase;
      letter-spacing: 0.05em;
    }

    .metric-val {
      font-size: 1.15rem;
      font-weight: 700;
      color: var(--text-primary);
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

    .icon-purple { background: rgba(168, 85, 247, 0.15); color: #c084fc; }
    .icon-blue { background: rgba(59, 130, 246, 0.15); color: #60a5fa; }
    .icon-amber { background: rgba(245, 158, 11, 0.15); color: #fbbf24; }
    .icon-green { background: rgba(16, 185, 129, 0.15); color: #34d399; }
    .icon-teal { background: rgba(20, 184, 166, 0.15); color: #2dd4bf; }
    .icon-red { background: rgba(239, 68, 68, 0.15); color: #f87171; }
    .icon-cyan { background: rgba(6, 182, 212, 0.15); color: #22d3ee; }
    .icon-gold { background: rgba(234, 179, 8, 0.15); color: #facc15; }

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
