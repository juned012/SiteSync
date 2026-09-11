// src/app/features/expenses/expenses.component.ts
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
import { ExpenseService, ProjectService } from "../../core/services/api.services";
import { AuthService } from "../../core/services/auth.service";
import { ToastService } from "../../shared/components/ui.components";
import { ConfirmService } from "../../shared/components/confirm-modal.component";
import {
  ExpenseResponseDto,
  CreateExpenseDto,
  UpdateExpenseDto,
  ExpenseCategorySummaryDto,
  ProjectResponseDto,
} from "../../core/models/domain.models";
import {
  ModalComponent,
  EmptyStateComponent,
  SkeletonComponent,
  KpiCardComponent,
  ProgressBarComponent,
  CustomSelectComponent,
  CustomSelectOption,
} from "../../shared/components/ui.components";
import { InrFormatPipe, SsDatePipe } from "../../shared/pipes/format.pipe";
import { toIsoDateString } from "../../core/utils/date.utils";

@Component({
  selector: "ss-expenses",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    FormsModule,
    ModalComponent,
    EmptyStateComponent,
    SkeletonComponent,
    ProgressBarComponent,
    CustomSelectComponent,
    InrFormatPipe,
    SsDatePipe,
  ],
  templateUrl: "./expenses.component.html",
  styleUrl: "./expenses.component.scss",
})
export class ExpensesComponent implements OnInit {
  private expenseSvc = inject(ExpenseService);
  private projectSvc = inject(ProjectService);
  auth = inject(AuthService);
  private toast = inject(ToastService);
  private confirm = inject(ConfirmService);
  private fb = inject(FormBuilder);

  // ── State Signals ───────────────────────────────────
  expenses = signal<ExpenseResponseDto[]>([]);
  categoryBreakdown = signal<ExpenseCategorySummaryDto[]>([]);
  totalCount = signal(0);
  projects = signal<ProjectResponseDto[]>([]);
  loading = signal(true);
  error = signal("");

  // Total amount computed from current items
  totalExpensesSum = computed(() => {
    return this.expenses().reduce((sum, e) => sum + (e.amount || 0), 0);
  });

  // Filters
  selectedProjectId = signal<number | null>(null);
  selectedCategory = signal<string>("");
  searchTerm = signal<string>("");

  categories = [
    "LABOUR",
    "MATERIAL",
    "EQUIPMENT",
    "TRANSPORT",
    "FUEL",
    "CONTRACTOR_PAYMENT",
    "MAINTENANCE",
    "FOOD",
    "MISCELLANEOUS",
  ];

  paymentMethodOptions: CustomSelectOption[] = [
    { value: "CASH", label: "CASH", icon: "payments" },
    { value: "UPI", label: "UPI / Electronic Pay", icon: "qr_code_2" },
    { value: "BANK_TRANSFER", label: "Bank Transfer / Wire", icon: "account_balance" },
    { value: "CHEQUE", label: "Cheque", icon: "description" },
    { value: "CREDIT", label: "Vendor Credit / Account", icon: "credit_card" },
  ];

  // Modals
  createModalOpen = signal(false);
  editModalOpen = signal(false);
  actionLoading = signal(false);
  selectedExpense = signal<ExpenseResponseDto | null>(null);

  // Forms
  createForm = this.fb.group({
    projectId: [null as number | null, [Validators.required]],
    category: ["MATERIAL", [Validators.required]],
    amount: [0, [Validators.required, Validators.min(1)]],
    expenseDate: [toIsoDateString(), [Validators.required]],
    paymentMethod: ["CASH", [Validators.required]],
    description: [""],
    receiptUrl: [""],
  });

  editForm = this.fb.group({
    category: ["MATERIAL", [Validators.required]],
    amount: [0, [Validators.required, Validators.min(1)]],
    expenseDate: ["", [Validators.required]],
    paymentMethod: ["CASH", [Validators.required]],
    description: [""],
    receiptUrl: [""],
  });

  ngOnInit() {
    this.loadProjects();
    this.loadExpenses();
    this.loadBreakdown();
  }

  loadProjects() {
    this.projectSvc.getAll({ pageSize: 100 }).subscribe({
      next: (res) => this.projects.set(res.data || []),
    });
  }

