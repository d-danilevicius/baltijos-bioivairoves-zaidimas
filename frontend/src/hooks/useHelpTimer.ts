import { useCallback, useEffect, useState } from 'react'

export const helpStageSeconds = 60

export type HelpStage = 'first' | 'second'

// FR-060: the first stage lasts 60 seconds, then the second stage stays until the student leaves the task. Closing
// the card does not stop the time. The time is taken from the clock, so a tab in the background does not delay it.
export function useHelpTimer() {
  const [startedAt, setStartedAt] = useState<number | null>(null)
  const [now, setNow] = useState(0)
  const [open, setOpen] = useState(false)

  const elapsed = startedAt === null ? 0 : Math.floor((now - startedAt) / 1000)
  const stage: HelpStage = elapsed < helpStageSeconds ? 'first' : 'second'

  useEffect(() => {
    if (startedAt === null || stage === 'second') return
    const id = setInterval(() => setNow(Date.now()), 1000)
    return () => clearInterval(id)
  }, [startedAt, stage])

  // The time starts once; pressing the button again only shows the card
  const show = useCallback(() => {
    if (startedAt === null) {
      const current = Date.now()
      setStartedAt(current)
      setNow(current)
    }
    setOpen(true)
  }, [startedAt])

  const close = useCallback(() => setOpen(false), [])

  return { open, stage, secondsLeft: Math.max(0, helpStageSeconds - elapsed), show, close }
}
