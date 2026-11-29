import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import AboutPage from '../pages/AboutPage'

const unconfirmedNote = 'Bus papildyta prieš viešą paleidimą.'

function renderPage() {
  return render(
    <MemoryRouter initialEntries={['/about']}>
      <AboutPage />
    </MemoryRouter>,
  )
}

describe('AboutPage', () => {
  it.each([
    'Apie projektą',
    'Bandomoji versija',
    'Testavimo sąlygos',
    'Privatumas',
    'Slapukai',
    'Duomenų šaltiniai ir licencijos',
    'Autorių teisės',
    'Kontaktai',
  ])('has the section "%s"', (title) => {
    renderPage()

    expect(screen.getByRole('heading', { name: title })).toBeInTheDocument()
  })

  it('gives the testing conditions section an id for the link of the registration form', () => {
    renderPage()

    const section = document.getElementById('testing-conditions')
    expect(section).not.toBeNull()
    expect(section).toHaveTextContent('Testavimo sąlygos')
  })

  it('shows the note for the facts that are not confirmed yet', () => {
    renderPage()

    expect(screen.getAllByText(unconfirmedNote).length).toBeGreaterThan(0)
  })

  it('shows the approved copyright text without a project licence', () => {
    renderPage()

    const copyright = document.getElementById('copyright')
    expect(copyright).toHaveTextContent('autorių teisėmis')
    expect(copyright).not.toHaveTextContent(/MIT/)
  })

  it('does not say that the project or the name is approved or registered', () => {
    renderPage()

    expect(document.body).not.toHaveTextContent(/patvirtino|užregistruot|teisiškai patvirtint/i)
  })

  it('lists the session cookie and the session marker of the browser', () => {
    renderPage()

    const cookies = document.getElementById('cookies')
    expect(cookies).toHaveTextContent(/sesij/i)
    expect(cookies).toHaveTextContent(/sessionStorage/)
  })

  it('links the file with the notices of the third party libraries', () => {
    renderPage()

    expect(screen.getByRole('link', { name: /THIRD_PARTY_NOTICES/ })).toHaveAttribute(
      'href',
      '/THIRD_PARTY_NOTICES.txt',
    )
  })
})
