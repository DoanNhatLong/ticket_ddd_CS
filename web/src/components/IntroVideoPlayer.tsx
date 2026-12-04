import { useEffect, useRef, useState } from 'react'

/** Every stored segment is a .ts segment prefixed with a fake 8-byte image header. */
const HEADER_BYTES = 8

interface IntroVideoPlayerProps {
  /** URL of the HLS playlist that lists the disguised (.jpg) segments. */
  playlistUrl: string
}

export function IntroVideoPlayer({ playlistUrl }: IntroVideoPlayerProps) {
  const videoRef = useRef<HTMLVideoElement>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    const video = videoRef.current
    if (!video) return

    let disposed = false
    let destroy: (() => void) | undefined

    // hls.js is loaded only when this player is mounted (i.e. the intro video page is opened).
    import('hls.js').then(({ default: Hls }) => {
      if (disposed) return

      if (!Hls.isSupported()) {
        setError('This browser cannot play the intro video.')
        return
      }

      // Fragment loader that strips the fake header before the segment reaches the player.
      const BaseLoader = Hls.DefaultConfig.loader
      class StripHeaderLoader extends BaseLoader {
        load(...[context, config, callbacks]: Parameters<InstanceType<typeof BaseLoader>['load']>) {
          const onSuccess = callbacks.onSuccess
          callbacks.onSuccess = (response, stats, ctx, networkDetails) => {
            if (response.data instanceof ArrayBuffer) {
              response.data = response.data.slice(HEADER_BYTES)
            }
            onSuccess(response, stats, ctx, networkDetails)
          }
          super.load(context, config, callbacks)
        }
      }

      const hls = new Hls({ fLoader: StripHeaderLoader as typeof Hls.DefaultConfig.fLoader })
      hls.on(Hls.Events.ERROR, (_event, data) => {
        if (data.fatal) setError(`Playback failed: ${data.details}`)
      })
      hls.loadSource(playlistUrl)
      hls.attachMedia(video)
      destroy = () => hls.destroy()
    }, () => {
      if (!disposed) setError('Could not load the video player.')
    })

    return () => {
      disposed = true
      destroy?.()
    }
  }, [playlistUrl])

  return (
    <div className="intro-video-stage">
      {error ? <span>{error}</span> : <video ref={videoRef} className="intro-video-player" controls />}
    </div>
  )
}
