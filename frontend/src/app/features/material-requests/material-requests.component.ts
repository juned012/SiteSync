// src/app/features/material-requests/material-requests.component.ts
import {
  Component,
  OnInit,
  inject,
  signal,
  ChangeDetectionStrategy,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { ReactiveFormsModule, FormsModule, FormBuilder, Validators } from "@angular/forms";
import { MaterialService, ProjectService } from "../../core/services/api.services";
import { AuthService } from "../../core/services/auth.service";
import { ToastService } from "../../shared/components/ui.components";
import {
  MaterialRequestResponseDto,
  CreateMaterialRequestDto,
  ReviewMaterialRequestDto,
  MaterialResponseDto,
  ProjectResponseDto,
} from "../../core/models/domain.models";
import {
  BadgeComponent,
  ModalComponent,
  EmptyStateComponent,
  SkeletonComponent,
  CustomSelectComponent,
  CustomSelectOption,
} from "../../shared/components/ui.components";
import { SsDatePipe } from "../../shared/pipes/format.pipe";

@Component({
  selector: "ss-material-requests",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    FormsModule,
    BadgeComponent,
    ModalComponent,
    EmptyStateComponent,
    SkeletonComponent,
    CustomSelectComponent,
    SsDatePipe,
  ],
  templateUrl: "./material-requests.component.html",
  styleUrl: "./material-requests.component.scss",
})
export class MaterialRequestsComponent implements OnInit {
  private matSvc = inject(MaterialService);
  private projectSvc = inject(ProjectService);
  auth = inject(AuthService);
  private toast = inject(ToastService);
  private fb = inject(FormBuilder);

  // ── State Signals ───────────────────────────────────
  requests = signal<MaterialRequestResponseDto[]>([]);
  totalCount = signal(0);
  projects = signal<ProjectResponseDto[]>([]);
  materials = signal<MaterialResponseDto[]>([]);
  loading = signal(true);
  error = signal("");

  // Filters
  selectedStatus = signal<string>("");
  selectedProjectId = signal<number | null>(null);

  // Modals
  createModalOpen = signal(false);
  reviewModalOpen = signal(false);
  actionLoading = signal(false);
  selectedRequest = signal<MaterialRequestResponseDto | null>(null);

  reviewStatusOptions: CustomSelectOption[] = [
    { value: "APPROVED", label: "APPROVE (Approved for purchase/issuance)", badge: "APPROVED", badgeStatus: "APPROVED" },
    { value: "ISSUED", label: "ISSUE NOW (Dispatched to site)", badge: "ISSUED", badgeStatus: "ISSUED" },
    { value: "PARTIALLY_ISSUED", label: "PARTIALLY ISSUE", badge: "PARTIALLY_ISSUED", badgeStatus: "PARTIALLY_ISSUED" },
    { value: "REJECTED", label: "REJECT (Decline request)", badge: "REJECTED", badgeStatus: "REJECTED" },
  ];

  // Forms
  createForm = this.fb.group({
    projectId: [null as number | null, [Validators.required]],
    materialId: [null as number | null, [Validators.required]],
    quantity: [1, [Validators.required, Validators.min(0.01)]],
    reason: ["", [Validators.required, Validators.maxLength(500)]],
  });

  reviewForm = this.fb.group({
    status: ["APPROVED", [Validators.required]],
    issuedQuantity: [0],
    reviewRemarks: [""],
  });

  ngOnInit() {
    this.loadProjects();
    this.loadMaterials();
    this.loadRequests();
  }

  loadProjects() {
    this.projectSvc.getAll({ pageSize: 100 }).subscribe({
      next: (res) => this.projects.set(res.data || []),
    });
  }

  loadMaterials() {
    this.matSvc.getAll({ pageSize: 100 }).subscribe({
      next: (res) => this.materials.set(res.data || []),
    });
  }

  loadRequests() {
    this.loading.set(true);
    this.error.set("");

    this.matSvc
      .getRequests({
        projectId: this.selectedProjectId() || undefined,
        status: this.selectedStatus() || undefined,
        pageSize: 50,
      })
      .subscribe({
        next: (res) => {
          this.requests.set(res.data || []);
          this.totalCount.set(res.totalCount || 0);
          this.loading.set(false);
        },
        error: (err) => {
          this.error.set(err?.error?.message || "Failed to load material requests.");
          this.loading.set(false);
        },
      });
  }

  onStatusFilter(status: string) {
    this.selectedStatus.set(status);
    this.loadRequests();
  }

  onProjectFilter(val: string) {
    this.selectedProjectId.set(val ? Number(val) : null);
    this.loadRequests();
  }

  openCreateModal() {
    const defaultProjId = this.selectedProjectId() || (this.projects().length > 0 ? this.projects()[0].id : null);
    const defaultMatId = this.materials().length > 0 ? this.materials()[0].id : null;
    this.createForm.reset({
      projectId: defaultProjId,
      materialId: defaultMatId,
      quantity: 10,
      reason: "",
    });
    this.createModalOpen.set(true);
  }

  submitCreate() {
    if (this.createForm.invalid) return;
    this.actionLoading.set(true);

    const v = this.createForm.value;
    const dto: CreateMaterialRequestDto = {
      projectId: Number(v.projectId),
      materialId: Number(v.materialId),
      requestedQty: Number(v.quantity),
      reason: v.reason || undefined,
    };

    this.matSvc.createRequest(dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.createModalOpen.set(false);
        this.toast.success("Material request submitted for review.");
        this.loadRequests();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to submit request.");
      },
    });
  }

  openReviewModal(r: MaterialRequestResponseDto) {
    this.selectedRequest.set(r);
    this.reviewForm.patchValue({
      status: "APPROVED",
      issuedQuantity: r.requestedQty,
      reviewRemarks: "",
    });
    this.reviewModalOpen.set(true);
  }

  submitReview() {
    if (this.reviewForm.invalid || !this.selectedRequest()) return;
    this.actionLoading.set(true);

    const r = this.selectedRequest()!;
    const v = this.reviewForm.value;
    const dto: ReviewMaterialRequestDto = {
      status: (v.status as 'APPROVED' | 'REJECTED' | 'ISSUED' | 'PARTIALLY_ISSUED') || 'APPROVED',
      issuedQty: v.status === "ISSUED" || v.status === "PARTIALLY_ISSUED" ? Number(v.issuedQuantity) : undefined,
      reviewRemarks: v.reviewRemarks || undefined,
    };

    this.matSvc.reviewRequest(r.id, dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.reviewModalOpen.set(false);
        this.toast.success(`Request ${v.status} successfully.`);
        this.loadRequests();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to review request.");
      },
    });
  }
}
