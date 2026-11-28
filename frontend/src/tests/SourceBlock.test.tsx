import { render, screen } from '@testing-library/react'
import SourceBlock from '../components/sourceBlock'
import { photoSourceCaption, sourceBlockTitle } from '../helpers/helpMessage'
import { datasetCaption, gbifRecordCaption, licenceCaption } from '../helpers/taskScreenMessage'
import type { ObservationCard } from '../types/studentTaskDetails'

const card: ObservationCard = {
  label: 'Patvirtintas GBIF stebėjimas',
  datasetName: 'iNaturalist',
  license: 'CC_BY_4_0',
  gbifUrl: 'https://www.gbif.org/occurrence/4242',
  locality: 'Verkių regioninis parkas',
  latitude: 55.1,
  longitude: 24.6,
  coordinatesHidden: false,
}

describe('SourceBlock', () => {
  it('is collapsed by default', () => {
    const { container } = render(<SourceBlock card={card} photoSourceUrl={null} />)

    expect(screen.getByText(sourceBlockTitle)).toBeInTheDocument()
    expect(container.querySelector('details')).not.toHaveAttribute('open')
  })

  it('contains the dataset, the licence and the link to the GBIF record', () => {
    render(<SourceBlock card={card} photoSourceUrl={null} />)

    expect(screen.getByText(datasetCaption)).toBeInTheDocument()
    expect(screen.getByText('iNaturalist')).toBeInTheDocument()
    expect(screen.getByText(licenceCaption)).toBeInTheDocument()
    expect(screen.getByText('CC_BY_4_0')).toBeInTheDocument()
    const link = screen.getByRole('link', { name: gbifRecordCaption, hidden: true })
    expect(link).toHaveAttribute('href', 'https://www.gbif.org/occurrence/4242')
    expect(link).toHaveAttribute('target', '_blank')
    expect(link).toHaveAttribute('rel', expect.stringContaining('noopener'))
  })

  it('contains the link to the source page of the photo when there is a photo', () => {
    render(<SourceBlock card={card} photoSourceUrl="https://example.org/photos/1" />)

    const link = screen.getByRole('link', { name: photoSourceCaption, hidden: true })
    expect(link).toHaveAttribute('href', 'https://example.org/photos/1')
    expect(link).toHaveAttribute('rel', expect.stringContaining('noopener'))
  })

  it('has no link to the source page of a photo when there is no photo', () => {
    render(<SourceBlock card={card} photoSourceUrl={null} />)

    expect(screen.queryByText(photoSourceCaption)).not.toBeInTheDocument()
  })

  it('leaves out the dataset and the licence when GBIF did not give them', () => {
    render(<SourceBlock card={{ ...card, datasetName: null, license: null }} photoSourceUrl={null} />)

    expect(screen.queryByText(datasetCaption)).not.toBeInTheDocument()
    expect(screen.queryByText(licenceCaption)).not.toBeInTheDocument()
  })
})
