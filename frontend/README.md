# SiteSync Angular Frontend

An enterprise construction and civil contractor management SaaS web application built with Angular 21 (standalone components, signals, lazy-loaded routes).

---

## 📁 Clean Folder Structure

```
frontend/
├── public/                       # Static public assets (copied directly to dist root)
│   ├── favicon.svg               # Site icon
│   └── robots.txt                # Search engine crawler instructions
├── src/
│   ├── index.html                # Single-page app HTML host
│   ├── main.ts                   # Angular standalone application bootstrapper
│   ├── styles.scss               # Global design tokens, themes, utilities & styles
│   ├── environments/             # Environment configurations
│   │   ├── environment.ts        # Development environment (localhost API)
│   │   └── environment.prod.ts   # Production environment
│   └── app/
│       ├── app.component.ts      # Root shell component
│       ├── app.config.ts         # Providers (router, httpClient, animations, interceptors)
│       ├── app.routes.ts         # Lazy-loaded feature routes
│       ├── core/                 # Singleton services, guards, interceptors, models
│       ├── data/                 # API services & data transfer models
│       ├── features/             # Lazy-loaded domain pages (Dashboard, Projects, etc.)
│       ├── layout/               # App layout shell (sidebar, navigation, header)
│       └── shared/               # Reusable UI components, modals, widgets & pipes
├── angular.json                  # Angular CLI workspace config (clean output: dist/sitesync)
├── package.json                  # Dependencies & npm scripts
├── proxy.conf.json               # Local API reverse-proxy configuration
├── tsconfig.json                 # Base TypeScript compiler options & clean path aliases
└── tsconfig.app.json             # App TypeScript configuration
```

---

## 🚀 Running Locally

### Prerequisites
- Node.js 20+
- npm 10+

### Start the Development Server
```bash
cd frontend
npm install
npm start
```
* **Local Web App**: [http://localhost:4200](http://localhost:4200)
* **API Proxy**: Automatically proxies `/api/*` calls to the local backend on `https://localhost:63234`.

### Build for Production
```bash
npm run build
```
Output directory: **`dist/sitesync`** (all bundle files and `index.html` are generated directly in `dist/sitesync`).

---

## 🌐 Deploying Anywhere

Because `angular.json` is configured with direct output (`dist/sitesync` instead of nested subfolders), deploying to any static hosting provider works out-of-the-box:

| Provider | Root Directory | Build Command | Publish / Output Directory |
| :--- | :--- | :--- | :--- |
| **Vercel** | `frontend` | `npm run build` | `dist/sitesync` |
| **Netlify** | `frontend` | `npm run build` | `dist/sitesync` |
| **Cloudflare Pages**| `frontend` | `npm run build` | `dist/sitesync` |
| **Render Static Site**| `frontend` | `npm run build` | `dist/sitesync` |
| **GitHub Pages** | `frontend` | `npm run build` | `dist/sitesync` |
| **Docker / Nginx** | `frontend` | `npm run build` | `/usr/share/nginx/html` |
