// src/app/features/documents/documents.component.ts
import {
  Component,
  OnInit,
  inject,
  signal,
  ChangeDetectionStrategy,
} from "@angular/core";
import { CommonModule } from "@angular/common";
import { ReactiveFormsModule, FormBuilder, Validators } from "@angular/forms";
import { DocumentService, ProjectService } from "../../core/services/api.services";
import { AuthService } from "../../core/services/auth.service";
import { ToastService } from "../../shared/components/ui.components";
import { ConfirmService } from "../../shared/components/confirm-modal.component";
import {
  DocumentResponseDto,
  ProjectResponseDto,
} from "../../core/models/domain.models";
import {
  BadgeComponent,
  ModalComponent,
  EmptyStateComponent,
  SkeletonComponent,
  CustomSelectComponent,
} from "../../shared/components/ui.components";
import { FormsModule } from "@angular/forms";
import { SsDatePipe, FileSizePipe, SafeUrlPipe } from "../../shared/pipes/format.pipe";
import { BRAND_CONFIG } from "../../core/constants/brand.constants";

@Component({
  selector: "ss-documents",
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
    FileSizePipe,
    SafeUrlPipe,
  ],
  templateUrl: "./documents.component.html",
  styleUrl: "./documents.component.scss",
})
export class DocumentsComponent implements OnInit {
  readonly brand = BRAND_CONFIG;
  private docSvc = inject(DocumentService);
  private projectSvc = inject(ProjectService);
  auth = inject(AuthService);
  private toast = inject(ToastService);
  private confirm = inject(ConfirmService);
  private fb = inject(FormBuilder);

  // ── State Signals ───────────────────────────────────
  documents = signal<DocumentResponseDto[]>([]);
  totalCount = signal(0);
  projects = signal<ProjectResponseDto[]>([]);
  loading = signal(true);
  error = signal("");

  // Filters
  selectedCategory = signal<string>("");
  selectedProjectId = signal<number | null>(null);
  searchTerm = signal<string>("");

  categories = [
    "DRAWING",
    "CONTRACT",
    "BILL",
    "INVOICE",
    "RECEIPT",
    "PHOTO",
    "REPORT",
    "OTHER",
  ];

  // Upload Modal State
  uploadModalOpen = signal(false);
  actionLoading = signal(false);
  selectedFile = signal<File | null>(null);
  isDragOver = signal(false);

  // Preview Modal State
  previewModalOpen = signal(false);
  previewDoc = signal<DocumentResponseDto | null>(null);

  uploadForm = this.fb.group({
    projectId: [null as number | null, [Validators.required]],
    category: ["DRAWING", [Validators.required]],
  });

  ngOnInit() {
    this.loadProjects();
    this.loadDocuments();
  }

  loadProjects() {
    this.projectSvc.getAll({ pageSize: 100 }).subscribe({
      next: (res) => this.projects.set(res.data || []),
    });
  }

  loadDocuments() {
    this.loading.set(true);
    this.error.set("");

    this.docSvc
      .getAll({
        projectId: this.selectedProjectId() || undefined,
        category: this.selectedCategory() || undefined,
        search: this.searchTerm() || undefined,
        pageSize: 50,
      })
      .subscribe({
        next: (res) => {
          this.documents.set(res.data || []);
          this.totalCount.set(res.totalCount || 0);
          this.loading.set(false);
        },
        error: (err) => {
          this.error.set(err?.error?.message || "Failed to load documents.");
          this.loading.set(false);
        },
      });
  }

  onCategoryFilter(cat: string) {
    this.selectedCategory.set(cat);
    this.loadDocuments();
  }

  onProjectFilter(val: string) {
    this.selectedProjectId.set(val ? Number(val) : null);
    this.loadDocuments();
  }

  private searchTimer?: any;

  onSearch(term: string) {
    this.searchTerm.set(term);
    clearTimeout(this.searchTimer);
    if (!term) {
      this.loadDocuments();
      return;
    }
    this.searchTimer = setTimeout(() => {
      this.loadDocuments();
    }, 280);
  }

  // Blocked / dangerous file extensions
  private readonly blockedExtensions = [
    'exe', 'bat', 'cmd', 'sh', 'vbs', 'msi', 'dll', 'bin', 'scr', 'jar', 'com', 'pif', 'cpl', 'iso', 'app', 'apk'
  ];

