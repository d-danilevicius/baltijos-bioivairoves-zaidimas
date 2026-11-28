import { render, screen } from '@testing-library/react'
import ObservationCard from '../components/observationCard'
import {
  coordinatesCaption,
  datasetCaption,
  gbifRecordCaption,
  hiddenCoordinatesNote,
  licenceCaption,
  placeCaption,
} from '../helpers/taskScreenMessage'
import type { ObservationCard as ObservationCardData } from '../types/studentTaskDetails'

const card: ObservationCardData = {
  label: 'Patvirtintas GBIF stebėjimas',
  datasetName: 'iNaturalist',
  license: 'CC_BY_4_0',
  gbifUrl: 'https://www.gbif.org/occurrence/4242',
  locality: 'Verkių regioninis parkas',
  latitude: 55.123456,
  longitude: 24.654321,
  coordinatesHidden: false,
}

describe('ObservationCard', () => {
  it('shows the label, the place and the coordinates', () => {
    render(<ObservationCard card={card} />)

    expect(screen.getByText('Patvirtintas GBIF stebėjimas')).toBeInTheDocument()
    expect(screen.getByText(placeCaption)).toBeInTheDocument()
    expect(screen.getByText('Verkių regioninis parkas')).toBeInTheDocument()
    expect(screen.getByText(coordinatesCaption)).toBeInTheDocument()
    expect(screen.getByText('55.123456, 24.654321')).toBeInTheDocument()
  })

  it('does not show the dataset, the licence and the GBIF link; they are in the source block', () => {
    render(<ObservationCard card={card} />)

    expect(screen.queryByText(datasetCaption)).not.toBeInTheDocument()
    expect(screen.queryByText(licenceCaption)).not.toBeInTheDocument()
    expect(screen.queryByText(gbifRecordCaption)).not.toBeInTheDocument()
  })

  it('shows the note instead of the coordinates of a protected species', () => {
    render(<ObservationCard card={{ ...card, latitude: undefined, longitude: undefined, coordinatesHidden: true }} />)

    expect(screen.getByText(hiddenCoordinatesNote)).toBeInTheDocument()
    expect(screen.queryByText(coordinatesCaption)).not.toBeInTheDocument()
  })
})
