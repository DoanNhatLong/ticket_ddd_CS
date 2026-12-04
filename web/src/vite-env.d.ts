/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** URL of the intro video playlist. Defaults to the local copy in public/intro-video/. */
  readonly VITE_INTRO_VIDEO_URL?: string
}

interface ImportMeta {
  readonly env: ImportMetaEnv
}
