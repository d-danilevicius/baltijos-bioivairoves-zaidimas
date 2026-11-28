import { act, fireEvent, render, screen } from '@testing-library/react'
import { getTaskHelp } from '../api/studentTaskApi'
import HelpSection from '../components/helpSection'
import { closeHelp, helpButton, helpError, hintHeading, lastStageLabel, timeLeft } from '../helpers/helpMessage'
import { HttpStatus } from '../helpers/httpStatus'
import type { TaskHelp } from '../types/help'

vi.mock('../api/studentTaskApi', () => ({ getTaskHelp: vi.fn() }))

const help: TaskHelp = {
  firstStage: { text: 'Pirma užuomina', maskedName: null, photo: null },
  secondStage: [{ label: 'Šeima', value: 'Paridae' }],
}

async function pressHelp() {
  await act(async () => {
    fireEvent.click(screen.getByRole('button', { name: helpButton }))
  })
}

async function advance(seconds: number) {
  await act(async () => {
    vi.advanceTimersByTime(seconds * 1000)
  })
}

describe('HelpSection', () => {
  beforeEach(() => {
    vi.useFakeTimers()
    vi.mocked(getTaskHelp).mockReset()
  })

  afterEach(() => {
    vi.useRealTimers()
  })

  it('shows the help button and no hint at the start', () => {
    render(<HelpSection taskId="task-1" onRejected={vi.fn()} />)

    expect(screen.getByRole('button', { name: helpButton })).toBeEnabled()
    expect(screen.queryByRole('heading', { name: hintHeading })).not.toBeInTheDocument()
    expect(getTaskHelp).not.toHaveBeenCalled()
  })

  it('asks the server for the help of the task and shows the first stage', async () => {
    vi.mocked(getTaskHelp).mockResolvedValue({ status: HttpStatus.Ok, body: help })
    render(<HelpSection taskId="task-1" onRejected={vi.fn()} />)

    await pressHelp()

    expect(getTaskHelp).toHaveBeenCalledWith('task-1')
    expect(screen.getByRole('heading', { name: hintHeading })).toBeInTheDocument()
    expect(screen.getByText('Pirma užuomina')).toBeInTheDocument()
    expect(screen.queryByText(lastStageLabel)).not.toBeInTheDocument()
  })

  it('disables the button while the help is loading', async () => {
    vi.mocked(getTaskHelp).mockReturnValue(new Promise(() => {}))
    render(<HelpSection taskId="task-1" onRejected={vi.fn()} />)

    await pressHelp()

    expect(screen.getByRole('button', { name: helpButton })).toBeDisabled()
  })

  it('shows the second stage after sixty seconds', async () => {
    vi.mocked(getTaskHelp).mockResolvedValue({ status: HttpStatus.Ok, body: help })
    render(<HelpSection taskId="task-1" onRejected={vi.fn()} />)
    await pressHelp()

    await advance(60)

    expect(screen.getByText(lastStageLabel)).toBeInTheDocument()
    expect(screen.getByText('Paridae')).toBeInTheDocument()
  })

  it('keeps the second stage open without a time limit', async () => {
    vi.mocked(getTaskHelp).mockResolvedValue({ status: HttpStatus.Ok, body: help })
    render(<HelpSection taskId="task-1" onRejected={vi.fn()} />)
    await pressHelp()

    await advance(600)

    expect(screen.getByRole('heading', { name: hintHeading })).toBeInTheDocument()
    expect(screen.getByText(lastStageLabel)).toBeInTheDocument()
    expect(screen.queryByRole('progressbar')).not.toBeInTheDocument()
  })

  it('hides the hint when it is closed and shows it again without a new request', async () => {
    vi.mocked(getTaskHelp).mockResolvedValue({ status: HttpStatus.Ok, body: help })
    render(<HelpSection taskId="task-1" onRejected={vi.fn()} />)
    await pressHelp()

    fireEvent.click(screen.getByRole('button', { name: closeHelp }))

    expect(screen.queryByRole('heading', { name: hintHeading })).not.toBeInTheDocument()
    await pressHelp()
    expect(screen.getByRole('heading', { name: hintHeading })).toBeInTheDocument()
    expect(getTaskHelp).toHaveBeenCalledTimes(1)
  })

  it('shows the remaining time when the hint is opened again in the first stage', async () => {
    vi.mocked(getTaskHelp).mockResolvedValue({ status: HttpStatus.Ok, body: help })
    render(<HelpSection taskId="task-1" onRejected={vi.fn()} />)
    await pressHelp()
    fireEvent.click(screen.getByRole('button', { name: closeHelp }))

    await advance(20)
    await pressHelp()

    expect(screen.getByText(timeLeft(40))).toBeInTheDocument()
    expect(screen.getByText('Pirma užuomina')).toBeInTheDocument()
  })

  it('shows the second stage when the hint is opened again after sixty seconds', async () => {
    vi.mocked(getTaskHelp).mockResolvedValue({ status: HttpStatus.Ok, body: help })
    render(<HelpSection taskId="task-1" onRejected={vi.fn()} />)
    await pressHelp()
    fireEvent.click(screen.getByRole('button', { name: closeHelp }))

    await advance(90)
    await pressHelp()

    expect(screen.getByText(lastStageLabel)).toBeInTheDocument()
    expect(screen.getByText('Paridae')).toBeInTheDocument()
  })

  it('shows an error and keeps the button when the server fails', async () => {
    vi.mocked(getTaskHelp).mockResolvedValue({ status: 'server', message: 'x' })
    render(<HelpSection taskId="task-1" onRejected={vi.fn()} />)

    await pressHelp()

    expect(screen.getByRole('alert')).toHaveTextContent(helpError)
    expect(screen.queryByRole('heading', { name: hintHeading })).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: helpButton })).toBeEnabled()
  })

  it.each([HttpStatus.Unauthorized, HttpStatus.Forbidden, HttpStatus.NotFound])(
    'passes the status %s to the page',
    async (status) => {
      vi.mocked(getTaskHelp).mockResolvedValue({ status } as never)
      const onRejected = vi.fn()
      render(<HelpSection taskId="task-1" onRejected={onRejected} />)

      await pressHelp()

      expect(onRejected).toHaveBeenCalledWith(status)
      expect(screen.queryByRole('heading', { name: hintHeading })).not.toBeInTheDocument()
    },
  )
})
