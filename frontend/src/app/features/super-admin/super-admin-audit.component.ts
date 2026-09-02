// src/app/features/super-admin/super-admin-audit.component.ts
import { Component, ChangeDetectionStrategy } from "@angular/core";
import { CommonModule } from "@angular/common";
import { AuditComponent } from "../audit/audit.component";

@Component({
  selector: "ss-super-admin-audit",
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, AuditComponent],
  template: `
    <div class="super-admin-audit-wrapper">
      <ss-audit></ss-audit>
    </div>
  `,
  styles: [`
    .super-admin-audit-wrapper {
      display: flex;
      flex-direction: column;
      width: 100%;
    }
  `]
})
export class SuperAdminAuditComponent {}
