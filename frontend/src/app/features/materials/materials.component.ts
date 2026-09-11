// src/app/features/materials/materials.component.ts
import {
  Component,
  OnInit,
  inject,
  signal,
  computed,
  ChangeDetectionStrategy,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { ReactiveFormsModule, FormBuilder, Validators, FormsModule } from "@angular/forms";
import { MaterialService, ProjectService } from "../../core/services/api.services";
import { AuthService } from "../../core/services/auth.service";
import { ToastService } from "../../shared/components/ui.components";
import { ConfirmService } from "../../shared/components/confirm-modal.component";
import {
  MaterialResponseDto,
  StockMovementResponseDto,
  CreateMaterialDto,
  UpdateMaterialDto,
  StockMovementDto,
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

@Component({
  selector: "ss-materials",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    FormsModule,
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
  auth = inject(AuthService);
  private toast = inject(ToastService);
  private confirm = inject(ConfirmService);
  private fb = inject(FormBuilder);

  // ── State Signals ───────────────────────────────────
  activeTab = signal<"stock" | "movements">("stock");
  materials = signal<MaterialResponseDto[]>([]);
  movements = signal<StockMovementResponseDto[]>([]);
  projects = signal<ProjectResponseDto[]>([]);
  totalCount = signal(0);
  loading = signal(true);
  error = signal("");

  // Filters
  selectedCategory = signal<string>("");
  searchTerm = signal<string>("");

  hasActiveFilters = computed(() => !!this.searchTerm() || !!this.selectedCategory());

  resetFilters() {
    this.searchTerm.set("");
    this.selectedCategory.set("");
    this.loadMaterials();
  }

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

  // Computed KPIs
  totalValuation = computed(() => {
    return this.materials().reduce(
      (sum, m) => sum + (m.availableQty || 0) * (m.unitPrice || 0),
      0
    );
  });

  lowStockCount = computed(() => {
    return this.materials().filter((m) => m.isLowStock || (m.availableQty <= m.minStockLevel)).length;
  });

  // Modals
  createModalOpen = signal(false);
  editModalOpen = signal(false);
  movementModalOpen = signal(false);
  actionLoading = signal(false);
  generatingCode = signal(false);
  selectedMaterial = signal<MaterialResponseDto | null>(null);

  // Forms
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
    materialId: [0, [Validators.required]],
    projectId: [null as number | null],
    movementType: ["IN", [Validators.required]],
    quantity: [10, [Validators.required, Validators.min(1)]],
    notes: [""],
  });

  ngOnInit() {
    this.loadProjects();
    this.loadMaterials();
    this.loadMovements();
  }

  loadProjects() {
    this.projectSvc.getAll({ pageSize: 100 }).subscribe({
      next: (res) => this.projects.set(res.data || []),
    });
  }

  loadMaterials() {
    this.loading.set(true);
    this.error.set("");

    this.matSvc
      .getAll({
        category: this.selectedCategory() || undefined,
        search: this.searchTerm() || undefined,
        pageSize: 100,
      })
      .subscribe({
        next: (res) => {
          this.materials.set(res.data || []);
          this.totalCount.set(res.totalCount || 0);
          this.loading.set(false);
        },
        error: (err) => {
          this.error.set(err?.error?.message || "Failed to load materials.");
          this.loading.set(false);
        },
      });
  }

  loadMovements() {
    this.matSvc.getMovements().subscribe({
      next: (list) => this.movements.set(list || []),
    });
  }

  onCategoryFilter(cat: string) {
    this.selectedCategory.set(cat);
    this.loadMaterials();
  }

  private searchTimer?: any;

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

  openCreateModal() {
    this.createForm.reset({
      category: "Cement",
      unit: "BAGS",
      availableQty: 100,
      minStockLevel: 20,
      unitPrice: 380,
    });
    this.loadNextMaterialCode();
    this.createModalOpen.set(true);
  }

  submitCreate() {
    if (this.createForm.invalid) return;
    this.actionLoading.set(true);

    const v = this.createForm.value;
    const dto: CreateMaterialDto = {
      name: v.name!,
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
        this.loadMaterials();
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
      category: m.category,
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
      name: v.name!,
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
        this.loadMaterials();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to update material.");
      },
    });
  }

  openMovementModal(m?: MaterialResponseDto) {
    this.movementForm.reset({
      materialId: m ? m.id : this.materials()[0]?.id || 0,
      movementType: "IN",
      quantity: 10,
    });
    this.movementModalOpen.set(true);
  }

  submitMovement() {
    if (this.movementForm.invalid) return;
    this.actionLoading.set(true);

    const v = this.movementForm.value;
    const dto: StockMovementDto = {
      materialId: Number(v.materialId),
      movementType: (v.movementType as 'IN' | 'OUT') || "IN",
      quantity: Number(v.quantity),
      projectId: v.projectId ? Number(v.projectId) : undefined,
      notes: v.notes || undefined,
    };

    this.matSvc.recordMovement(dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.movementModalOpen.set(false);
        this.toast.success(`Stock movement (${dto.movementType}) recorded.`);
        this.loadMaterials();
        this.loadMovements();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.toast.error(err?.error?.message || "Failed to record movement.");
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
          this.loadMaterials();
        },
        error: (err) => {
          this.toast.error(err?.error?.message || "Failed to delete material.");
        },
      });
    }
  }
}
