import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'
import LoginPage from '../pages/LoginPage'
import { loginUser } from '../api/authApi'
import { markSessionStarted } from '../helpers/sessionMarker'
import {
  accountBlocked,
  emailTooLong,
  invalidCredentials,
  loginFailedLater,
  passwordTooLong,
} from '../helpers/loginMessage'
import { tooManyRequests } from '../helpers/tooManyRequestsMessage'

vi.mock('../api/authApi', () => ({
  loginUser: vi.fn(),
}))

vi.mock('../helpers/sessionMarker', () => ({
  markSessionStarted: vi.fn(),
}))

function TaskListStub() {
  const location = useLocation()
  return <div>Task list {location.state === null ? 'without state' : 'with state'}</div>
}

function renderLoginPage(initialEntry: string | { pathname: string; state?: { message?: string } } = '/login') {
  return render(
    <MemoryRouter initialEntries={[initialEntry]}>
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/tasks" element={<TaskListStub />} />
        <Route path="/classes" element={<div>Classes page</div>} />
      </Routes>
    </MemoryRouter>,
  )
}

describe('LoginPage', () => {
  afterEach(() => {
    vi.restoreAllMocks()
    vi.clearAllMocks()
  })

  it('shows required messages for empty form and does not call login API', async () => {
    const mockLoginUser = vi.mocked(loginUser)
    renderLoginPage()

    await userEvent.click(screen.getByRole('button', { name: /Prisijungti/i }))

    expect(await screen.findByText(/Įveskite el. pašto adresą./)).toBeInTheDocument()
    expect(screen.getByText(/Įveskite slaptažodį./)).toBeInTheDocument()
    expect(mockLoginUser).not.toHaveBeenCalled()
  })

  it('shows invalid credentials error and clears password on 401', async () => {
    const mockLoginUser = vi.mocked(loginUser)
    mockLoginUser.mockResolvedValue({ status: 401, body: { errors: { '': ['InvalidCredentials'] } } })
    renderLoginPage()

    await userEvent.type(screen.getByLabelText(/El. paštas/), 'user@example.com')
    await userEvent.type(screen.getByLabelText(/Slaptažodis/), 'secret123')
    await userEvent.click(screen.getByRole('button', { name: /Prisijungti/i }))

    expect(await screen.findByText(invalidCredentials)).toBeInTheDocument()
    expect((screen.getByLabelText(/Slaptažodis/) as HTMLInputElement).value).toBe('')
  })

  it('shows account blocked error on 403', async () => {
    const mockLoginUser = vi.mocked(loginUser)
    mockLoginUser.mockResolvedValue({ status: 403, body: { errors: { '': ['AccountBlocked'] } } })
    renderLoginPage()

    await userEvent.type(screen.getByLabelText(/El. paštas/), 'user@example.com')
    await userEvent.type(screen.getByLabelText(/Slaptažodis/), 'secret123')
    await userEvent.click(screen.getByRole('button', { name: /Prisijungti/i }))

    expect(await screen.findByText(accountBlocked)).toBeInTheDocument()
  })

  it('shows generic login failure message for server or network failure', async () => {
    const mockLoginUser = vi.mocked(loginUser)
    mockLoginUser.mockResolvedValue({ status: 'server', message: 'Server error' })
    renderLoginPage()

    await userEvent.type(screen.getByLabelText(/El. paštas/), 'user@example.com')
    await userEvent.type(screen.getByLabelText(/Slaptažodis/), 'secret123')
    await userEvent.click(screen.getByRole('button', { name: /Prisijungti/i }))

    expect(await screen.findByText(loginFailedLater)).toBeInTheDocument()
  })

  it('disables submit button while login request is pending', async () => {
    let resolve: (value: unknown) => void = () => {}
    const pending = new Promise((res) => {
      resolve = res
    })
    const mockLoginUser = vi.mocked(loginUser)
    mockLoginUser.mockReturnValue(pending as ReturnType<typeof loginUser>)
    renderLoginPage()

    await userEvent.type(screen.getByLabelText(/El. paštas/), 'user@example.com')
    await userEvent.type(screen.getByLabelText(/Slaptažodis/), 'secret123')
    await userEvent.click(screen.getByRole('button', { name: /Prisijungti/i }))

    expect(screen.getByRole('button', { name: /Prisijungti/i })).toBeDisabled()

    resolve({ status: 200, body: { id: '1', userName: 'Jonas', role: 'Student' } })
    await waitFor(() => expect(screen.getByText(/Task list/)).toBeInTheDocument())
  })

  it('marks the session started and navigates a student to the task list without router state on successful login', async () => {
    const mockLoginUser = vi.mocked(loginUser)
    mockLoginUser.mockResolvedValue({ status: 200, body: { id: '1', userName: 'Jonas', role: 'Student' } })
    renderLoginPage()

    await userEvent.type(screen.getByLabelText(/El. paštas/), 'user@example.com')
    await userEvent.type(screen.getByLabelText(/Slaptažodis/), 'secret123')
    await userEvent.click(screen.getByRole('button', { name: /Prisijungti/i }))

    expect(await screen.findByText(/Task list without state/)).toBeInTheDocument()
    expect(markSessionStarted).toHaveBeenCalledTimes(1)
  })

  it('navigates a teacher to the class list on successful login', async () => {
    const mockLoginUser = vi.mocked(loginUser)
    mockLoginUser.mockResolvedValue({ status: 200, body: { id: '1', userName: 'Jonas', role: 'Teacher' } })
    renderLoginPage()

    await userEvent.type(screen.getByLabelText(/El. paštas/), 'user@example.com')
    await userEvent.type(screen.getByLabelText(/Slaptažodis/), 'secret123')
    await userEvent.click(screen.getByRole('button', { name: /Prisijungti/i }))

    expect(await screen.findByText('Classes page')).toBeInTheDocument()
  })

  it('shows the single text for a wrong password, an unknown e-mail and a locked account on 401', async () => {
    vi.mocked(loginUser).mockResolvedValue({ status: 401, body: { errors: { '': ['InvalidCredentials'] } } })
    renderLoginPage()

    await userEvent.type(screen.getByLabelText(/El. paštas/), 'user@example.com')
    await userEvent.type(screen.getByLabelText(/Slaptažodis/), 'secret123')
    await userEvent.click(screen.getByRole('button', { name: /Prisijungti/i }))

    expect(
      await screen.findByText(
        'Neteisingas el. paštas ar slaptažodis arba paskyra laikinai užrakinta. Bandykite vėliau.',
      ),
    ).toBeInTheDocument()
  })

  it('shows the too many requests text, keeps the e-mail and clears the password on 429', async () => {
    vi.mocked(loginUser).mockResolvedValue({ status: 429 })
    renderLoginPage()

    await userEvent.type(screen.getByLabelText(/El. paštas/), 'user@example.com')
    await userEvent.type(screen.getByLabelText(/Slaptažodis/), 'secret123')
    await userEvent.click(screen.getByRole('button', { name: /Prisijungti/i }))

    expect(await screen.findByText(tooManyRequests)).toBeInTheDocument()
    expect((screen.getByLabelText(/El. paštas/) as HTMLInputElement).value).toBe('user@example.com')
    expect((screen.getByLabelText(/Slaptažodis/) as HTMLInputElement).value).toBe('')
  })

  it('does not call the server and shows the length errors for a too long e-mail and password', async () => {
    renderLoginPage()

    await userEvent.click(screen.getByLabelText(/El. paštas/))
    await userEvent.paste('a'.repeat(255))
    await userEvent.click(screen.getByLabelText(/Slaptažodis/))
    await userEvent.paste('p'.repeat(129))
    await userEvent.click(screen.getByRole('button', { name: /Prisijungti/i }))

    expect(await screen.findByText(emailTooLong)).toBeInTheDocument()
    expect(screen.getByText(passwordTooLong)).toBeInTheDocument()
    expect(loginUser).not.toHaveBeenCalled()
  })

  it('shows the length errors when the server returns TooLong on 400', async () => {
    vi.mocked(loginUser).mockResolvedValue({
      status: 400,
      body: { errors: { email: ['TooLong'], password: ['TooLong'] } },
    })
    renderLoginPage()

    await userEvent.type(screen.getByLabelText(/El. paštas/), 'user@example.com')
    await userEvent.type(screen.getByLabelText(/Slaptažodis/), 'secret123')
    await userEvent.click(screen.getByRole('button', { name: /Prisijungti/i }))

    expect(await screen.findByText(emailTooLong)).toBeInTheDocument()
    expect(screen.getByText(passwordTooLong)).toBeInTheDocument()
  })

  it('hides the session ended message when a failed login shows an error', async () => {
    vi.mocked(loginUser).mockResolvedValue({ status: 401, body: { errors: { '': ['InvalidCredentials'] } } })
    renderLoginPage({ pathname: '/login', state: { message: 'Sesija baigėsi. Prisijunkite iš naujo.' } })
    expect(screen.getByText('Sesija baigėsi. Prisijunkite iš naujo.')).toBeInTheDocument()

    await userEvent.type(screen.getByLabelText('El. paštas'), 'user@example.com')
    await userEvent.type(screen.getByLabelText('Slaptažodis'), 'WrongPass123')
    await userEvent.click(screen.getByRole('button', { name: /Prisijungti/i }))

    expect(await screen.findByText(invalidCredentials)).toBeInTheDocument()
    expect(screen.queryByText('Sesija baigėsi. Prisijunkite iš naujo.')).not.toBeInTheDocument()
  })

  it('shows registration success message from router state', () => {
    renderLoginPage({ pathname: '/login', state: { message: 'Paskyra sukurta. Prisijunkite.' } })

    expect(screen.getByRole('status')).toHaveTextContent('Paskyra sukurta. Prisijunkite.')
  })

  it('shows a registration link for users without an account', () => {
    renderLoginPage()

    expect(screen.getByText(/Dar neturite paskyros/)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Registruotis' })).toHaveAttribute('href', '/register')
  })
})