  loadExpenses() {
    this.loading.set(true);
    this.error.set("");

    this.expenseSvc
      .getAll({
        projectId: this.selectedProjectId() || undefined,
        category: this.selectedCategory() || undefined,
        search: this.searchTerm() || undefined,
        pageSize: 100,
      })
      .subscribe({
        next: (res) => {
          this.expenses.set(res.data || []);
          this.totalCount.set(res.totalCount || 0);
          this.loading.set(false);
        },
        error: (err) => {
          this.error.set(err?.error?.message || "Failed to load expenses.");
          this.loading.set(false);
        },
      });
  }

  loadBreakdown() {
    this.expenseSvc.getCategorySummary(this.selectedProjectId() || undefined).subscribe({
      next: (summary) => this.categoryBreakdown.set(summary || []),
    });
  }

  onProjectFilter(val: string) {
    this.selectedProjectId.set(val ? Number(val) : null);
    this.loadExpenses();
    this.loadBreakdown();
  }

  onCategoryFilter(cat: string) {
    this.selectedCategory.set(cat);
    this.loadExpenses();
  }

  private searchTimer?: any;

  onSearch(term: string) {
    this.searchTerm.set(term);
    clearTimeout(this.searchTimer);
    if (!term) {
      this.loadExpenses();
      return;
    }
    this.searchTimer = setTimeout(() => {
      this.loadExpenses();
    }, 280);
  }

  openCreateModal() {
    const defaultProjId = this.selectedProjectId() || (this.projects().length > 0 ? this.projects()[0].id : null);
    this.createForm.reset({
      projectId: defaultProjId,
      category: "MATERIAL",
      paymentMethod: "CASH",
      expenseDate: toIsoDateString(),
      amount: 1000,
      description: "",
      receiptUrl: "",
    });
    this.createModalOpen.set(true);
  }

  submitCreate() {
    if (this.createForm.invalid) return;
    this.actionLoading.set(true);

    const v = this.createForm.value;
    const dto: CreateExpenseDto = {
      projectId: Number(v.projectId),
      category: v.category!,
      amount: Number(v.amount),
      date: v.expenseDate!,
      paymentMethod: v.paymentMethod || undefined,
      description: v.description || undefined,
    };

    this.expenseSvc.create(dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.createModalOpen.set(false);
        this.toast.success("Expense recorded successfully.");
        this.loadExpenses();
        this.loadBreakdown();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to add expense.");
      },
    });
  }

  openEditModal(e: ExpenseResponseDto) {
    this.selectedExpense.set(e);
    this.editForm.patchValue({
      category: e.category,
      amount: e.amount,
      expenseDate: (e.date || '').split("T")[0],
      paymentMethod: e.paymentMethod || "CASH",
      description: e.description || "",
      receiptUrl: e.receiptUrl || "",
    });
    this.editModalOpen.set(true);
  }

  submitEdit() {
    if (this.editForm.invalid || !this.selectedExpense()) return;
    this.actionLoading.set(true);

    const exp = this.selectedExpense()!;
    const v = this.editForm.value;
    const dto: UpdateExpenseDto = {
      category: v.category!,
      amount: Number(v.amount),
      date: v.expenseDate!,
      paymentMethod: v.paymentMethod || undefined,
      description: v.description || undefined,
      approvalStatus: exp.approvalStatus || "APPROVED",
    };

    this.expenseSvc.update(exp.id, dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.editModalOpen.set(false);
        this.toast.success("Expense updated successfully.");
        this.loadExpenses();
        this.loadBreakdown();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to update expense.");
      },
    });
  }

  async deleteExpense(e: ExpenseResponseDto) {
    const confirmed = await this.confirm.open({
      title: "Delete Expense Record",
      message: `Delete expense of ₹${e.amount} (${e.category})?`,
      confirmLabel: "Delete Expense",
      danger: true,
    });

    if (confirmed) {
      this.expenseSvc.delete(e.id).subscribe({
        next: () => {
          this.toast.success("Expense deleted.");
          this.loadExpenses();
          this.loadBreakdown();
        },
        error: (err) => {
          this.toast.error(err?.error?.message || "Failed to delete expense.");
        },
      });
    }
  }
}
