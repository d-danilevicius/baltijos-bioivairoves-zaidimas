import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import PrivacyPage from '../pages/PrivacyPage'

function renderPage() {
  return render(
    <MemoryRouter initialEntries={['/privacy']}>
      <PrivacyPage />
    </MemoryRouter>,
  )
}

describe('PrivacyPage', () => {
  it.each(['Privatumas ir slapukai', 'Asmens duomenys', 'Slapukai'])('has the heading "%s"', (title) => {
    renderPage()

    expect(screen.getByRole('heading', { name: title })).toBeInTheDocument()
  })

  it('explains the cookies in plain words with their duration', () => {
    renderPage()

    const cookies = document.getElementById('cookies')
    expect(cookies).toHaveTextContent('15 minučių')
    expect(cookies).toHaveTextContent('2 valandų')
    expect(cookies).toHaveTextContent('naudotojų sekimo slapukai nenaudojami')
    expect(cookies).not.toHaveTextContent(/sessionStorage|CSRF/i)
  })

  it('tells that the map and photo servers can see the IP address', () => {
    renderPage()

    expect(document.getElementById('privacy')).toHaveTextContent('IP adresą')
  })

  it('has no unfinished fields and does not describe how passwords are stored', () => {
    renderPage()

    expect(document.body).not.toHaveTextContent(/Bus papildyta|užšifruota santrauka|hash/i)
  })

  it('shows the contact e-mail for privacy questions', () => {
    renderPage()

    expect(document.getElementById('privacy')).toHaveTextContent('biobaltija@outlook.com')
  })
})
