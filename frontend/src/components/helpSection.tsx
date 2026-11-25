import { useEffect, useState } from 'react'
import { getTaskHelp } from '../api/studentTaskApi'
import { helpButton, helpError } from '../helpers/helpMessage'
import { HttpStatus } from '../helpers/httpStatus'
import { useHelpTimer } from '../hooks/useHelpTimer'
import type { TaskHelp } from '../types/help'
import type { RejectedStatus } from './answerForm'
import Button from './button'
import HintCard from './hintCard'

type Props = {
  taskId: string
  onRejected: (status: RejectedStatus) => void
  onHelpChange?: (help: TaskHelp | null) => void
}

// FR-060: the help is requested only when the student presses the button; the answer form is not touched
export default function HelpSection({ taskId, onRejected, onHelpChange }: Props) {
  const [help, setHelp] = useState<TaskHelp | null>(null)
  const [loading, setLoading] = useState(false)
  const [failed, setFailed] = useState(false)
  const timer = useHelpTimer()
  const { open, stage } = timer

  useEffect(() => {
    onHelpChange?.(open ? help : null)
  }, [open, help, onHelpChange])

  // The help is requested once; later presses only show the card again
  async function requestHelp() {
    if (help) {
      timer.show()
      return
    }
    setLoading(true)
    setFailed(false)
    const res = await getTaskHelp(taskId)
    setLoading(false)
    if (res.status === HttpStatus.Ok) {
      setHelp(res.body)
      timer.show()
    } else if (
      res.status === HttpStatus.Unauthorized ||
      res.status === HttpStatus.Forbidden ||
      res.status === HttpStatus.NotFound
    ) {
      onRejected(res.status)
    } else {
      setFailed(true)
    }
  }

  return (
    <div className="mb-4">
      {open && help && (
        <HintCard help={help} stage={stage} secondsLeft={timer.secondsLeft} onClose={timer.close} />
      )}
      {failed && (
        <p role="alert" className="mb-2">
          {helpError}
        </p>
      )}
      {!open && (
        <Button type="button" variant="secondary" disabled={loading} onClick={() => void requestHelp()}>
          {helpButton}
        </Button>
      )}
    </div>
  )
}
