// src/app/features/payments/payments.component.ts
import {
  Component,
  OnInit,
  inject,
  signal,
  computed,
  ChangeDetectionStrategy,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { ReactiveFormsModule, FormsModule, FormBuilder, Validators } from "@angular/forms";
import { PaymentService, ProjectService, UserService } from "../../core/services/api.services";
import { AuthService } from "../../core/services/auth.service";
import { ToastService } from "../../shared/components/ui.components";
import { ConfirmService } from "../../shared/components/confirm-modal.component";
import {
  PaymentResponseDto,
  CreatePaymentDto,
  LabourWageSummaryDto,
  ProjectResponseDto,
  UserResponseDto,
} from "../../core/models/domain.models";
import {
  AvatarComponent,
  BadgeComponent,
  ModalComponent,
  EmptyStateComponent,
  SkeletonComponent,
  KpiCardComponent,
  CustomSelectComponent,
  CustomSelectOption,
} from "../../shared/components/ui.components";
import { InrFormatPipe, SsDatePipe } from "../../shared/pipes/format.pipe";
import { toIsoDateString } from "../../core/utils/date.utils";

@Component({
  selector: "ss-payments",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    FormsModule,
    AvatarComponent,
    ModalComponent,
    EmptyStateComponent,
    SkeletonComponent,
    KpiCardComponent,
    CustomSelectComponent,
    InrFormatPipe,
    SsDatePipe,
  ],
  templateUrl: "./payments.component.html",
  styleUrl: "./payments.component.scss",
})
export class PaymentsComponent implements OnInit {
  private paymentSvc = inject(PaymentService);
  private projectSvc = inject(ProjectService);
  private userSvc = inject(UserService);
  auth = inject(AuthService);
  private toast = inject(ToastService);
  private confirm = inject(ConfirmService);
  private fb = inject(FormBuilder);

  // ── State Signals ───────────────────────────────────
  activeTab = signal<"history" | "wages">("history");
  payments = signal<PaymentResponseDto[]>([]);
  wageSummaries = signal<LabourWageSummaryDto[]>([]);
  projects = signal<ProjectResponseDto[]>([]);
  workforce = signal<UserResponseDto[]>([]);
  loading = signal(true);
  error = signal("");

  // Filters
  selectedProjectId = signal<number | null>(null);
  selectedPaymentType = signal<string>("");
  searchTerm = signal<string>("");

  paymentTypeOptions: CustomSelectOption[] = [
    { value: "DAILY", label: "Daily Wage", icon: "engineering" },
    { value: "WEEKLY", label: "Weekly Payout", icon: "date_range" },
    { value: "MONTHLY", label: "Monthly Settlement", icon: "calendar_month" },
    { value: "ADVANCE", label: "Advance / Loan", icon: "request_quote" },
    { value: "BONUS", label: "Bonus / Incentive", icon: "military_tech" },
    { value: "DEDUCTION", label: "Deduction / Penalty", icon: "money_off" },
  ];

  paymentMethodOptions: CustomSelectOption[] = [
    { value: "CASH", label: "Cash", icon: "payments" },
    { value: "UPI", label: "Electronic / Mobile Pay (UPI)", icon: "qr_code_2" },
    { value: "BANK_TRANSFER", label: "Bank Wire / Transfer", icon: "account_balance" },
    { value: "CHEQUE", label: "Cheque", icon: "description" },
  ];

  // Total Disbursed computed
  totalDisbursed = computed(() => {
    return this.payments().reduce((sum, p) => sum + (p.amount || 0), 0);
  });

  totalPendingWages = computed(() => {
    return this.wageSummaries().reduce((sum, w) => sum + (w.pendingAmount || 0), 0);
  });

  // Modals
  createModalOpen = signal(false);
  actionLoading = signal(false);

  // Forms
  createForm = this.fb.group({
    userId: [null as number | null, [Validators.required]],
    projectId: [null as number | null],
    amount: [0, [Validators.required, Validators.min(1)]],
    paymentDate: [toIsoDateString(), [Validators.required]],
    paymentType: ["DAILY", [Validators.required]],
    paymentMethod: ["CASH", [Validators.required]],
    referenceNumber: [""],
    notes: [""],
  });

  ngOnInit() {
    this.loadProjects();
    this.loadWorkforce();
    this.loadPayments();
    this.loadWageSummaries();
  }

  loadProjects() {
    this.projectSvc.getAll({ pageSize: 100 }).subscribe({
      next: (res) => this.projects.set(res.data || []),
    });
  }

  loadWorkforce() {
    this.userSvc.getAll({ pageSize: 100, isActive: true }).subscribe({
      next: (res) => this.workforce.set(res.data || []),
    });
  }

  loadPayments() {
    this.loading.set(true);
    this.error.set("");

    this.paymentSvc
      .getAll({
        projectId: this.selectedProjectId() || undefined,
        paymentType: this.selectedPaymentType() || undefined,
        pageSize: 100,
      })
      .subscribe({
        next: (res) => {
          this.payments.set(res.data || []);
          this.loading.set(false);
        },
        error: (err) => {
          this.error.set(err?.error?.message || "Failed to load payments.");
          this.loading.set(false);
        },
      });
  }

  loadWageSummaries() {
    this.paymentSvc.getLabourWageSummary(this.selectedProjectId() || undefined).subscribe({
      next: (summaries) => this.wageSummaries.set(summaries || []),
    });
  }

  onProjectFilter(val: string) {
    this.selectedProjectId.set(val ? Number(val) : null);
    this.loadPayments();
    this.loadWageSummaries();
  }

  onPaymentTypeFilter(type: string) {
    this.selectedPaymentType.set(type);
    this.loadPayments();
  }

  openRecordModal(workerId?: number) {
    this.createForm.reset({
      userId: workerId || this.workforce()[0]?.id || 0,
      projectId: this.selectedProjectId() || null,
      paymentDate: toIsoDateString(),
      paymentType: "DAILY",
      paymentMethod: "CASH",
      amount: 500,
    });
    this.createModalOpen.set(true);
  }

  submitPayment() {
    if (this.createForm.invalid) return;
    this.actionLoading.set(true);

    const v = this.createForm.value;
    const dto: CreatePaymentDto = {
      userId: Number(v.userId),
      projectId: v.projectId ? Number(v.projectId) : undefined,
      amount: Number(v.amount),
      paymentDate: v.paymentDate || '',
      paymentType: v.paymentType || "DAILY",
      paymentMethod: v.paymentMethod || "CASH",
      referenceNumber: v.referenceNumber || undefined,
      notes: v.notes || undefined,
    };

    this.paymentSvc.create(dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.createModalOpen.set(false);
        this.toast.success("Payment recorded.");
        this.loadPayments();
        this.loadWageSummaries();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to record payment.");
      },
    });
  }

  async deletePayment(p: PaymentResponseDto) {
    const confirmed = await this.confirm.open({
      title: "Delete Payment Record",
      message: `Delete payment of ₹${p.amount} recorded for ${p.userName}? This transaction will be removed from payment history.`,
      confirmLabel: "Delete Payment",
      danger: true,
    });

    if (confirmed) {
      this.paymentSvc.delete(p.id).subscribe({
        next: () => {
          this.toast.success("Payment deleted.");
          this.loadPayments();
          this.loadWageSummaries();
        },
        error: (err) => {
          this.toast.error(err?.error?.message || "Failed to delete payment.");
        },
      });
    }
  }
}
