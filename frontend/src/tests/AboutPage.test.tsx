import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import AboutPage from '../pages/AboutPage'

function renderPage() {
  return render(
    <MemoryRouter initialEntries={['/about']}>
      <AboutPage />
    </MemoryRouter>,
  )
}

describe('AboutPage', () => {
  it.each(['Apie BioBaltija', 'Bandomoji versija (BETA)', 'Duomenų šaltiniai', 'Autorių teisės', 'Kontaktai'])(
    'has the section "%s"',
    (title) => {
      renderPage()

      expect(screen.getByRole('heading', { name: title })).toBeInTheDocument()
    },
  )

  it('does not mix the privacy and cookie information with the project presentation', () => {
    renderPage()

    expect(screen.queryByRole('heading', { name: /Privatumas|Slapukai/ })).not.toBeInTheDocument()
  })

  it('has no unfinished fields and no technical description of the system', () => {
    renderPage()

    expect(document.body).not.toHaveTextContent(/Bus papildyta|sessionStorage|CSRF|slapukas|hash|Docker|localhost/i)
  })

  it('gives the data sources section an id for the licences link of the footer', () => {
    renderPage()

    expect(document.getElementById('data-sources')).toHaveTextContent('Biologinės įvairovės duomenys – GBIF.')
  })

  it('shows the copyright text without a copyright holder or a project licence', () => {
    renderPage()

    const copyright = document.getElementById('copyright')
    expect(copyright).toHaveTextContent('saugomi autorių teisių')
    expect(copyright).not.toHaveTextContent(/MIT|©/)
  })

  it('does not say that the project or the name is approved or registered', () => {
    renderPage()

    expect(document.body).not.toHaveTextContent(/patvirtino|užregistruot|teisiškai patvirtint/i)
  })

  it('links GBIF, the OpenStreetMap copyright page and the notices file', () => {
    renderPage()

    expect(screen.getByRole('link', { name: 'GBIF' })).toHaveAttribute('href', 'https://www.gbif.org/')
    expect(screen.getByRole('link', { name: /OpenStreetMap/ })).toHaveAttribute(
      'href',
      'https://www.openstreetmap.org/copyright',
    )
    expect(screen.getByRole('link', { name: /Trečiųjų šalių programinės įrangos licencijos/ })).toHaveAttribute(
      'href',
      '/THIRD_PARTY_NOTICES.txt',
    )
  })

  it('shows the contact e-mail as a link', () => {
    renderPage()

    expect(screen.getByRole('link', { name: 'biobaltija@outlook.com' })).toHaveAttribute(
      'href',
      'mailto:biobaltija@outlook.com',
    )
  })
})
