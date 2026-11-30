import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Routes, Route } from 'react-router-dom'
import RegisterPage from '../pages/RegisterPage'
import LoginPage from '../pages/LoginPage'
import * as api from '../api/authApi'
import { tooManyRequests } from '../helpers/tooManyRequestsMessage'
import { messages } from '../helpers/registrationMessage'

function renderWithRoutes(showBetaFields = true) {
  return render(
    <MemoryRouter initialEntries={['/register']}>
      <Routes>
        <Route path="/register" element={<RegisterPage showBetaFields={showBetaFields} />} />
        <Route path="/login" element={<LoginPage />} />
      </Routes>
    </MemoryRouter>,
  )
}

async function fillInviteFields(code = 'code-1') {
  await userEvent.type(screen.getByLabelText(/Kvietimo kodas/), code)
  await userEvent.click(screen.getByLabelText(/pilnametis/i))
}

describe('RegisterPage', () => {
  afterEach(() => {
    vi.restoreAllMocks()
  })

  it('empty form shows errors and does not call API', async () => {
    const mock = vi.spyOn(api, 'registerUser')
    renderWithRoutes()
    await userEvent.click(screen.getByRole('button', { name: /Registruotis/i }))
    expect(await screen.findByText(/Forma neišsiųsta/)).toBeInTheDocument()
    expect(screen.getByText(/Įveskite el. pašto adresą/)).toBeInTheDocument()
    expect(mock).not.toHaveBeenCalled()
  })

  it('short password shows password error and does not call API', async () => {
    const mock = vi.spyOn(api, 'registerUser')
    renderWithRoutes()
    await userEvent.type(screen.getByLabelText(/El. paštas/), 'a@b.com')
    await userEvent.type(screen.getByLabelText(/Naudotojo vardas/), 'user1')
    await userEvent.type(screen.getByLabelText(/Slaptažodis/), 'short')
    await userEvent.click(screen.getByLabelText(/Mokinys/))
    await fillInviteFields()
    await userEvent.click(screen.getByRole('button', { name: /Registruotis/i }))
    expect(await screen.findByText(/Slaptažodį turi sudaryti/)).toBeInTheDocument()
    expect(mock).not.toHaveBeenCalled()
  })

  it('valid form 201 navigates to login with success message', async () => {
    const mock = vi.spyOn(api, 'registerUser')
    mock.mockResolvedValue({ status: 201, body: { id: '1', userName: 'u', role: 'Student' } })
    renderWithRoutes()
    await userEvent.type(screen.getByLabelText(/El. paštas/), 'a@b.com')
    await userEvent.type(screen.getByLabelText(/Naudotojo vardas/), 'user1')
    await userEvent.type(screen.getByLabelText(/Slaptažodis/), 'Password123')
    await userEvent.click(screen.getByLabelText(/Mokinys/))
    await fillInviteFields()
    await userEvent.click(screen.getByRole('button', { name: /Registruotis/i }))
    await waitFor(() => expect(screen.getByRole('heading', { name: 'Prisijungimas' })).toBeInTheDocument())
    expect(screen.getByText(/Paskyra sukurta. Prisijunkite./)).toBeInTheDocument()
  })

  it('409 for email shows server emailRegistered message and keeps email but clears password', async () => {
    const mock = vi.spyOn(api, 'registerUser')
    mock.mockResolvedValue({ status: 409, body: { errors: { email: ['AlreadyRegistered'] } } })
    renderWithRoutes()
    await userEvent.type(screen.getByLabelText(/El. paštas/), 'a@b.com')
    await userEvent.type(screen.getByLabelText(/Naudotojo vardas/), 'user1')
    await userEvent.type(screen.getByLabelText(/Slaptažodis/), 'Password123')
    await userEvent.click(screen.getByLabelText(/Mokinys/))
    await fillInviteFields()
    await userEvent.click(screen.getByRole('button', { name: /Registruotis/i }))
    expect(await screen.findByText(/Šis el. pašto adresas jau užregistruotas./)).toBeInTheDocument()
    expect((screen.getByLabelText(/El. paštas/) as HTMLInputElement).value).toBe('a@b.com')
    expect((screen.getByLabelText(/Slaptažodis/) as HTMLInputElement).value).toBe('')
  })

  it('429 shows the too many requests text and keeps the entered values', async () => {
    vi.spyOn(api, 'registerUser').mockResolvedValue({ status: 429 })
    renderWithRoutes()
    await userEvent.type(screen.getByLabelText(/El. paštas/), 'a@b.com')
    await userEvent.type(screen.getByLabelText(/Naudotojo vardas/), 'user1')
    await userEvent.type(screen.getByLabelText(/Slaptažodis/), 'Password123')
    await userEvent.click(screen.getByLabelText(/Mokinys/))
    await fillInviteFields()
    await userEvent.click(screen.getByRole('button', { name: /Registruotis/i }))

    expect(await screen.findByText(tooManyRequests)).toBeInTheDocument()
    expect((screen.getByLabelText(/El. paštas/) as HTMLInputElement).value).toBe('a@b.com')
    expect((screen.getByLabelText(/Naudotojo vardas/) as HTMLInputElement).value).toBe('user1')
    expect((screen.getByLabelText(/Slaptažodis/) as HTMLInputElement).value).toBe('Password123')
  })

  it('409 for userName shows userNameTaken message', async () => {
    const mock = vi.spyOn(api, 'registerUser')
    mock.mockResolvedValue({ status: 409, body: { errors: { userName: ['AlreadyInUse'] } } })
    renderWithRoutes()
    await userEvent.type(screen.getByLabelText(/El. paštas/), 'a@b.com')
    await userEvent.type(screen.getByLabelText(/Naudotojo vardas/), 'user1')
    await userEvent.type(screen.getByLabelText(/Slaptažodis/), 'Password123')
    await userEvent.click(screen.getByLabelText(/Mokinys/))
    await fillInviteFields()
    await userEvent.click(screen.getByRole('button', { name: /Registruotis/i }))
    expect(await screen.findByText(/Toks naudotojo vardas jau naudojamas./)).toBeInTheDocument()
  })

  it('server failure shows server failure message', async () => {
    const mock = vi.spyOn(api, 'registerUser')
    mock.mockResolvedValue({ status: 'server', message: 'Server error' })
    renderWithRoutes()
    await userEvent.type(screen.getByLabelText(/El. paštas/), 'a@b.com')
    await userEvent.type(screen.getByLabelText(/Naudotojo vardas/), 'user1')
    await userEvent.type(screen.getByLabelText(/Slaptažodis/), 'Password123')
    await userEvent.click(screen.getByLabelText(/Mokinys/))
    await fillInviteFields()
    await userEvent.click(screen.getByRole('button', { name: /Registruotis/i }))
    expect(await screen.findByText(/Nepavyko užregistruoti. Bandykite vėliau./)).toBeInTheDocument()
  })

  it('button is disabled while request pending', async () => {
    let resolve: (v: unknown) => void = () => {}
    const p = new Promise<unknown>((r) => {
      resolve = r
    })
    const mock = vi.spyOn(api, 'registerUser')
    mock.mockReturnValue(p as unknown as Promise<import('../api/authApi').RegisterResult>)
    renderWithRoutes()
    await userEvent.type(screen.getByLabelText(/El. paštas/), 'a@b.com')
    await userEvent.type(screen.getByLabelText(/Naudotojo vardas/), 'user1')
    await userEvent.type(screen.getByLabelText(/Slaptažodis/), 'Password123')
    await userEvent.click(screen.getByLabelText(/Mokinys/))
    await fillInviteFields()
    await userEvent.click(screen.getByRole('button', { name: /Registruotis/i }))
    expect(screen.getByRole('button', { name: /Registruotis/i })).toBeDisabled()
    resolve({ status: 201, body: { id: '1', userName: 'u', role: 'Student' } })
    await waitFor(() => expect(screen.getByRole('heading', { name: 'Prisijungimas' })).toBeInTheDocument())
  })

  it('has labelled fields for the invitation code and the adult confirmation', () => {
    renderWithRoutes()

    expect(screen.getByLabelText(/Kvietimo kodas/)).toBeInTheDocument()
    expect(screen.getByRole('checkbox', { name: /pilnametis/i })).not.toBeChecked()
  })

  it('tells about the adult testers, the restricted registration and links the privacy page', () => {
    renderWithRoutes()

    expect(screen.getByText(/skirtas pilnamečiams, registracija ribojama/)).toBeInTheDocument()
    expect(screen.getByText(/Nenaudokite tikrų mokinių asmens duomenų/)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: /privatumo informacija/i })).toHaveAttribute('href', '/privacy')
  })

  it('empty invitation fields show errors as text and do not call API', async () => {
    const mock = vi.spyOn(api, 'registerUser')
    renderWithRoutes()
    await userEvent.type(screen.getByLabelText(/El. paštas/), 'a@b.com')
    await userEvent.type(screen.getByLabelText(/Naudotojo vardas/), 'user1')
    await userEvent.type(screen.getByLabelText(/Slaptažodis/), 'Password123')
    await userEvent.click(screen.getByLabelText(/Mokinys/))
    await userEvent.click(screen.getByRole('button', { name: /Registruotis/i }))

    expect(await screen.findByText(messages.field.inviteCode.Required)).toBeInTheDocument()
    expect(screen.getByText(messages.field.adultConfirmed.Required)).toBeInTheDocument()
    expect(mock).not.toHaveBeenCalled()
  })

  it('sends the invitation code and the adult confirmation to the server', async () => {
    const mock = vi.spyOn(api, 'registerUser')
    mock.mockResolvedValue({ status: 201, body: { id: '1', userName: 'u', role: 'Student' } })
    renderWithRoutes()
    await userEvent.type(screen.getByLabelText(/El. paštas/), 'a@b.com')
    await userEvent.type(screen.getByLabelText(/Naudotojo vardas/), 'user1')
    await userEvent.type(screen.getByLabelText(/Slaptažodis/), 'Password123')
    await userEvent.click(screen.getByLabelText(/Mokinys/))
    await fillInviteFields('secret-code')
    await userEvent.click(screen.getByRole('button', { name: /Registruotis/i }))

    await waitFor(() =>
      expect(mock).toHaveBeenCalledWith(expect.objectContaining({ inviteCode: 'secret-code', adultConfirmed: true })),
    )
  })

  it.each([
    ['Invalid', messages.field.inviteCode.Invalid],
    ['Closed', messages.field.inviteCode.Closed],
  ])('400 with the invitation code error %s shows its text and keeps the entered values', async (code, text) => {
    vi.spyOn(api, 'registerUser').mockResolvedValue({ status: 400, body: { errors: { inviteCode: [code] } } })
    renderWithRoutes()
    await userEvent.type(screen.getByLabelText(/El. paštas/), 'a@b.com')
    await userEvent.type(screen.getByLabelText(/Naudotojo vardas/), 'user1')
    await userEvent.type(screen.getByLabelText(/Slaptažodis/), 'Password123')
    await userEvent.click(screen.getByLabelText(/Mokinys/))
    await fillInviteFields()
    await userEvent.click(screen.getByRole('button', { name: /Registruotis/i }))

    expect(await screen.findByText(text)).toBeInTheDocument()
    expect((screen.getByLabelText(/El. paštas/) as HTMLInputElement).value).toBe('a@b.com')
  })

  describe('while the invitation fields are hidden', () => {
    it('does not show the invitation code, the adult confirmation and their note', () => {
      renderWithRoutes(false)

      expect(screen.queryByLabelText(/Kvietimo kodas/)).not.toBeInTheDocument()
      expect(screen.queryByRole('checkbox', { name: /pilnametis/i })).not.toBeInTheDocument()
      expect(screen.queryByText(/skirtas pilnamečiams/)).not.toBeInTheDocument()
    })

    it('validates the other fields without asking for the hidden ones', async () => {
      const mock = vi.spyOn(api, 'registerUser')
      renderWithRoutes(false)
      await userEvent.click(screen.getByRole('button', { name: /Registruotis/i }))

      expect(await screen.findByText(messages.field.email.Required)).toBeInTheDocument()
      expect(screen.queryByText(messages.field.inviteCode.Required)).not.toBeInTheDocument()
      expect(mock).not.toHaveBeenCalled()
    })

    it('shows the closed registration text at the top when the server closes the registration', async () => {
      vi.spyOn(api, 'registerUser').mockResolvedValue({ status: 400, body: { errors: { inviteCode: ['Closed'] } } })
      renderWithRoutes(false)
      await userEvent.type(screen.getByLabelText(/El. paštas/), 'a@b.com')
      await userEvent.type(screen.getByLabelText(/Naudotojo vardas/), 'user1')
      await userEvent.type(screen.getByLabelText(/Slaptažodis/), 'Password123')
      await userEvent.click(screen.getByLabelText(/Mokinys/))
      await userEvent.click(screen.getByRole('button', { name: /Registruotis/i }))

      expect(await screen.findByRole('alert')).toHaveTextContent(messages.field.inviteCode.Closed)
    })
  })
})
