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

  it('is closed until the help is shown', () => {
    const { result } = renderHook(() => useHelpTimer())

    expect(result.current.open).toBe(false)
    expect(vi.getTimerCount()).toBe(0)
  })

  it('opens the first stage of sixty seconds', () => {
    const { result } = renderHook(() => useHelpTimer())

    act(() => result.current.show())

    expect(result.current.open).toBe(true)
    expect(result.current.stage).toBe('first')
    expect(result.current.secondsLeft).toBe(helpStageSeconds)
    expect(helpStageSeconds).toBe(60)
  })

  it('counts the seconds left down in the first stage', () => {
    const { result } = renderHook(() => useHelpTimer())
    act(() => result.current.show())

    advance(30)

    expect(result.current.stage).toBe('first')
    expect(result.current.secondsLeft).toBe(30)
  })

  it('moves to the second stage after sixty seconds', () => {
    const { result } = renderHook(() => useHelpTimer())
    act(() => result.current.show())

    advance(60)

    expect(result.current.stage).toBe('second')
    expect(result.current.secondsLeft).toBe(0)
  })

  it('keeps the second stage open and stops the timer after it is reached', () => {
    const { result } = renderHook(() => useHelpTimer())
    act(() => result.current.show())

    advance(600)

    expect(result.current.open).toBe(true)
    expect(result.current.stage).toBe('second')
    expect(vi.getTimerCount()).toBe(0)
  })

  it('keeps counting while the card is closed', () => {
    const { result } = renderHook(() => useHelpTimer())
    act(() => result.current.show())
    advance(10)

    act(() => result.current.close())
    advance(20)

    expect(result.current.open).toBe(false)
    act(() => result.current.show())
    expect(result.current.secondsLeft).toBe(30)
  })

  it('shows the second stage when the card is opened again after sixty seconds', () => {
    const { result } = renderHook(() => useHelpTimer())
    act(() => result.current.show())
    act(() => result.current.close())

    advance(75)
    act(() => result.current.show())

    expect(result.current.open).toBe(true)
    expect(result.current.stage).toBe('second')
  })

  it('does not restart the time when the card is shown again', () => {
    const { result } = renderHook(() => useHelpTimer())
    act(() => result.current.show())
    advance(30)
    act(() => result.current.close())

    act(() => result.current.show())

    expect(result.current.stage).toBe('first')
    expect(result.current.secondsLeft).toBe(30)
  })

  it('calculates the time from the start, so a tab in the background does not delay it', () => {
    const { result } = renderHook(() => useHelpTimer())
    act(() => result.current.show())

    act(() => {
      vi.setSystemTime(Date.now() + 70_000)
      vi.advanceTimersByTime(1000)
    })

    expect(result.current.stage).toBe('second')
  })

  it('removes the timer when the screen is left', () => {
    const { result, unmount } = renderHook(() => useHelpTimer())
    act(() => result.current.show())

    unmount()

    expect(vi.getTimerCount()).toBe(0)
  })
})
