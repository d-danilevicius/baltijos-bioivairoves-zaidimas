import React, { useState } from 'react'
import Button from '../components/button'
import Card from '../components/card'
import PageLayout from '../components/pageLayout'
import { visitorLinks } from '../helpers/navigationLink'
import TextField from '../components/textField'
import RoleChoice from '../components/roleChoice'
import AdultConfirmation from '../components/adultConfirmation'
import { validateRegistration } from '../helpers/validateRegistration'
import { messageFor, messages } from '../helpers/registrationMessage'
import { registerUser } from '../api/authApi'
import type { RegisterRequest } from '../types/auth'
import { useNavigate } from 'react-router-dom'
import { HttpStatus } from '../helpers/httpStatus'
import { tooManyRequests } from '../helpers/tooManyRequestsMessage'
import { showBetaRegistrationFields } from '../helpers/betaRegistration'

type RegisterPageProps = { showBetaFields?: boolean }

export default function RegisterPage({ showBetaFields = showBetaRegistrationFields }: RegisterPageProps) {
  const [email, setEmail] = useState('')
  const [userName, setUserName] = useState('')
  const [password, setPassword] = useState('')
  const [role, setRole] = useState<'Student' | 'Teacher' | undefined>(undefined)
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({})
  const [topError, setTopError] = useState<string | undefined>(undefined)
  const [inviteCode, setInviteCode] = useState('')
  const [adultConfirmed, setAdultConfirmed] = useState(false)
  const [loading, setLoading] = useState(false)
  const navigate = useNavigate()

  async function onSubmit(e: React.FormEvent) {
    e.preventDefault()
    setTopError(undefined)

    const values: Partial<RegisterRequest> = { email, userName, password, role, inviteCode, adultConfirmed }
    const errs = validateRegistration(values, showBetaFields)
    if (Object.keys(errs).length > 0) {
      const mapped: Record<string, string> = {}
      for (const k of Object.keys(errs)) {
        const key = k as keyof typeof errs
        const code = errs[key] as string | undefined
        mapped[k] = messageFor(key as keyof typeof errs, code) ?? ''
      }
      setFieldErrors(mapped)
      setTopError(messages.formNotSubmitted)
      // clear password when client-side validation fails
      setPassword('')
      return
    }

    setFieldErrors({})
    setLoading(true)
    const req: RegisterRequest = {
      email,
      userName,
      password,
      role: role as 'Student' | 'Teacher',
      inviteCode,
      adultConfirmed,
    }
    const res = await registerUser(req)
    setLoading(false)

    if (res.status === HttpStatus.Created) {
      navigate('/login', { state: { message: messages.server.success } })
      return
    }

    // too many requests: the entered values stay
    if (res.status === HttpStatus.TooManyRequests) {
      setTopError(tooManyRequests)
      return
    }

    // clear password on any other failure
    setPassword('')

    // map server conflict
    const m: Record<string, string> = {}
    if (res.status === HttpStatus.Conflict && res.body && res.body.errors) {
      if (res.body.errors.email) m.email = messages.server.emailRegistered
      if (res.body.errors.userName) m.userName = messages.server.userNameTaken
    }
    if (res.status === HttpStatus.Conflict) {
      setFieldErrors(m)
      setTopError(messages.formNotSubmitted)
      return
    }

    if (res.status === HttpStatus.BadRequest) {
      const m: Record<string, string> = {}
      for (const key of Object.keys(res.body.errors ?? {})) {
        const k = key as keyof RegisterRequest
        const codes = res.body.errors?.[key] as string[] | undefined
        m[key] = messageFor(k, codes?.[0]) ?? ''
      }
      setFieldErrors(m)
      // the invitation code field is hidden: its error is shown at the top
      setTopError(!showBetaFields && m.inviteCode ? m.inviteCode : messages.formNotSubmitted)
      return
    }

    // network/server failure
    setTopError(messages.server.failure)
  }

  return (
    <PageLayout links={visitorLinks}>
      <Card title="Registracija">
        <form onSubmit={onSubmit}>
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
            id="userName"
            label="Naudotojo vardas"
            value={userName}
            onChange={setUserName}
            error={fieldErrors.userName}
            autoComplete="username"
          />
          <TextField
            id="password"
            label="Slaptažodis"
            type="password"
            value={password}
            onChange={setPassword}
            error={fieldErrors.password}
            autoComplete="new-password"
          />
          <RoleChoice value={role} onChange={setRole} error={fieldErrors.role} />
          {showBetaFields && (
            <>
              <TextField
                id="inviteCode"
                label="Kvietimo kodas"
                value={inviteCode}
                onChange={setInviteCode}
                error={fieldErrors.inviteCode}
                autoComplete="off"
              />
              <AdultConfirmation
                checked={adultConfirmed}
                onChange={setAdultConfirmed}
                error={fieldErrors.adultConfirmed}
              />
            </>
          )}

          <Button type="submit" disabled={loading} fullWidth>
            Registruotis
          </Button>
        </form>
      </Card>
    </PageLayout>
  )
}
