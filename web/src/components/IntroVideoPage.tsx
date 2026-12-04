import { IntroVideoPlayer } from './IntroVideoPlayer'

// Local stand-in storage (web/storage/, served at the site root) by default; in production VITE_INTRO_VIDEO_URL points at the storage/CDN.
const INTRO_VIDEO_URL = import.meta.env.VITE_INTRO_VIDEO_URL ?? '/intro-video/index.m3u8'

interface IntroVideoPageProps {
  /** Returns to the booking page. */
  onBack: () => void
}

export function IntroVideoPage({ onBack }: IntroVideoPageProps) {
  return (
    <section className="intro-video" aria-labelledby="intro-video-title">
      <div className="intro-video-header">
        <h1 id="intro-video-title">Intro video</h1>
        <button type="button" className="page-tab" onClick={onBack}>
          ← Back to booking
        </button>
      </div>

      <IntroVideoPlayer playlistUrl={INTRO_VIDEO_URL} />
    </section>
  )
}
