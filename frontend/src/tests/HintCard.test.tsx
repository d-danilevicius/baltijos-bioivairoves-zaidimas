import { fireEvent, render, screen } from '@testing-library/react'
import HintCard from '../components/hintCard'
import { closeHelp, hintHeading, lastStageLabel, maskedNameCaption, photoAlt, timeLeft } from '../helpers/helpMessage'
import type { TaskHelp } from '../types/help'

const help: TaskHelp = {
  firstStage: {
    text: 'Pažiūrėk į užuominą ir pagalvok, kokiai grupei priklauso ši rūšis.',
    maskedName: 'D_dž_oj_ z_lė',
    photo: {
      url: 'https://photos.example.org/photos/1.jpg',
      datasetName: 'iNaturalist',
      license: 'CC BY-NC 4.0',
      sourceUrl: 'https://example.org/photos/1',
    },
  },
  secondStage: [
    { label: 'Šeima', value: 'Paridae' },
    { label: 'Vieta', value: 'Verkių regioninis parkas' },
  ],
}

function renderCard(stage: 'first' | 'second' = 'first', secondsLeft = 45, onClose = vi.fn(), data: TaskHelp = help) {
  render(<HintCard help={data} stage={stage} secondsLeft={secondsLeft} onClose={onClose} />)
  return onClose
}

describe('HintCard', () => {
  it('shows the heading, the text, the name with hidden letters and the photo in the first stage', () => {
    renderCard()

    expect(screen.getByRole('heading', { name: hintHeading })).toBeInTheDocument()
    expect(screen.getByText(help.firstStage.text)).toBeInTheDocument()
    expect(screen.getByText(maskedNameCaption)).toBeInTheDocument()
    expect(screen.getByText('D_dž_oj_ z_lė')).toBeInTheDocument()
    expect(screen.getByRole('img', { name: photoAlt })).toHaveAttribute(
      'src',
      'https://photos.example.org/photos/1.jpg',
    )
  })

  it('shows the caption of the photo with the dataset and the licence', () => {
    renderCard()

    expect(screen.getByText('Nuotrauka: iNaturalist, licencija CC BY-NC 4.0')).toBeInTheDocument()
  })

  it('does not name the species in the description of the photo', () => {
    renderCard()

    expect(screen.getByRole('img', { name: photoAlt }).getAttribute('alt')).not.toMatch(/zylė/i)
  })

  it('shows the remaining time as text and as a progress bar', () => {
    renderCard('first', 45)

    expect(screen.getByText(timeLeft(45))).toBeInTheDocument()
    const bar = screen.getByRole('progressbar')
    expect(bar).toHaveAttribute('aria-valuenow', '45')
    expect(bar).toHaveAttribute('aria-valuemax', '60')
  })

  it('shows the lines of the second stage and the label of the last stage', () => {
    renderCard('second', 20)

    expect(screen.getByText(lastStageLabel)).toBeInTheDocument()
    expect(screen.getByText('Šeima')).toBeInTheDocument()
    expect(screen.getByText('Paridae')).toBeInTheDocument()
    expect(screen.getByText('Vieta')).toBeInTheDocument()
    expect(screen.getByText('Verkių regioninis parkas')).toBeInTheDocument()
  })

  it('does not show the time or the progress bar in the second stage', () => {
    renderCard('second', 0)

    expect(screen.queryByRole('progressbar')).not.toBeInTheDocument()
    expect(screen.queryByText(timeLeft(0))).not.toBeInTheDocument()
  })

  it('keeps the photo in the second stage', () => {
    renderCard('second', 0)

    expect(screen.getByRole('img', { name: photoAlt })).toHaveAttribute(
      'src',
      'https://photos.example.org/photos/1.jpg',
    )
  })

  it('does not show the label of the last stage in the first stage', () => {
    renderCard('first')

    expect(screen.queryByText(lastStageLabel)).not.toBeInTheDocument()
  })

  it('shows only the text when the first stage has no name and no photo', () => {
    renderCard('first', 45, vi.fn(), { ...help, firstStage: { text: 'Tik tekstas', maskedName: null, photo: null } })

    expect(screen.getByText('Tik tekstas')).toBeInTheDocument()
    expect(screen.queryByText(maskedNameCaption)).not.toBeInTheDocument()
    expect(screen.queryByRole('img')).not.toBeInTheDocument()
  })

  it('replaces a photo that cannot be loaded with the text hint', () => {
    renderCard()

    fireEvent.error(screen.getByRole('img', { name: photoAlt }))

    expect(screen.queryByRole('img')).not.toBeInTheDocument()
    expect(screen.getByText(help.firstStage.text)).toBeInTheDocument()
  })

  it('calls onClose when the close button is pressed', () => {
    const onClose = renderCard()

    fireEvent.click(screen.getByRole('button', { name: closeHelp }))

    expect(onClose).toHaveBeenCalledTimes(1)
  })
})
