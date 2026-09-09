import { Component, OnInit, inject } from "@angular/core";
import { RouterOutlet } from "@angular/router";
import { SplashService } from "./core/services/splash.service";
import { ToastComponent } from "./shared/components/toast/toast.component";

@Component({
  selector: "ss-root",
  standalone: true,
  imports: [RouterOutlet, ToastComponent],
  template: `
    <router-outlet />
    <ss-toast />
  `,
})
export class AppComponent implements OnInit {
  private splash = inject(SplashService);

  ngOnInit(): void {
    // Smoothly dismiss the initial splash screen once Angular app initializes
    this.splash.dismissInitialSplash(250);
  }
}
