// scripts/set-env.js
const fs = require('fs');
const path = require('path');

// Optionally load .env file if it exists locally
const envFilePath = path.join(__dirname, '../.env');
if (fs.existsSync(envFilePath)) {
  const envConfig = fs.readFileSync(envFilePath, 'utf8');
  envConfig.split('\n').forEach(line => {
    const trimmed = line.trim();
    if (trimmed && !trimmed.startsWith('#')) {
      const [key, ...values] = trimmed.split('=');
      const val = values.join('=').trim().replace(/(^['"]|['"]$)/g, '');
      if (key && !process.env[key.trim()]) {
        process.env[key.trim()] = val;
      }
    }
  });
}

const targetPathProd = path.join(__dirname, '../src/environments/environment.prod.ts');
const targetPathDev = path.join(__dirname, '../src/environments/environment.ts');

const apiUrl = process.env.API_URL || process.env.BACKEND_URL || 'https://sitesync-api.onrender.com/api';
const localApiUrl = process.env.LOCAL_API_URL || 'https://localhost:63234/api';

const envProdContent = `// Auto-generated environment file - Do not edit directly
export const environment = {
  production: true,
  apiUrl: '${apiUrl}'
};
`;

const envDevContent = `// Auto-generated environment file - Do not edit directly
export const environment = {
  production: false,
  apiUrl: '${localApiUrl}'
};
`;

const envDir = path.dirname(targetPathProd);
if (!fs.existsSync(envDir)) {
  fs.mkdirSync(envDir, { recursive: true });
}

fs.writeFileSync(targetPathProd, envProdContent, { encoding: 'utf8' });
fs.writeFileSync(targetPathDev, envDevContent, { encoding: 'utf8' });

console.log(`[set-env] Configured environments with API_URL: ${apiUrl}`);