  // Whitelisted formats for engineering, documents, drawings & blueprints
  private readonly supportedExtensions = [
    // Blueprints, CAD, BIM & 3D Drawings
    'dwg', 'dxf', 'cad', 'rvt', 'ifc', 'skp', 'step', 'stp', 'pln', 'iges', 'igs',
    // Images & Site Photos
    'jpg', 'jpeg', 'png', 'webp', 'gif', 'svg', 'bmp', 'tiff', 'tif', 'ico', 'heic', 'heif',
    // Documents, Contracts, Reports & Spreadsheets
    'pdf', 'doc', 'docx', 'xls', 'xlsx', 'ppt', 'pptx', 'txt', 'csv', 'rtf', 'odt', 'ods', 'odp',
    // Archives & Compressed Packages
    'zip', 'rar', '7z', 'tar', 'gz'
  ];

  validateAndSetFile(file: File): boolean {
    if (!file) return false;

    const parts = file.name.split('.');
    const ext = parts.length > 1 ? parts.pop()!.toLowerCase().trim() : '';

    if (!ext) {
      this.selectedFile.set(null);
      this.toast.error("File without an extension is not supported. Please upload a valid document or drawing.");
      return false;
    }

    if (this.blockedExtensions.includes(ext)) {
      this.selectedFile.set(null);
      this.toast.error(`File format ".${ext}" is not supported for security reasons.`);
      return false;
    }

    if (!this.supportedExtensions.includes(ext)) {
      this.selectedFile.set(null);
      this.toast.error(`File format ".${ext}" is not supported. Please select a valid blueprint, CAD, PDF, Image (JPG, PNG), Word, Excel, or ZIP archive.`);
      return false;
    }

    // 50 MB limit
    const maxBytes = 50 * 1024 * 1024;
    if (file.size > maxBytes) {
      this.selectedFile.set(null);
      const sizeMB = (file.size / (1024 * 1024)).toFixed(1);
      this.toast.error(`File size (${sizeMB} MB) exceeds maximum allowed limit of 50 MB.`);
      return false;
    }

    this.selectedFile.set(file);
    return true;
  }

  openUploadModal() {
    const defaultProjId = this.selectedProjectId() || (this.projects().length > 0 ? this.projects()[0].id : null);
    this.uploadForm.reset({
      projectId: defaultProjId,
      category: "DRAWING",
    });
    this.selectedFile.set(null);
    this.isDragOver.set(false);
    this.uploadModalOpen.set(true);
  }

  onFileSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    if (input.files && input.files[0]) {
      const valid = this.validateAndSetFile(input.files[0]);
      if (!valid) {
        input.value = '';
      }
    }
  }

  onDragOver(event: DragEvent) {
    event.preventDefault();
    event.stopPropagation();
    this.isDragOver.set(true);
  }

  onDragLeave(event: DragEvent) {
    event.preventDefault();
    event.stopPropagation();
    this.isDragOver.set(false);
  }

  onDrop(event: DragEvent) {
    event.preventDefault();
    event.stopPropagation();
    this.isDragOver.set(false);
    if (event.dataTransfer && event.dataTransfer.files.length > 0) {
      this.validateAndSetFile(event.dataTransfer.files[0]);
    }
  }

  submitUpload() {
    const file = this.selectedFile();
    if (!file) {
      this.toast.error("Please select a file to upload.");
      return;
    }

    if (!this.validateAndSetFile(file)) {
      return;
    }

    const v = this.uploadForm.value;
    const projId = v.projectId ? Number(v.projectId) : undefined;
    const category = v.category || "DRAWING";

    this.actionLoading.set(true);

    this.docSvc.upload(file, projId, category).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.uploadModalOpen.set(false);
        this.selectedFile.set(null);
        this.toast.success("Document uploaded successfully.");
        this.loadDocuments();
      },
      error: (err) => {
        this.actionLoading.set(false);
        const errorMsg = err?.error?.message || err?.error?.title || err?.message || "Failed to upload document.";
        this.toast.error(errorMsg);
      },
    });
  }

  openPreview(d: DocumentResponseDto, e?: Event) {
    if (e) e.stopPropagation();
    this.previewDoc.set(d);
    this.previewModalOpen.set(true);
  }

  closePreview() {
    this.previewModalOpen.set(false);
    this.previewDoc.set(null);
  }

  isImage(d: DocumentResponseDto | null | undefined): boolean {
    if (!d || !d.fileName) return false;
    const ext = d.fileName.split('.').pop()?.toLowerCase() || '';
    return ['jpg', 'jpeg', 'png', 'webp', 'gif', 'svg', 'bmp'].includes(ext) || (d.fileType || '').startsWith('image/');
  }

  isPdf(d: DocumentResponseDto | null | undefined): boolean {
    if (!d || !d.fileName) return false;
    const ext = d.fileName.split('.').pop()?.toLowerCase() || '';
    return ext === 'pdf' || (d.fileType || '').includes('pdf');
  }

  getPdfPreviewUrl(d: DocumentResponseDto | null | undefined): string {
    if (!d) return '';
    // Native stream proxy endpoint provides instant, reliable inline PDF rendering across all browsers
    return this.docSvc.getFileUrl(d.id);
  }

  getAssetViewUrl(d: DocumentResponseDto | null | undefined): string {
    if (!d) return '';
    if (this.isImage(d) && d.fileUrl && (d.fileUrl.startsWith('http://') || d.fileUrl.startsWith('https://'))) {
      return d.fileUrl;
    }
    return this.docSvc.getFileUrl(d.id);
  }

  getPdfThumbnailUrl(d: DocumentResponseDto): string | null {
    if (!d || !d.fileUrl || !this.isPdf(d)) return null;
    const url = d.fileUrl;
    if (url.includes('/image/upload/')) {
      return url.replace(/\.pdf$/i, '.jpg');
    }
    return null;
  }

  openInNewTab(d: DocumentResponseDto | null | undefined, e?: Event) {
    if (e) {
      e.stopPropagation();
      e.preventDefault();
    }
    if (!d || !d.id) return;
    // Open via native SiteSync Vault streaming endpoint
    const url = this.docSvc.getFileUrl(d.id);
    window.open(url, '_blank', 'noopener,noreferrer');
  }

  getCategoryIcon(cat: string): string {
    switch ((cat || '').toUpperCase()) {
      case 'DRAWING': return 'architecture';
      case 'CONTRACT': return 'contract';
      case 'BILL': return 'receipt_long';
      case 'INVOICE': return 'request_quote';
      case 'RECEIPT': return 'payments';
      case 'PHOTO': return 'photo_camera';
      case 'REPORT': return 'summarize';
      default: return 'description';
    }
  }

  getFileExt(name?: string): string {
    if (!name) return 'FILE';
    const parts = name.split('.');
    return parts.length > 1 ? parts.pop()!.toUpperCase() : 'FILE';
  }

  copyVaultLink(d: DocumentResponseDto | null | undefined, e?: Event) {
    if (e) e.stopPropagation();
    if (!d || !d.id) return;
    const shareUrl = this.docSvc.getFileUrl(d.id);
    navigator.clipboard.writeText(shareUrl).then(() => {
      this.toast.success("Document link copied to clipboard.");
    }).catch(() => {
      this.toast.error("Could not copy link to clipboard");
    });
  }

  downloadAsset(d: DocumentResponseDto, e?: Event) {
    if (e) {
      e.stopPropagation();
      e.preventDefault();
    }

    if (!d || !d.id) {
      this.toast.error("Document download is not available.");
      return;
    }

    this.toast.info(`Downloading "${d.fileName}"...`);

    // Stream download endpoint triggers native browser download for all file types
    const downloadUrl = this.docSvc.getDownloadUrl(d.id);
    const link = document.createElement("a");
    link.href = downloadUrl;
    link.download = d.fileName || "download";
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
  }

  async deleteDocument(d: DocumentResponseDto, e?: Event) {
    if (e) e.stopPropagation();
    const confirmed = await this.confirm.open({
      title: "Delete Document",
      message: `Delete "${d.fileName}"? This file will be removed from your project document vault.`,
      confirmLabel: "Delete Document",
      danger: true,
    });

    if (confirmed) {
      this.docSvc.delete(d.id).subscribe({
        next: () => {
          this.toast.success("Document deleted successfully.");
          this.loadDocuments();
        },
        error: (err) => {
          this.toast.error(err?.error?.message || "Failed to delete document.");
        },
      });
    }
  }
}
