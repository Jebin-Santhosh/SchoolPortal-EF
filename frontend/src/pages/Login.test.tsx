import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import Login from './Login'
import { useAuth } from '../auth/AuthContext'
import { apiError } from '../test/apiError'

jest.mock('../auth/AuthContext', () => ({ useAuth: jest.fn() }))

const auth = jest.mocked(useAuth)
const login = jest.fn()

function renderLogin() {
  auth.mockReturnValue({ user: null, ready: true, login, logout: jest.fn() })
  render(
    <MemoryRouter initialEntries={['/login']}>
      <Routes>
        <Route path="/login" element={<Login />} />
        <Route path="/marks" element={<h1>Marks page</h1>} />
        <Route path="/admin" element={<h1>Admin page</h1>} />
      </Routes>
    </MemoryRouter>
  )
}

async function signIn(email: string, password: string) {
  const user = userEvent.setup()
  await user.type(screen.getByLabelText('Email'), email)
  await user.type(screen.getByLabelText('Password'), password)
  await user.click(screen.getByRole('button', { name: 'Sign in' }))
}

beforeEach(() => login.mockReset())

describe('Login page', () => {
  it('sends a Teacher to the marks page', async () => {
    login.mockResolvedValue({ userId: 4, fullName: 'Anitha', designation: 'Teacher' })
    renderLogin()

    await signIn('anitha@school.com', 'teach123')

    expect(await screen.findByRole('heading', { name: 'Marks page' })).toBeInTheDocument()
    expect(login).toHaveBeenCalledWith('anitha@school.com', 'teach123')
  })

  it('sends an Admin to the approvals page', async () => {
    login.mockResolvedValue({ userId: 1, fullName: 'Admin', designation: 'Admin' })
    renderLogin()

    await signIn('admin@school.com', 'secret-password')

    expect(await screen.findByRole('heading', { name: 'Admin page' })).toBeInTheDocument()
  })

  it('shows the API message for wrong credentials', async () => {
    login.mockRejectedValue(apiError(401, 'Invalid email or password'))
    renderLogin()

    await signIn('anitha@school.com', 'wrong')

    expect(await screen.findByRole('alert')).toHaveTextContent('Invalid email or password')
  })

  it('shows the approval message for a pending teacher', async () => {
    login.mockRejectedValue(apiError(403, 'Your teacher account is awaiting admin approval'))
    renderLogin()

    await signIn('priya@school.com', 'teach123')

    expect(await screen.findByRole('alert')).toHaveTextContent('awaiting admin approval')
  })

  it('keeps Sign in disabled until both fields are filled', () => {
    renderLogin()

    expect(screen.getByRole('button', { name: 'Sign in' })).toBeDisabled()
  })
})
