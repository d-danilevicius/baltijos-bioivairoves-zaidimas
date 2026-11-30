import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import PageLayout from '../components/pageLayout'
import { homeTitle } from '../helpers/homeMessage'
import LoginPage from '../pages/LoginPage'
import RegisterPage from '../pages/RegisterPage'

describe('PageLayout', () => {
  it('shows the shared header with the project title on the login screen', () => {
    render(
      <MemoryRouter>
        <LoginPage />
      </MemoryRouter>,
    )

    expect(screen.getByRole('banner')).toHaveTextContent(homeTitle)
  })

  it('shows the shared header with the project title on the registration screen', () => {
    render(
      <MemoryRouter>
        <RegisterPage />
      </MemoryRouter>,
    )

    expect(screen.getByRole('banner')).toHaveTextContent(homeTitle)
  })

  it('links the project title in the header to the home page', () => {
    render(
      <MemoryRouter>
        <LoginPage />
      </MemoryRouter>,
    )

    expect(screen.getByRole('link', { name: homeTitle })).toHaveAttribute('href', '/')
  })

  it('shows the menu with the home, login and registration links to a visitor', () => {
    render(
      <MemoryRouter>
        <RegisterPage />
      </MemoryRouter>,
    )

    const menu = screen.getByRole('navigation', { name: 'Pagrindinė navigacija' })
    expect(menu).toHaveTextContent('Pagrindinis')
    expect(screen.getByRole('link', { name: 'Pagrindinis' })).toHaveAttribute('href', '/')
    expect(screen.getByRole('link', { name: 'Prisijungimas' })).toHaveAttribute('href', '/login')
    expect(screen.getByRole('link', { name: 'Registracija' })).toHaveAttribute('href', '/register')
  })

  it('marks the link of the current screen as the current page', () => {
    render(
      <MemoryRouter initialEntries={['/login']}>
        <LoginPage />
      </MemoryRouter>,
    )

    expect(screen.getByRole('link', { name: 'Prisijungimas' })).toHaveAttribute('aria-current', 'page')
  })

  describe('BETA notice and footer', () => {
    const betaNotice =
      'Bandomoji versija (BETA). Projektas kuriamas ir testuojamas. Nenaudokite savo asmeninių duomenų.'

    it('shows the BETA notice once to a visitor', () => {
      render(
        <MemoryRouter>
          <PageLayout>
            <p>Turinys</p>
          </PageLayout>
        </MemoryRouter>,
      )

      expect(screen.getAllByText(betaNotice)).toHaveLength(1)
    })

    it('shows the BETA notice once to a logged-in user with the menu', () => {
      render(
        <MemoryRouter>
          <PageLayout links={[{ to: '/classes', label: 'Klasės' }]}>
            <p>Turinys</p>
          </PageLayout>
        </MemoryRouter>,
      )

      expect(screen.getAllByText(betaNotice)).toHaveLength(1)
    })

    it('shows the two footer lines and the links to the about page, the privacy page, the contacts and the licences', () => {
      render(
        <MemoryRouter>
          <PageLayout>
            <p>Turinys</p>
          </PageLayout>
        </MemoryRouter>,
      )

      const footer = screen.getByRole('contentinfo')
      expect(footer).toHaveTextContent('BioBaltija · BETA')
      expect(footer).toHaveTextContent('Nekomercinis edukacinis projektas')
      expect(footer).not.toHaveTextContent(/©|Visos teisės/)
      expect(screen.getByRole('link', { name: 'Apie projektą' })).toHaveAttribute('href', '/about')
      expect(screen.getByRole('link', { name: 'Privatumas' })).toHaveAttribute('href', '/privacy')
      expect(screen.getByRole('link', { name: 'Licencijos' })).toHaveAttribute('href', '/about#data-sources')
      expect(screen.getByRole('link', { name: 'Kontaktai' })).toHaveAttribute('href', 'mailto:biobaltija@outlook.com')
    })
  })
})
