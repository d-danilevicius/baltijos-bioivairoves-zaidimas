import { coordinatesCaption, hiddenCoordinatesNote, placeCaption } from '../helpers/taskScreenMessage'
import type { ObservationCard as ObservationCardData } from '../types/studentTaskDetails'
import CardRow from './cardRow'

type Props = {
  card: ObservationCardData
}

// The dataset, the licence and the link are in the source block
export default function ObservationCard({ card }: Props) {
  const coordinates =
    !card.coordinatesHidden && card.latitude !== undefined && card.longitude !== undefined
      ? `${card.latitude}, ${card.longitude}`
      : null

  return (
    <section aria-labelledby="observation-card-title" className="mb-4 rounded-lg border border-brand p-4">
      <h2 id="observation-card-title" className="mb-2 text-lg font-semibold">
        {card.label}
      </h2>
      <dl>
        <CardRow caption={placeCaption} value={card.locality} />
        <CardRow caption={coordinatesCaption} value={coordinates} />
      </dl>
      {card.coordinatesHidden && <p className="mt-1">{hiddenCoordinatesNote}</p>}
    </section>
  )
}
