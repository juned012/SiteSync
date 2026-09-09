// src/app/features/reports/reports.component.ts
import {
  Component,
  OnInit,
  inject,
  signal,
  computed,
  ChangeDetectionStrategy,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { FormsModule } from "@angular/forms";
import { Router } from "@angular/router";
import {
  ProjectService,
  ExpenseService,
  PaymentService,
  MaterialService,
  AttendanceService,
} from "../../core/services/api.services";
import { AuthService } from "../../core/services/auth.service";
import {
  ProjectResponseDto,
  ExpenseResponseDto,
  LabourWageSummaryDto,
  MaterialResponseDto,
  AttendanceResponseDto,
} from "../../core/models/domain.models";
import {
  BadgeComponent,
  ProgressBarComponent,
  SkeletonComponent,
  EmptyStateComponent,
  CustomSelectComponent,
  ToastService,
} from "../../shared/components/ui.components";
import { InrFormatPipe, SsDatePipe } from "../../shared/pipes/format.pipe";
import { toIsoDateString } from "../../core/utils/date.utils";
import { BRAND_CONFIG } from "../../core/constants/brand.constants";

type ReportType = "attendance" | "wages" | "expenses" | "materials" | "projects";

@Component({
  selector: "ss-reports",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    FormsModule,
    BadgeComponent,
    ProgressBarComponent,
    SkeletonComponent,
    EmptyStateComponent,
    CustomSelectComponent,
    InrFormatPipe,
    SsDatePipe,
  ],
  templateUrl: "./reports.component.html",
  styleUrl: "./reports.component.scss",
})
export class ReportsComponent implements OnInit {
  readonly brand = BRAND_CONFIG;
  private projectSvc = inject(ProjectService);
  private expenseSvc = inject(ExpenseService);
  private paymentSvc = inject(PaymentService);
  private matSvc = inject(MaterialService);
  private attSvc = inject(AttendanceService);
  private router = inject(Router);
  auth = inject(AuthService);
  private toast = inject(ToastService);

  // ── State Signals ───────────────────────────────────
  selectedReportType = signal<ReportType>("projects");
  selectedProjectId = signal<number | null>(null);
  startDate = signal<string>(toIsoDateString(new Date(Date.now() - 30 * 86400000)));
  endDate = signal<string>(toIsoDateString());

  projects = signal<ProjectResponseDto[]>([]);
  loading = signal(false);

  // Report Data
  projectsData = signal<ProjectResponseDto[]>([]);
  attendanceData = signal<AttendanceResponseDto[]>([]);
  wageData = signal<LabourWageSummaryDto[]>([]);
  expenseData = signal<ExpenseResponseDto[]>([]);
  materialData = signal<MaterialResponseDto[]>([]);

  isCurrentDataEmpty = computed(() => {
    const type = this.selectedReportType();
    if (type === "projects") return this.projectsData().length === 0;
    if (type === "wages") return this.wageData().length === 0;
    if (type === "expenses") return this.expenseData().length === 0;
    if (type === "attendance") return this.attendanceData().length === 0;
    if (type === "materials") return this.materialData().length === 0;
    return false;
  });

  ngOnInit() {
    this.loadProjects();
    this.generateReport();
  }

  navigateTo(path: string) {
    this.router.navigate([path]);
  }

  loadProjects() {
    this.projectSvc.getAll({ pageSize: 100 }).subscribe({
      next: (res) => this.projects.set(res.data || []),
    });
  }

  setReportType(type: ReportType) {
    this.selectedReportType.set(type);
    this.generateReport();
  }

