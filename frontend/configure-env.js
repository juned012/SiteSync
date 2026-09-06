// frontend/configure-env.js
// Runs only during production build (e.g. on Vercel or CI)
// Safely injects the production API_URL environment variable without touching local dev environment.ts
const fs = require('fs');
const path = require('path');

const rawUrl = process.env.API_URL || process.env.BACKEND_URL || 'https://sitesync-backend-iis6.onrender.com/api';
const apiUrl = rawUrl.trim().replace(/\/+$/, '');

const prodEnvPath = path.join(__dirname, 'src', 'environments', 'environment.prod.ts');

const content = `// Auto-configured during build from environment variables
export const environment = {
  production: true,
  apiUrl: '${apiUrl}'
};
`;

fs.writeFileSync(prodEnvPath, content, 'utf8');
console.log(`[SiteSync Build] Production apiUrl set to: ${apiUrl}`);
