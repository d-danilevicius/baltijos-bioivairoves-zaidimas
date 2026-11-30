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

  it('says that only the necessary cookies are used, how to manage them and that there are no tracking cookies', () => {
    renderPage()

    const cookies = document.getElementById('cookies')
    expect(cookies).toHaveTextContent('tik būtinieji slapukai ir naršyklės saugykla')
    expect(cookies).toHaveTextContent('valdyti savo naršyklės nustatymuose')
    expect(cookies).toHaveTextContent('sekimo slapukų nenaudojame')
  })

  it('does not show the time limits outside the collapsible part', () => {
    renderPage()

    const limits = screen.getAllByText(/15 minučių|2 valandas/)
    limits.forEach((element) => expect(element.closest('details')).not.toBeNull())
  })

  it('shows the purpose and the duration of the cookies in a collapsible part', () => {
    renderPage()

    const summary = screen.getByText('Slapukų paskirtis ir galiojimo trukmė')
    const details = summary.closest('details')
    expect(details).not.toBeNull()
    expect(details).toHaveTextContent('15 minučių')
    expect(details).toHaveTextContent('kol uždaroma naršyklė')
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
