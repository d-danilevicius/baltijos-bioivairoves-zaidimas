import { act, renderHook } from '@testing-library/react'
import { helpStageSeconds, useHelpTimer } from '../hooks/useHelpTimer'

function advance(seconds: number) {
  act(() => {
    vi.advanceTimersByTime(seconds * 1000)
  })
}

describe('useHelpTimer', () => {
  beforeEach(() => {
    vi.useFakeTimers()
  })

  afterEach(() => {
    vi.useRealTimers()
  })

  it('is hidden until the help is started', () => {
    const { result } = renderHook(() => useHelpTimer())

    expect(result.current.stage).toBe('hidden')
  })

  it('starts the first stage of sixty seconds', () => {
    const { result } = renderHook(() => useHelpTimer())

    act(() => result.current.start())

    expect(result.current.stage).toBe('first')
    expect(result.current.secondsLeft).toBe(helpStageSeconds)
    expect(helpStageSeconds).toBe(60)
  })

  it('counts the seconds left down in the first stage', () => {
    const { result } = renderHook(() => useHelpTimer())
    act(() => result.current.start())

    advance(30)

    expect(result.current.stage).toBe('first')
    expect(result.current.secondsLeft).toBe(30)
  })

  it('moves to the second stage after sixty seconds with a new sixty seconds', () => {
    const { result } = renderHook(() => useHelpTimer())
    act(() => result.current.start())

    advance(60)

    expect(result.current.stage).toBe('second')
    expect(result.current.secondsLeft).toBe(60)
  })

  it('is still in the second stage one second before the end', () => {
    const { result } = renderHook(() => useHelpTimer())
    act(() => result.current.start())

    advance(119)

    expect(result.current.stage).toBe('second')
    expect(result.current.secondsLeft).toBe(1)
  })

  it('hides the help after one hundred and twenty seconds', () => {
    const { result } = renderHook(() => useHelpTimer())
    act(() => result.current.start())

    advance(120)

    expect(result.current.stage).toBe('hidden')
  })

  it('hides the help and stops the timer when it is closed', () => {
    const { result } = renderHook(() => useHelpTimer())
    act(() => result.current.start())
    advance(10)

    act(() => result.current.close())

    expect(result.current.stage).toBe('hidden')
    expect(vi.getTimerCount()).toBe(0)
  })

  it('starts the first stage again after the help ended', () => {
    const { result } = renderHook(() => useHelpTimer())
    act(() => result.current.start())
    advance(120)

    act(() => result.current.start())

    expect(result.current.stage).toBe('first')
    expect(result.current.secondsLeft).toBe(60)
  })

  it('does not restart a help that is already running', () => {
    const { result } = renderHook(() => useHelpTimer())
    act(() => result.current.start())
    advance(30)

    act(() => result.current.start())

    expect(result.current.secondsLeft).toBe(30)
  })

  it('calculates the time from the start, so a tab in the background does not delay it', () => {
    const { result } = renderHook(() => useHelpTimer())
    act(() => result.current.start())

    act(() => {
      vi.setSystemTime(Date.now() + 70_000)
      vi.advanceTimersByTime(1000)
    })

    expect(result.current.stage).toBe('second')
  })

  it('removes the timer when the screen is left', () => {
    const { result, unmount } = renderHook(() => useHelpTimer())
    act(() => result.current.start())

    unmount()

    expect(vi.getTimerCount()).toBe(0)
  })
})
