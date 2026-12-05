// src/app/features/materials/materials.component.ts
import {
  Component,
  OnInit,
  DestroyRef,
  inject,
  signal,
  computed,
  ChangeDetectionStrategy,
} from "@angular/core";
import { takeUntilDestroyed } from "@angular/core/rxjs-interop";
import { CommonModule } from "@angular/common";
import { ActivatedRoute } from "@angular/router";
import { ReactiveFormsModule, FormBuilder, Validators, FormsModule } from "@angular/forms";
import { MaterialService, ProjectService } from "../../core/services/api.services";
import { AuthService } from "../../core/services/auth.service";
import { ToastService } from "../../shared/components/ui.components";
import { ConfirmService } from "../../shared/components/confirm-modal.component";
import {
  MaterialResponseDto,
  StockMovementResponseDto,
  MaterialRequestResponseDto,
  CreateMaterialDto,
  UpdateMaterialDto,
  StockMovementDto,
  CreateMaterialRequestDto,
  UpdateMaterialRequestDto,
  ReviewMaterialRequestDto,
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
import { InrFormatPipe, SsDatePipe } from "../../shared/pipes/format.pipe";

type MaterialsTab = "stock" | "requests" | "movements";

@Component({
  selector: "ss-materials",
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
    InrFormatPipe,
    SsDatePipe,
  ],
  templateUrl: "./materials.component.html",
  styleUrl: "./materials.component.scss",
})
export class MaterialsComponent implements OnInit {
  private matSvc = inject(MaterialService);
  private projectSvc = inject(ProjectService);
  private route = inject(ActivatedRoute);
  private destroyRef = inject(DestroyRef);
  auth = inject(AuthService);
  private toast = inject(ToastService);
  private confirm = inject(ConfirmService);
  private fb = inject(FormBuilder);

  // ── State Signals ───────────────────────────────────
  activeTab = signal<MaterialsTab>("stock");
  materials = signal<MaterialResponseDto[]>([]);
  allMaterials = signal<MaterialResponseDto[]>([]);
  movements = signal<StockMovementResponseDto[]>([]);
  requests = signal<MaterialRequestResponseDto[]>([]);
  projects = signal<ProjectResponseDto[]>([]);

  totalCount = signal(0);
  requestsTotalCount = signal(0);
  loading = signal(true);
  requestsLoading = signal(false);
  movementsLoading = signal(false);
  error = signal("");
  requestsError = signal("");

  // ── Stock Filters ───────────────────────────────────
  selectedCategory = signal<string>("");
  lowStockOnly = signal<boolean>(false);
  searchTerm = signal<string>("");

  // ── Request Filters ─────────────────────────────────
  selectedRequestStatus = signal<string>("");
  selectedRequestProjectId = signal<number | null>(null);
  requestSearchTerm = signal<string>("");

  // ── Movement Filters ────────────────────────────────
  selectedMovementType = signal<string>("");
  movementSearchTerm = signal<string>("");

  hasActiveStockFilters = computed(
    () => !!this.searchTerm() || !!this.selectedCategory() || this.lowStockOnly()
  );

  hasActiveRequestFilters = computed(
    () =>
      !!this.requestSearchTerm() ||
      !!this.selectedRequestStatus() ||
      this.selectedRequestProjectId() !== null
  );

  filteredMovements = computed(() => {
    const type = this.selectedMovementType();
    const q = this.movementSearchTerm().trim().toLowerCase();
    return this.movements().filter((mv) => {
      if (type && mv.movementType !== type) return false;
      if (q) {
        const hay = `${mv.materialName || ""} ${mv.projectName || ""} ${mv.movedByName || ""} ${mv.notes || ""}`.toLowerCase();
        if (!hay.includes(q)) return false;
      }
      return true;
    });
  });

  // ── Computed KPIs ───────────────────────────────────
  totalValuation = computed(() =>
    this.materials().reduce(
      (sum, m) => sum + (m.availableQty || 0) * (m.unitPrice || 0),
      0
    )
  );

  lowStockCount = computed(
    () =>
      this.allMaterials().filter(
        (m) => m.isLowStock || (m.minStockLevel > 0 && m.availableQty <= m.minStockLevel)
      ).length
  );

  pendingRequestsCount = computed(
    () => this.requests().filter((r) => r.status === "PENDING").length
  );

  categories = [
    "Cement",
    "Steel & Rebar",
    "Bricks & Blocks",
    "Aggregates & Sand",
    "Pipes & Plumbing",
    "Electricals",
    "Paint & Finishes",
    "Timber & Wood",
    "Hardware & Tools",
    "Other",
  ];

