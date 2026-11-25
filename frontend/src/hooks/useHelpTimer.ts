import { useCallback, useEffect, useState } from 'react'

export const helpStageSeconds = 60

export type HelpStage = 'hidden' | 'first' | 'second'

const totalSeconds = helpStageSeconds * 2

// FR-060: 60 seconds of the first stage, then 60 seconds of the second one. The time is taken from the clock,
// so a tab in the background does not delay the end.
export function useHelpTimer() {
  const [startedAt, setStartedAt] = useState<number | null>(null)
  const [now, setNow] = useState(0)

  useEffect(() => {
    if (startedAt === null) return
    const id = setInterval(() => {
      const current = Date.now()
      if ((current - startedAt) / 1000 >= totalSeconds) setStartedAt(null)
      else setNow(current)
    }, 1000)
    return () => clearInterval(id)
  }, [startedAt])

  const start = useCallback(() => {
    if (startedAt !== null) return
    const current = Date.now()
    setStartedAt(current)
    setNow(current)
  }, [startedAt])

  const close = useCallback(() => setStartedAt(null), [])

  const elapsed = startedAt === null ? 0 : Math.floor((now - startedAt) / 1000)
  const stage: HelpStage = startedAt === null ? 'hidden' : elapsed < helpStageSeconds ? 'first' : 'second'
  const secondsLeft = stage === 'first' ? helpStageSeconds - elapsed : totalSeconds - elapsed

  return { stage, secondsLeft, start, close }
}
