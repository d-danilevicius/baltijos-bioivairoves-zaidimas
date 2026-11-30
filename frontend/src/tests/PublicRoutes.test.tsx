import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { getCurrentUser } from '../api/authApi'
import App from '../app'

vi.mock('../api/authApi', () => ({
  getCurrentUser: vi.fn(),
}))

function renderAt(path: string) {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <App />
    </MemoryRouter>,
  )
}

describe('public routes', () => {
  afterEach(() => {
    vi.clearAllMocks()
  })

  it.each([
    ['/about', 'BioBaltija'],
    ['/privacy', 'Privatumas ir slapukai'],
  ])('%s opens for a visitor without asking who is logged in', (path, heading) => {
    renderAt(path)

    expect(screen.getByRole('heading', { level: 1, name: heading })).toBeInTheDocument()
    expect(getCurrentUser).not.toHaveBeenCalled()
  })

  it.each([
    ['/about', 'Apie BioBaltija'],
    ['/privacy', 'Asmens duomenys'],
  ])('%s opens for a logged-in user in the same way', (path, heading) => {
    vi.mocked(getCurrentUser).mockResolvedValue({
      status: 200,
      body: { id: '1', userName: 'Jonas', email: 'jonas@example.com', role: 'Teacher' },
    })
    renderAt(path)

    expect(screen.getByRole('heading', { name: heading })).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: /Prisijungimas/ })).not.toBeInTheDocument()
  })
})
