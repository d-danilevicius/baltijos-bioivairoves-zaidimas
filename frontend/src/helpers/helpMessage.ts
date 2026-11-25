export const helpButton = 'Gauti pagalbą'
export const closeHelp = 'Uždaryti pagalbą'
export const helpError = 'Nepavyko gauti pagalbos. Bandykite dar kartą.'

export const hintHeading = 'Užuomina'
export const lastStageLabel = 'Paskutinė užuomina'
export const maskedNameCaption = 'Rūšies pavadinimas su paslėptomis raidėmis'
export const photoAlt = 'Gamtos stebėjimo nuotrauka'
export const progressLabel = 'Likęs pagalbos laikas'

export const sourceBlockTitle = 'Šaltinis ir licencija'
export const photoSourceCaption = 'Nuotraukos šaltinis'

export const timeLeft = (seconds: number) => `Liko ${seconds} s`

export const photoCaption = (datasetName: string | null, license: string) =>
  datasetName ? `Nuotrauka: ${datasetName}, licencija ${license}` : `Nuotrauka, licencija ${license}`
