import { useState } from 'react'
import {
  closeHelp,
  creatorLine,
  hintHeading,
  lastStageLabel,
  licenceLabel,
  maskedNameCaption,
  photoAlt,
  photoCaption,
  photoSourceCaption,
  progressLabel,
  rightsHolderLine,
  timeLeft,
} from '../helpers/helpMessage'
import { helpStageSeconds, type HelpStage } from '../hooks/useHelpTimer'
import type { HelpPhoto, TaskHelp } from '../types/help'
import Button from './button'

type Props = {
  help: TaskHelp
  stage: HelpStage
  secondsLeft: number
  onClose: () => void
}

function ExternalLink({ href, children }: { href: string; children: string }) {
  return (
    <a href={href} target="_blank" rel="noopener noreferrer" className="underline">
      {children}
    </a>
  )
}

function PhotoCredit({ photo }: { photo: HelpPhoto }) {
  return (
    <figcaption className="text-sm">
      <p>{photoCaption(photo.datasetName)}</p>
      {photo.creator && <p>{creatorLine(photo.creator)}</p>}
      {photo.rightsHolder && <p>{rightsHolderLine(photo.rightsHolder)}</p>}
      <p>
        {licenceLabel}{' '}
        {photo.licenseUrl ? <ExternalLink href={photo.licenseUrl}>{photo.license}</ExternalLink> : photo.license}
      </p>
      {photo.sourceUrl && (
        <p>
          <ExternalLink href={photo.sourceUrl}>{photoSourceCaption}</ExternalLink>
        </p>
      )}
    </figcaption>
  )
}

function Photo({ photo, onError }: { photo: HelpPhoto; onError: () => void }) {
  return (
    <figure className="my-2">
      <img src={photo.url} alt={photoAlt} onError={onError} className="max-h-64 rounded" />
      <PhotoCredit photo={photo} />
    </figure>
  )
}

function FirstStage({ help }: { help: TaskHelp }) {
  const { text, maskedName } = help.firstStage

  return (
    <div>
      <p>{text}</p>
      {maskedName && (
        <p className="mt-2">
          <span className="block text-sm">{maskedNameCaption}</span>
          <span className="font-mono text-lg tracking-wider">{maskedName}</span>
        </p>
      )}
    </div>
  )
}

function SecondStage({ help }: { help: TaskHelp }) {
  return (
    <div>
      <p className="mb-1 font-semibold">{lastStageLabel}</p>
      <dl>
        {help.secondStage.map((line) => (
          <div key={line.label} className="flex flex-wrap gap-x-2">
            <dt className="font-semibold">{line.label}</dt>
            <dd>{line.value}</dd>
          </div>
        ))}
      </dl>
    </div>
  )
}

function Countdown({ secondsLeft }: { secondsLeft: number }) {
  return (
    <>
      <p className="mt-2 text-sm">{timeLeft(secondsLeft)}</p>
      <div
        role="progressbar"
        aria-label={progressLabel}
        aria-valuemin={0}
        aria-valuemax={helpStageSeconds}
        aria-valuenow={secondsLeft}
        className="mb-2 h-2 w-full rounded bg-gray-200"
      >
        <div className="h-2 rounded bg-brand" style={{ width: `${(secondsLeft / helpStageSeconds) * 100}%` }} />
      </div>
    </>
  )
}

export default function HintCard({ help, stage, secondsLeft, onClose }: Props) {
  const photo = help.firstStage.photo
  // A photo that cannot be loaded is dropped, so the text hint stays
  const [photoFailed, setPhotoFailed] = useState(false)

  return (
    <section aria-labelledby="hint-title" className="mb-4 rounded-lg border border-accent bg-white p-4">
      <h3 id="hint-title" className="mb-2 text-lg font-semibold">
        {hintHeading}
      </h3>
      {stage === 'first' ? <FirstStage help={help} /> : <SecondStage help={help} />}
      {photo && !photoFailed && <Photo photo={photo} onError={() => setPhotoFailed(true)} />}
      {stage === 'first' && <Countdown secondsLeft={secondsLeft} />}
      <Button type="button" variant="secondary" onClick={onClose}>
        {closeHelp}
      </Button>
    </section>
  )
}