  generateReport() {
    this.loading.set(true);
    const type = this.selectedReportType();
    const pid = this.selectedProjectId() || undefined;

    switch (type) {
      case "projects":
        this.projectSvc.getAll({ pageSize: 100 }).subscribe({
          next: (res) => {
            this.projectsData.set(res.data || []);
            this.loading.set(false);
          },
          error: () => this.loading.set(false),
        });
        break;

      case "attendance":
        this.attSvc
          .getAll({
            projectId: pid,
            startDate: `${this.startDate()}T00:00:00Z`,
            endDate: `${this.endDate()}T23:59:59Z`,
            pageSize: 200,
          })
          .subscribe({
            next: (res) => {
              this.attendanceData.set(res.data || []);
              this.loading.set(false);
            },
            error: () => this.loading.set(false),
          });
        break;

      case "wages":
        this.paymentSvc.getLabourWageSummary(pid).subscribe({
          next: (res) => {
            this.wageData.set(res || []);
            this.loading.set(false);
          },
          error: () => this.loading.set(false),
        });
        break;

      case "expenses":
        this.expenseSvc.getAll({ projectId: pid, pageSize: 200 }).subscribe({
          next: (res) => {
            this.expenseData.set(res.data || []);
            this.loading.set(false);
          },
          error: () => this.loading.set(false),
        });
        break;

      case "materials":
        this.matSvc.getAll({ pageSize: 200 }).subscribe({
          next: (res) => {
            this.materialData.set(res.data || []);
            this.loading.set(false);
          },
          error: () => this.loading.set(false),
        });
        break;
    }
  }

  exportPdf() {
    if (this.isCurrentDataEmpty()) {
      this.toast.error("No data available in the current report to export.");
      return;
    }
    window.print();
    this.toast.success("Printing report to PDF...");
  }

  exportCsv() {
    if (this.isCurrentDataEmpty()) {
      this.toast.error("No data available in the current report to export.");
      return;
    }

    const type = this.selectedReportType();
    let csvContent = "data:text/csv;charset=utf-8,";
    let filename = `${this.brand.reportsPrefix.toLowerCase()}_${type}_report_${Date.now()}.csv`;

    if (type === "projects") {
      csvContent += "ID,Project Name,Client,City,Budget,Total Spent,Progress,Status\n";
      this.projectsData().forEach((p) => {
        csvContent += `"${p.id}","${p.name}","${p.clientName || ''}","${p.city || ''}","${p.budget}","${p.totalExpenses}","${p.progress}%","${p.status}"\n`;
      });
    } else if (type === "wages") {
      csvContent += "Worker,Daily Wage,Days Worked,Half Days,Total Earned,Total Paid,Advance,Pending Balance\n";
      this.wageData().forEach((w) => {
        csvContent += `"${w.userName}","${w.dailyWage}","${w.daysWorked}","${w.halfDays}","${w.totalEarned}","${w.totalPaid}","${w.advancePaid}","${w.pendingAmount}"\n`;
      });
    } else if (type === "expenses") {
      csvContent += "ID,Project,Category,Amount,Date,Payment Method,Description\n";
      this.expenseData().forEach((e) => {
        csvContent += `"${e.id}","${e.projectName}","${e.category}","${e.amount}","${e.date}","${e.paymentMethod || ''}","${e.description || ''}"\n`;
      });
    } else if (type === "materials") {
      csvContent += "Material SKU,Category,Available Qty,Unit,Min Stock Level,Unit Price,Total Valuation\n";
      this.materialData().forEach((m) => {
        csvContent += `"${m.name}","${m.category}","${m.availableQty}","${m.unit}","${m.minStockLevel}","${m.unitPrice}","${m.availableQty * m.unitPrice}"\n`;
      });
    } else if (type === "attendance") {
      csvContent += "Date,Worker,Project,Status,Hours Worked,Marked By\n";
      this.attendanceData().forEach((a) => {
        csvContent += `"${a.date}","${a.userName}","${a.projectName || ''}","${a.status}","${a.hoursWorked}","${a.markedByName || ''}"\n`;
      });
    }

    const encodedUri = encodeURI(csvContent);
    const link = document.createElement("a");
    link.setAttribute("href", encodedUri);
    link.setAttribute("download", filename);
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    this.toast.success("CSV file downloaded successfully.");
  }
}
