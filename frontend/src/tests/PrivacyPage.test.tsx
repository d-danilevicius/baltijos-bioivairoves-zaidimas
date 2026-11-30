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

  it('says that only the necessary cookies are used and that there are no tracking cookies', () => {
    renderPage()

    const cookies = document.getElementById('cookies')
    expect(cookies).toHaveTextContent('tik būtinieji slapukai, reikalingi tinkamam ir saugiam svetainės veikimui')
    expect(cookies).toHaveTextContent('sekimo slapukų nenaudojame')
  })

  it('shows only the two cookie sentences without the time limits or a collapsible part', () => {
    renderPage()

    expect(document.getElementById('cookies')?.querySelectorAll('p')).toHaveLength(2)
    expect(document.querySelector('details')).toBeNull()
    expect(document.body).not.toHaveTextContent(/15 minučių|2 valandas/)
  })

  it('does not explain the authentication, the forgery protection or the session logic', () => {
    renderPage()

    expect(document.body).not.toHaveTextContent(/sessionStorage|CSRF|suklastot|autentifikac/i)
  })

  it('tells that the IP address can be given to the providers of the maps and the photos', () => {
    renderPage()

    expect(document.getElementById('privacy')).toHaveTextContent('perduodamas jūsų IP adresas')
  })

  it('tells the rights of the user and the right to complain to the data protection inspectorate', () => {
    renderPage()

    const privacy = document.getElementById('privacy')
    expect(privacy).toHaveTextContent('BDAR numatytomis teisėmis')
    expect(privacy).toHaveTextContent('Valstybinei duomenų apsaugos inspekcijai')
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
