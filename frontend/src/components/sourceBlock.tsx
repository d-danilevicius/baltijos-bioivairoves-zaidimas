import { photoSourceCaption, sourceBlockTitle } from '../helpers/helpMessage'
import { datasetCaption, gbifRecordCaption, licenceCaption } from '../helpers/taskScreenMessage'
import type { ObservationCard } from '../types/studentTaskDetails'
import CardRow from './cardRow'

type Props = {
  card: ObservationCard
  photoSourceUrl: string | null
}

function ExternalLink({ href, children }: { href: string; children: string }) {
  return (
    <a href={href} target="_blank" rel="noopener noreferrer" className="text-brand underline">
      {children}
    </a>
  )
}

// FR-063: the source of the observation and of the photo, closed until the student opens it
export default function SourceBlock({ card, photoSourceUrl }: Props) {
  return (
    <details className="mb-4 rounded border border-brand p-2">
      <summary className="cursor-pointer font-semibold">{sourceBlockTitle}</summary>
      <dl className="mt-2">
        <CardRow caption={datasetCaption} value={card.datasetName} />
        <CardRow caption={licenceCaption} value={card.license} />
      </dl>
      <p className="mt-2">
        <ExternalLink href={card.gbifUrl}>{gbifRecordCaption}</ExternalLink>
      </p>
      {photoSourceUrl && (
        <p className="mt-1">
          <ExternalLink href={photoSourceUrl}>{photoSourceCaption}</ExternalLink>
        </p>
      )}
    </details>
  )
}
