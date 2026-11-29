import { emailRequired, emailTooLong, passwordRequired, passwordTooLong } from '../helpers/loginMessage'
import { validateLogin } from '../helpers/validateLogin'

describe('validateLogin', () => {
  it('returns no errors when email and password are provided', () => {
    const errors = validateLogin('user@example.com', 'secret123')
    expect(errors).toEqual({})
  })

  it('returns emailRequired when email is empty', () => {
    const errors = validateLogin('', 'secret123')
    expect(errors.email).toBe(emailRequired)
  })

  it('returns emailRequired when email contains only spaces', () => {
    const errors = validateLogin('   ', 'secret123')
    expect(errors.email).toBe(emailRequired)
  })

  it('returns passwordRequired when password is empty', () => {
    const errors = validateLogin('user@example.com', '')
    expect(errors.password).toBe(passwordRequired)
  })

  it('returns passwordRequired when password contains only spaces', () => {
    const errors = validateLogin('user@example.com', '   ')
    expect(errors.password).toBe(passwordRequired)
  })

  it('accepts an e-mail of 254 characters and a password of 128 characters', () => {
    const errors = validateLogin('a'.repeat(254), 'p'.repeat(128))
    expect(errors).toEqual({})
  })

  it('returns emailTooLong when the e-mail has 255 characters', () => {
    const errors = validateLogin('a'.repeat(255), 'secret123')
    expect(errors.email).toBe(emailTooLong)
  })

  it('returns passwordTooLong when the password has 129 characters', () => {
    const errors = validateLogin('user@example.com', 'p'.repeat(129))
    expect(errors.password).toBe(passwordTooLong)
  })

  it('returns both required messages when both values are empty or spaces', () => {
    const errors = validateLogin('   ', '')
    expect(errors.email).toBe(emailRequired)
    expect(errors.password).toBe(passwordRequired)
  })
})
