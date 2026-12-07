export type AppPage = 'booking' | 'promotion' | 'event' | 'intro-video'

const PAGES: { id: AppPage; label: string }[] = [
  { id: 'booking', label: 'Booking' },
  { id: 'promotion', label: 'Promotion' },
  { id: 'event', label: 'Event tickets' },
  { id: 'intro-video', label: 'Intro video' },
]

interface PageTabsProps {
  activePage: AppPage
  onChange: (page: AppPage) => void
}

export function PageTabs({ activePage, onChange }: PageTabsProps) {
  return (
    <nav className="page-tabs" aria-label="Pages">
      {PAGES.map((page) => (
        <button
          key={page.id}
          type="button"
          className={page.id === activePage ? 'page-tab active' : 'page-tab'}
          aria-current={page.id === activePage ? 'page' : undefined}
          onClick={() => onChange(page.id)}
        >
          {page.label}
        </button>
      ))}
    </nav>
  )
}
