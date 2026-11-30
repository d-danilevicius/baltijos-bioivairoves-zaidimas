export interface HelpPhoto {
  url: string
  datasetName: string | null
  license: string
  sourceUrl: string | null
  creator: string | null
  rightsHolder: string | null
  licenseUrl: string | null
}

export interface HelpFirstStage {
  text: string
  maskedName: string | null
  photo: HelpPhoto | null
}

export interface HelpLine {
  label: string
  value: string
}

export interface TaskHelp {
  firstStage: HelpFirstStage
  secondStage: HelpLine[]
}