  unitOptions: CustomSelectOption[] = [
    { value: "BAGS", label: "Bags" },
    { value: "TONNE", label: "Tonne (MT)" },
    { value: "KG", label: "Kilogram (KG)" },
    { value: "SQFT", label: "Square Feet (Sqft)" },
    { value: "CUM", label: "Cubic Meter (Cum)" },
    { value: "LITRE", label: "Litre" },
    { value: "PIECES", label: "Pieces / Nos" },
  ];

  movementTypeOptions: CustomSelectOption[] = [
    { value: "IN", label: "STOCK IN (Received from Supplier)", icon: "add_box" },
    { value: "OUT", label: "STOCK OUT (Issued to Site / Used)", icon: "outbox" },
  ];

  reviewStatusOptions: CustomSelectOption[] = [
    { value: "APPROVED", label: "APPROVE (Approved for purchase/issuance)", badge: "APPROVED", badgeStatus: "APPROVED" },
    { value: "ISSUED", label: "ISSUE NOW (Dispatched to site)", badge: "ISSUED", badgeStatus: "ISSUED" },
    { value: "PARTIALLY_ISSUED", label: "PARTIALLY ISSUE", badge: "PARTIALLY_ISSUED", badgeStatus: "PARTIALLY_ISSUED" },
    { value: "REJECTED", label: "REJECT (Decline request)", badge: "REJECTED", badgeStatus: "REJECTED" },
  ];

  // ── Modals & Selection ──────────────────────────────
  createModalOpen = signal(false);
  editModalOpen = signal(false);
  movementModalOpen = signal(false);
  requestModalOpen = signal(false);
  reviewModalOpen = signal(false);

  actionLoading = signal(false);
  generatingCode = signal(false);
  selectedMaterial = signal<MaterialResponseDto | null>(null);
  editingRequest = signal<MaterialRequestResponseDto | null>(null);
  selectedRequest = signal<MaterialRequestResponseDto | null>(null);

  // ── Forms ───────────────────────────────────────────
  createForm = this.fb.group({
    name: ["", [Validators.required, Validators.maxLength(200)]],
    materialCode: [""],
    category: ["Cement", [Validators.required]],
    unit: ["BAGS", [Validators.required]],
    availableQty: [100, [Validators.required, Validators.min(0)]],
    minStockLevel: [20, [Validators.required, Validators.min(0)]],
    unitPrice: [380, [Validators.required, Validators.min(0)]],
    supplier: [""],
    storageLocation: [""],
  });

  editForm = this.fb.group({
    name: ["", [Validators.required, Validators.maxLength(200)]],
    materialCode: [""],
    category: ["Cement", [Validators.required]],
    unit: ["BAGS", [Validators.required]],
    minStockLevel: [20, [Validators.required, Validators.min(0)]],
    unitPrice: [380, [Validators.required, Validators.min(0)]],
    supplier: [""],
    storageLocation: [""],
  });

  movementForm = this.fb.group({
    materialId: [0, [Validators.required, Validators.min(1)]],
    projectId: [null as number | null],
    movementType: ["IN", [Validators.required]],
    quantity: [10, [Validators.required, Validators.min(0.01)]],
    notes: [""],
  });

  requestForm = this.fb.group({
    projectId: [null as number | null, [Validators.required]],
    materialId: [null as number | null, [Validators.required]],
    requestedQty: [10, [Validators.required, Validators.min(0.01)]],
    reason: ["", [Validators.required, Validators.maxLength(500)]],
  });

  reviewForm = this.fb.group({
    status: ["APPROVED", [Validators.required]],
    issuedQty: [0, [Validators.min(0)]],
    reviewRemarks: [""],
  });

  private searchTimer?: ReturnType<typeof setTimeout>;
  private requestSearchTimer?: ReturnType<typeof setTimeout>;

  ngOnInit() {
    this.route.queryParams
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((params) => {
        const tab = params["tab"];
        if (tab === "stock" || tab === "requests" || tab === "movements") {
          this.activeTab.set(tab);
        }
      });

    this.loadProjects();
    this.loadMaterials(true);
    this.loadRequests();
    this.loadMovements();
  }

  setTab(tab: MaterialsTab) {
    this.activeTab.set(tab);
  }

  // ── Data Loaders ────────────────────────────────────
  loadProjects() {
    this.projectSvc.getAll({ pageSize: 100 }).subscribe({
      next: (res) => this.projects.set(res.data || []),
    });
  }

