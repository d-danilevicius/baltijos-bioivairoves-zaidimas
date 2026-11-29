import { emailRequired, emailTooLong, passwordRequired, passwordTooLong } from './loginMessage'

const maxEmailLength = 254
const maxPasswordLength = 128

export interface LoginFieldErrors {
  email?: string
  password?: string
}

export function validateLogin(email: string, password: string): LoginFieldErrors {
  const errors: LoginFieldErrors = {}

  if (email.trim() === '') {
    errors.email = emailRequired
  } else if (email.length > maxEmailLength) {
    errors.email = emailTooLong
  }

  if (password.trim() === '') {
    errors.password = passwordRequired
  } else if (password.length > maxPasswordLength) {
    errors.password = passwordTooLong
  }

  return errors
}
