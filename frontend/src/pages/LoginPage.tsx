import { FormEvent, useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import Button from '../components/button'
import Card from '../components/card'
import PageLayout from '../components/pageLayout'
import { visitorLinks } from '../helpers/navigationLink'
import TextField from '../components/textField'
import { loginUser } from '../api/authApi'
import {
  accountBlocked,
  emailRequired,
  emailTooLong,
  invalidCredentials,
  loginFailedLater,
  passwordRequired,
  passwordTooLong,
} from '../helpers/loginMessage'
import { tooManyRequests } from '../helpers/tooManyRequestsMessage'
import { type LoginFieldErrors, validateLogin } from '../helpers/validateLogin'
import { markSessionStarted } from '../helpers/sessionMarker'
import { getStartingScreen } from '../helpers/startingScreen'
import { HttpStatus } from '../helpers/httpStatus'

export default function LoginPage() {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [fieldErrors, setFieldErrors] = useState<LoginFieldErrors>({})
  const [topError, setTopError] = useState<string | undefined>(undefined)
  const [loading, setLoading] = useState(false)
  const [stateMessageHidden, setStateMessageHidden] = useState(false)
  const navigate = useNavigate()
  const loc = useLocation()
  const state = (loc.state as { message?: string } | null) ?? {}

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    setTopError(undefined)
    setStateMessageHidden(true)

    const clientErrors = validateLogin(email, password)
    if (Object.keys(clientErrors).length > 0) {
      setFieldErrors(clientErrors)
      setPassword('')
      return
    }

    setFieldErrors({})
    setLoading(true)
    const res = await loginUser({ email, password })
    setLoading(false)

    if (res.status === HttpStatus.Ok) {
      markSessionStarted()
      navigate(getStartingScreen(res.body.role))
      return
    }

    setPassword('')

    if (res.status === HttpStatus.Unauthorized) {
      setTopError(invalidCredentials)
      return
    }

    if (res.status === HttpStatus.Forbidden) {
      setTopError(accountBlocked)
      return
    }

    if (res.status === HttpStatus.TooManyRequests) {
      setTopError(tooManyRequests)
      return
    }

    if (res.status === HttpStatus.BadRequest) {
      const errors = res.body.errors ?? {}
      const mapped: Record<string, string> = {}
      if (errors.email?.includes('Required')) mapped.email = emailRequired
      if (errors.password?.includes('Required')) mapped.password = passwordRequired
      if (errors.email?.includes('TooLong')) mapped.email = emailTooLong
      if (errors.password?.includes('TooLong')) mapped.password = passwordTooLong
      setFieldErrors(mapped)
      return
    }

    setTopError(loginFailedLater)
  }

  return (
    <PageLayout links={visitorLinks}>
      <Card title="Prisijungimas">
        <form onSubmit={onSubmit}>
          {state.message && !stateMessageHidden && (
            <div role="status" className="mb-4 text-brand">
              {state.message}
            </div>
          )}
          {topError && (
            <div role="alert" className="mb-4 text-error">
              {topError}
            </div>
          )}

          <TextField
            id="email"
            label="El. paštas"
            value={email}
            onChange={setEmail}
            error={fieldErrors.email}
            autoComplete="email"
          />
          <TextField
            id="password"
            label="Slaptažodis"
            type="password"
            value={password}
            onChange={setPassword}
            error={fieldErrors.password}
            autoComplete="current-password"
          />

          <Button type="submit" disabled={loading} fullWidth>
            Prisijungti
          </Button>
        </form>
        <p className="mt-4 text-center">
          Dar neturite paskyros?{' '}
          <Link to="/register" className="font-semibold text-brand underline">
            Registruotis
          </Link>
        </p>
      </Card>
    </PageLayout>
  )
}