  loadMaterials(alsoUpdateReferenceList = false) {
    this.loading.set(true);
    this.error.set("");

    this.matSvc
      .getAll({
        category: this.selectedCategory() || undefined,
        lowStock: this.lowStockOnly() ? true : undefined,
        search: this.searchTerm().trim() || undefined,
        pageSize: 100,
      })
      .subscribe({
        next: (res) => {
          const data = res.data || [];
          this.materials.set(data);
          this.totalCount.set(res.totalCount || 0);
          if (alsoUpdateReferenceList || !this.hasActiveStockFilters()) {
            this.allMaterials.set(data);
          }
          this.loading.set(false);
        },
        error: (err) => {
          this.error.set(err?.error?.message || "Failed to load materials.");
          this.loading.set(false);
        },
      });
  }

  loadRequests() {
    this.requestsLoading.set(true);
    this.requestsError.set("");

    this.matSvc
      .getRequests({
        projectId: this.selectedRequestProjectId() || undefined,
        status: this.selectedRequestStatus() || undefined,
        search: this.requestSearchTerm().trim() || undefined,
        pageSize: 100,
      })
      .subscribe({
        next: (res) => {
          this.requests.set(res.data || []);
          this.requestsTotalCount.set(res.totalCount || 0);
          this.requestsLoading.set(false);
        },
        error: (err) => {
          this.requestsError.set(err?.error?.message || "Failed to load material requests.");
          this.requestsLoading.set(false);
        },
      });
  }

  loadMovements() {
    this.movementsLoading.set(true);
    this.matSvc.getMovements().subscribe({
      next: (list) => {
        this.movements.set(list || []);
        this.movementsLoading.set(false);
      },
      error: () => {
        this.movementsLoading.set(false);
      },
    });
  }

  // ── Filter Handlers ─────────────────────────────────
  onCategoryFilter(cat: string) {
    this.selectedCategory.set(cat);
    this.loadMaterials();
  }

  toggleLowStockFilter() {
    this.lowStockOnly.update((v) => !v);
    this.loadMaterials();
  }

  onSearch(term: string) {
    this.searchTerm.set(term);
    clearTimeout(this.searchTimer);
    if (!term) {
      this.loadMaterials();
      return;
    }
    this.searchTimer = setTimeout(() => {
      this.loadMaterials();
    }, 280);
  }

  resetStockFilters() {
    this.searchTerm.set("");
    this.selectedCategory.set("");
    this.lowStockOnly.set(false);
    this.loadMaterials();
  }

  onRequestStatusFilter(status: string) {
    this.selectedRequestStatus.set(status);
    this.loadRequests();
  }

  onRequestProjectFilter(val: number | string | null) {
    this.selectedRequestProjectId.set(val ? Number(val) : null);
    this.loadRequests();
  }

  onRequestSearch(term: string) {
    this.requestSearchTerm.set(term);
    clearTimeout(this.requestSearchTimer);
    if (!term) {
      this.loadRequests();
      return;
    }
    this.requestSearchTimer = setTimeout(() => {
      this.loadRequests();
    }, 280);
  }

  resetRequestFilters() {
    this.requestSearchTerm.set("");
    this.selectedRequestStatus.set("");
    this.selectedRequestProjectId.set(null);
    this.loadRequests();
  }

  // ── Material Code Helper ────────────────────────────
  generateRandomMaterialCode(): string {
    const year = new Date().getFullYear();
    const chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    let rand = "";
    for (let i = 0; i < 4; i++) {
      rand += chars.charAt(Math.floor(Math.random() * chars.length));
    }
    return `MAT-${year}-${rand}`;
  }

  loadNextMaterialCode() {
    this.generatingCode.set(true);
    this.matSvc.getNextCode().subscribe({
      next: (res: any) => {
        const finalCode =
          typeof res === "string" && res.trim()
            ? res.trim()
            : res && res.data
            ? res.data
            : this.generateRandomMaterialCode();

        this.createForm.controls.materialCode.setValue(finalCode);
        this.createForm.controls.materialCode.markAsDirty();
        this.generatingCode.set(false);
      },
      error: () => {
        const fallbackCode = this.generateRandomMaterialCode();
        this.createForm.controls.materialCode.setValue(fallbackCode);
        this.createForm.controls.materialCode.markAsDirty();
        this.generatingCode.set(false);
      },
    });
  }

