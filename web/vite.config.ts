import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// https://vite.dev/config/
export default defineConfig(({ command }) => ({
  plugins: [react()],
  // Dev only: the storage/ folder (local stand-in for the third-party file storage,
  // see storage/README.md) is served at the site root, e.g. /intro-video/index.m3u8.
  // The build copies nothing: those files are not part of the web app.
  publicDir: command === 'serve' ? 'storage' : false,
  server: {
    port: 5173,
    // Forward API calls to TrainBooking.Api (dotnet run) so the browser sees a single origin: no CORS setup needed.
    proxy: {
      '/api': 'http://localhost:7777',
    },
  },
}))
