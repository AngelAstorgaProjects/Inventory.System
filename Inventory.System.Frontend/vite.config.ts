import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'
import { buildFiles } from './buildFiles.ts'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), buildFiles()],
  server: {
    // Same origin for the SameSite=Strict refresh cookie; secure: false accepts the local dev certificate.
    proxy: { '/api': { target: 'https://localhost:7224', secure: false } },
  },
})
