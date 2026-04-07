import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// -----------------------------------------------------------------------
// Vite Configuration for OrderCanvas Web Frontend
// -----------------------------------------------------------------------
// Aspire injects API URLs as environment variables when it starts this service.
// In the AppHost, WithReference(catalogApi) and WithReference(ordersApi)
// generate environment variables like:
//   services__catalog-api__https__0  (or http__0)
//
// The Vite dev server picks up PORT from Aspire to know which port to bind to.
//
// We configure a proxy so the browser can call /api/catalog/* and /api/orders/*
// and Vite forwards those requests to the actual APIs.
// This avoids CORS issues during development.
// -----------------------------------------------------------------------

export default defineConfig({
  plugins: [react()],
  server: {
    // Aspire injects the PORT environment variable - Vite will bind to it
    proxy: {
      '/api/catalog': {
        target: process.env['services__catalog-api__https__0']
          || process.env['services__catalog-api__http__0']
          || 'http://localhost:5100',
        changeOrigin: true,
        rewrite: (path) => path.replace(/^\/api\/catalog/, ''),
        secure: false,
      },
      '/api/orders': {
        target: process.env['services__orders-api__https__0']
          || process.env['services__orders-api__http__0']
          || 'http://localhost:5200',
        changeOrigin: true,
        rewrite: (path) => path.replace(/^\/api\/orders/, ''),
        secure: false,
      },
    },
  },
})
