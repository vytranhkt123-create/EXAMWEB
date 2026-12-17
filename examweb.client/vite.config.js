import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import process from 'node:process'
import { fileURLToPath } from 'node:url'

const apiTarget = process.env.VITE_API_TARGET || 'http://localhost:5093'
const devPort = Number(process.env.VITE_DEV_PORT || 61134)

const applicationPaths = new Set(['/dang-nhap', '/hoc-sinh', '/giao-vien', '/admin'])

function serveApplicationRoutes(server) {
  server.middlewares.use((request, _response, next) => {
    const pathname = request.url?.split('?')[0]?.replace(/\/$/, '')
    if ((request.method === 'GET' || request.method === 'HEAD') && applicationPaths.has(pathname)) {
      request.url = '/app.html'
    }
    next()
  })
}

export default defineConfig({
  plugins: [
    react(),
    {
      name: 'examweb-application-routes',
      configureServer: serveApplicationRoutes,
      configurePreviewServer: serveApplicationRoutes,
    },
  ],
  build: {
    rolldownOptions: {
      input: {
        home: fileURLToPath(new URL('./index.html', import.meta.url)),
        app: fileURLToPath(new URL('./app.html', import.meta.url)),
      },
    },
  },
  server: {
    port: devPort,
    strictPort: true,
    proxy: {
      '/api': {
        target: apiTarget,
        changeOrigin: true,
        secure: false,
      },
      '/ws': {
        target: apiTarget,
        changeOrigin: true,
        secure: false,
        ws: true,
      },
    },
  },
})
