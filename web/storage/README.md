# web/storage/

Local stand-in for the third-party file storage (object storage / CDN) that holds the large
files the web app downloads at runtime, such as the intro video. These files are NOT part of
the web app build and are NOT committed to git (only this README is).

| Folder         | Content                                                                 |
|----------------|-------------------------------------------------------------------------|
| `intro-video/` | Intro video as HLS: `index.m3u8` + disguised segments (`segment_*.jpg`) |

## How it is served

| Where                     | URL                                   | Served by                                         |
|---------------------------|---------------------------------------|---------------------------------------------------|
| Dev (`npm run dev`)       | `http://localhost:5173/<folder>/...`  | Vite `publicDir` (dev only, `vite.config.ts`) |
| Local nginx (docker)      | `http://localhost:8080/<folder>/...`  | one nginx `location` per folder (mounted read-only) |
| Production                | storage/CDN URL                       | the third-party storage itself                    |

A new folder needs its own `location` in `monitoring/nginx/conf.d/default.conf`.

## Production

Upload the folders to the storage service and point the web app at it at build time, e.g.:

```
VITE_INTRO_VIDEO_URL=https://cdn.example.com/intro-video/index.m3u8 npm run build
```

The storage must allow CORS `GET` from the web app's origin (hls.js loads files with XHR/fetch).