  // ── Material CRUD ───────────────────────────────────
  openCreateModal() {
    this.createForm.reset({
      name: "",
      materialCode: "",
      category: "Cement",
      unit: "BAGS",
      availableQty: 100,
      minStockLevel: 20,
      unitPrice: 380,
      supplier: "",
      storageLocation: "",
    });
    this.loadNextMaterialCode();
    this.createModalOpen.set(true);
  }

  submitCreate() {
    if (this.createForm.invalid) return;
    this.actionLoading.set(true);

    const v = this.createForm.value;
    const dto: CreateMaterialDto = {
      name: v.name!.trim(),
      materialCode: v.materialCode || undefined,
      category: v.category!,
      unit: v.unit!,
      availableQty: Number(v.availableQty) || 0,
      minStockLevel: Number(v.minStockLevel) || 0,
      unitPrice: Number(v.unitPrice) || 0,
      supplier: v.supplier || undefined,
      storageLocation: v.storageLocation || undefined,
    };

    this.matSvc.create(dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.createModalOpen.set(false);
        this.toast.success("Material added to inventory.");
        this.loadMaterials(true);
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to add material.");
      },
    });
  }

  openEditModal(m: MaterialResponseDto) {
    this.selectedMaterial.set(m);
    this.editForm.patchValue({
      name: m.name,
      materialCode: m.materialCode || "",
      category: m.category || "Other",
      unit: m.unit,
      minStockLevel: m.minStockLevel,
      unitPrice: m.unitPrice,
      supplier: m.supplier || "",
      storageLocation: m.storageLocation || "",
    });
    this.editModalOpen.set(true);
  }

  submitEdit() {
    if (this.editForm.invalid || !this.selectedMaterial()) return;
    this.actionLoading.set(true);

    const m = this.selectedMaterial()!;
    const v = this.editForm.value;
    const dto: UpdateMaterialDto = {
      name: v.name!.trim(),
      materialCode: v.materialCode || undefined,
      category: v.category!,
      unit: v.unit!,
      availableQty: m.availableQty,
      minStockLevel: Number(v.minStockLevel) || 0,
      unitPrice: Number(v.unitPrice) || 0,
      supplier: v.supplier || undefined,
      storageLocation: v.storageLocation || undefined,
      isActive: m.isActive,
    };

    this.matSvc.update(m.id, dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.editModalOpen.set(false);
        this.toast.success("Material details updated.");
        this.loadMaterials(true);
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to update material.");
      },
    });
  }

  async deleteMaterial(m: MaterialResponseDto) {
    const confirmed = await this.confirm.open({
      title: "Delete Material Item",
      message: `Are you sure you want to remove "${m.name}" (${m.availableQty} ${m.unit} in stock) from inventory?`,
      confirmLabel: "Delete Material",
      danger: true,
    });

    if (confirmed) {
      this.matSvc.delete(m.id).subscribe({
        next: () => {
          this.toast.success("Material deleted.");
          this.loadMaterials(true);
        },
        error: (err) => {
          this.toast.error(err?.error?.message || "Failed to delete material.");
        },
      });
    }
  }

  // ── Stock Movements ─────────────────────────────────
  openMovementModal(m?: MaterialResponseDto) {
    const matList = this.allMaterials().length > 0 ? this.allMaterials() : this.materials();
    this.movementForm.reset({
      materialId: m ? m.id : matList[0]?.id || 0,
      projectId: null,
      movementType: "IN",
      quantity: 10,
      notes: "",
    });
    this.movementModalOpen.set(true);
  }

  submitMovement() {
    if (this.movementForm.invalid) return;
    this.actionLoading.set(true);

    const v = this.movementForm.value;
    const dto: StockMovementDto = {
      materialId: Number(v.materialId),
      movementType: (v.movementType as "IN" | "OUT") || "IN",
      quantity: Number(v.quantity),
      projectId: v.projectId ? Number(v.projectId) : undefined,
      notes: v.notes || undefined,
    };

    this.matSvc.recordMovement(dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.movementModalOpen.set(false);
        this.toast.success(`Stock movement (${dto.movementType}) recorded.`);
        this.loadMaterials(true);
        this.loadMovements();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to record movement.");
      },
    });
  }

  // ── Material Requests CRUD & Review ─────────────────
  openCreateRequestModal(preselectedMaterial?: MaterialResponseDto) {
    this.editingRequest.set(null);
    const matList = this.allMaterials().length > 0 ? this.allMaterials() : this.materials();
    const defaultProjId =
      this.selectedRequestProjectId() ||
      (this.projects().length > 0 ? this.projects()[0].id : null);
    const defaultMatId =
      preselectedMaterial?.id ?? (matList.length > 0 ? matList[0].id : null);

    this.requestForm.reset({
      projectId: defaultProjId,
      materialId: defaultMatId,
      requestedQty: 10,
      reason: "",
    });
    this.requestModalOpen.set(true);
  }

  openEditRequestModal(r: MaterialRequestResponseDto) {
    this.editingRequest.set(r);
    this.requestForm.reset({
      projectId: r.projectId,
      materialId: r.materialId,
      requestedQty: r.requestedQty,
      reason: r.reason || "",
    });
    this.requestModalOpen.set(true);
  }

  submitRequestForm() {
    if (this.requestForm.invalid) return;
    this.actionLoading.set(true);

    const v = this.requestForm.value;
    const editing = this.editingRequest();

    if (editing) {
      const dto: UpdateMaterialRequestDto = {
        projectId: Number(v.projectId),
        materialId: Number(v.materialId),
        requestedQty: Number(v.requestedQty),
        reason: v.reason?.trim() || undefined,
      };
      this.matSvc.updateRequest(editing.id, dto).subscribe({
        next: () => {
          this.actionLoading.set(false);
          this.requestModalOpen.set(false);
          this.toast.success("Material request updated.");
          this.loadRequests();
        },
        error: (err) => {
          this.actionLoading.set(false);
          this.toast.error(err?.error?.message || "Failed to update request.");
        },
      });
    } else {
      const dto: CreateMaterialRequestDto = {
        projectId: Number(v.projectId),
        materialId: Number(v.materialId),
        requestedQty: Number(v.requestedQty),
        reason: v.reason?.trim() || undefined,
      };
      this.matSvc.createRequest(dto).subscribe({
        next: () => {
          this.actionLoading.set(false);
          this.requestModalOpen.set(false);
          this.toast.success("Material request submitted for review.");
          this.activeTab.set("requests");
          this.loadRequests();
        },
        error: (err) => {
          this.actionLoading.set(false);
          this.toast.error(err?.error?.message || "Failed to submit request.");
        },
      });
    }
  }

  canEditOrDeleteRequest(r: MaterialRequestResponseDto): boolean {
    if (this.auth.isManagerOrAbove()) {
      return r.status === "PENDING";
    }
    return r.status === "PENDING" && r.requestedBy === this.auth.userId();
  }

  async deleteRequest(r: MaterialRequestResponseDto) {
    const confirmed = await this.confirm.open({
      title: "Delete Material Request",
      message: `Delete requisition #${r.id} for ${r.requestedQty} ${r.unit || "units"} of "${r.materialName}"?`,
      confirmLabel: "Delete Request",
      danger: true,
    });

    if (confirmed) {
      this.matSvc.deleteRequest(r.id).subscribe({
        next: () => {
          this.toast.success("Material request deleted.");
          this.loadRequests();
        },
        error: (err) => {
          this.toast.error(err?.error?.message || "Failed to delete request.");
        },
      });
    }
  }

  openReviewModal(r: MaterialRequestResponseDto) {
    this.selectedRequest.set(r);
    this.reviewForm.patchValue({
      status: r.status === "APPROVED" ? "ISSUED" : "APPROVED",
      issuedQty: r.requestedQty,
      reviewRemarks: r.reviewRemarks || "",
    });
    this.reviewModalOpen.set(true);
  }

  getAvailableStockForRequest(r: MaterialRequestResponseDto | null): number | null {
    if (!r) return null;
    const mat = this.allMaterials().find((m) => m.id === r.materialId);
    return mat ? mat.availableQty : null;
  }

  submitReview() {
    if (this.reviewForm.invalid || !this.selectedRequest()) return;
    this.actionLoading.set(true);

    const r = this.selectedRequest()!;
    const v = this.reviewForm.value;
    const status = (v.status as "APPROVED" | "REJECTED" | "ISSUED" | "PARTIALLY_ISSUED") || "APPROVED";
    const dto: ReviewMaterialRequestDto = {
      status,
      issuedQty:
        status === "ISSUED" || status === "PARTIALLY_ISSUED"
          ? Number(v.issuedQty)
          : undefined,
      reviewRemarks: v.reviewRemarks || undefined,
    };

    this.matSvc.reviewRequest(r.id, dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.reviewModalOpen.set(false);
        this.toast.success(`Request ${status.toLowerCase().replace("_", " ")} successfully.`);
        this.loadRequests();
        this.loadMaterials(true);
        this.loadMovements();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to review request.");
      },
    });
  }
}
