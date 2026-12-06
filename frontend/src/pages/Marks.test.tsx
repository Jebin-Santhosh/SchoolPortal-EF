import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import Marks from './Marks'
import { useAuth } from '../auth/AuthContext'
import { marksService } from '../services/marksService'
import { apiError } from '../test/apiError'
import type { Mark, Role } from '../types'

jest.mock('../auth/AuthContext', () => ({ useAuth: jest.fn() }))
jest.mock('../services/marksService')

const auth = jest.mocked(useAuth)
const svc = jest.mocked(marksService)

const rows: Mark[] = [
  { markId: 1, studentId: 2, studentName: 'Ravi Student', subjectId: 1, subjectName: 'Mathematics', score: 95, enteredBy: 4, updatedAt: '2026-12-04T11:13:00Z' }
]

function renderAs(role: Role) {
  auth.mockReturnValue({ user: { userId: 1, fullName: 'Test User', designation: role }, ready: true, login: jest.fn(), logout: jest.fn() })
  return render(<MemoryRouter><Marks /></MemoryRouter>)
}

beforeEach(() => {
  jest.resetAllMocks()
  svc.getAll.mockResolvedValue(rows)
  svc.getStudents.mockResolvedValue([{ userId: 2, fullName: 'Ravi Student' }])
  svc.getSubjects.mockResolvedValue([{ subjectId: 1, subjectName: 'Mathematics' }])
})

describe('Marks page', () => {
  it('shows Add, Edit and Delete to a Teacher', async () => {
    renderAs('Teacher')

    expect(await screen.findByText('Ravi Student')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: '+ Add mark' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Edit' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Delete' })).toBeInTheDocument()
    expect(svc.getStudents).toHaveBeenCalled()
  })

  it('shows marks to a Student but no Add, Edit or Delete', async () => {
    renderAs('Student')

    expect(await screen.findByText('Ravi Student')).toBeInTheDocument()
    expect(screen.getByText('You have read-only access to marks.')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: '+ Add mark' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Edit' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Delete' })).not.toBeInTheDocument()
    expect(svc.getStudents).not.toHaveBeenCalled()
  })

  it('shows an error when marks fail to load', async () => {
    svc.getAll.mockRejectedValue(apiError(500))
    renderAs('Student')

    expect(await screen.findByRole('alert')).toHaveTextContent('Could not load marks')
  })

  it('shows the API message when a duplicate mark is saved', async () => {
    svc.add.mockRejectedValue(apiError(409, 'This student already has a mark for this subject'))
    const user = userEvent.setup()
    renderAs('Teacher')

    await user.click(await screen.findByRole('button', { name: '+ Add mark' }))
    await screen.findByRole('option', { name: 'Ravi Student' })
    await user.selectOptions(screen.getByLabelText('Student'), 'Ravi Student')
    await user.selectOptions(screen.getByLabelText('Subject'), 'Mathematics')
    await user.clear(screen.getByLabelText('Score (0–100)'))
    await user.type(screen.getByLabelText('Score (0–100)'), '80')
    await user.click(screen.getByRole('button', { name: 'Save' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('already has a mark')
    expect(svc.add).toHaveBeenCalledWith({ studentId: 2, subjectId: 1, score: 80 })
  })

  it('keeps Save disabled for a score above 100', async () => {
    const user = userEvent.setup()
    renderAs('Teacher')

    await user.click(await screen.findByRole('button', { name: '+ Add mark' }))
    await screen.findByRole('option', { name: 'Ravi Student' })
    await user.selectOptions(screen.getByLabelText('Student'), 'Ravi Student')
    await user.selectOptions(screen.getByLabelText('Subject'), 'Mathematics')
    await user.clear(screen.getByLabelText('Score (0–100)'))
    await user.type(screen.getByLabelText('Score (0–100)'), '150')

    expect(screen.getByRole('button', { name: 'Save' })).toBeDisabled()
  })

  it('deletes after confirmation and reloads the list', async () => {
    jest.spyOn(window, 'confirm').mockReturnValue(true)
    svc.remove.mockResolvedValue(undefined)
    const user = userEvent.setup()
    renderAs('Teacher')

    const row = (await screen.findByText('Ravi Student')).closest('tr')!
    await user.click(within(row).getByRole('button', { name: 'Delete' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Mark deleted')
    expect(svc.remove).toHaveBeenCalledWith(1)
    expect(svc.getAll).toHaveBeenCalledTimes(2)
  })
})
