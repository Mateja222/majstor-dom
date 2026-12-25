import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [react()],
  // U razvoju Vite prosleđuje API pozive .NET serveru, pa CORS nije potreban.
  server: { port: 5173, proxy: { '/api': 'http://localhost:5080', '/uploads': 'http://localhost:5080' } },
  // Gotov sajt ide pravo u API projekat, koji ga služi na istoj adresi.
  build: {
    outDir: '../src/MajstorBooking.Api/wwwroot',
    emptyOutDir: true,
    // Stalni nazivi, da se stari fajlovi zamenjuju; server traži proveru nove verzije pri svakom otvaranju.
    rolldownOptions: { output: { entryFileNames: 'assets/app.js', chunkFileNames: 'assets/[name].js', assetFileNames: 'assets/[name][extname]' } },
  },
})
