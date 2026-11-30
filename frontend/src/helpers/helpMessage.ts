export const helpButton = 'Pagalba'
export const closeHelp = 'Uždaryti pagalbą'
export const helpError = 'Nepavyko gauti užuominos. Bandykite dar kartą.'

export const hintHeading = 'Užuomina'
export const lastStageLabel = 'Paskutinė užuomina'
export const maskedNameCaption = 'Rūšies pavadinimas su paslėptomis raidėmis'
export const photoAlt = 'Gamtos stebėjimo nuotrauka'
export const progressLabel = 'Likęs pagalbos laikas'

export const sourceBlockTitle = 'Šaltinis ir licencija'
export const photoSourceCaption = 'Nuotraukos šaltinis'

export const timeLeft = (seconds: number) => `Liko ${seconds} s`

export const photoCaption = (datasetName: string | null) =>
  datasetName ? `Nuotrauka: ${datasetName}` : 'Nuotrauka'
export const creatorLine = (creator: string) => `Autorius: ${creator}`
export const rightsHolderLine = (rightsHolder: string) => `Teisių turėtojas: ${rightsHolder}`
export const licenceLabel = 'Licencija:'
