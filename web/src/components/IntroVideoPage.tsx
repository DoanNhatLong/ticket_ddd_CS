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

      {/* The video player will be added here in a later step. */}
      <div className="intro-video-stage">
        <span>No video yet.</span>
      </div>
    </section>
  )
}
