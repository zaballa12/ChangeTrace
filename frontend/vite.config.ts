import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import path from 'node:path'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: {
    // "@/..." aponta para src/ — é o alias que o shadcn usa nos imports
    alias: { '@': path.resolve(__dirname, './src') },
  },
  server: {
    port: 5173,
    // chamadas para /api sao repassadas ao backend:
    // o navegador so enxerga a porta 5173, entao nao existe CORS
    proxy: {
      '/api': {
        target: 'http://localhost:5273',
        changeOrigin: true,
      },
    },
  },
})
