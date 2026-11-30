import type { InfoSectionContent } from '../components/infoSection'
import { contactEmail } from './siteMessage'

export const privacyTitle = 'Privatumas ir slapukai'

export const privacySections: InfoSectionContent[] = [
  {
    id: 'privacy',
    title: 'Asmens duomenys',
    paragraphs: [
      'Asmens duomenys tvarkomi siekiant užtikrinti svetainės veikimą, paskyrų administravimą, testavimą ir saugumą.',
      'Tvarkomi paskyros duomenys, mokymosi veiklos informacija ir techniniai naudojimosi svetaine duomenys.',
      'Naudojantis žemėlapiais ir peržiūrint nuotraukas, išorinių paslaugų teikėjams gali būti perduodamas jūsų IP adresas.',
      'Naudotojai turi teisę susipažinti su savo asmens duomenimis, prašyti juos ištaisyti, ištrinti ir naudotis kitomis BDAR numatytomis teisėmis.',
      `Privatumo klausimais kreipkitės el. paštu ${contactEmail}.`,
      'Taip pat turite teisę pateikti skundą Valstybinei duomenų apsaugos inspekcijai.',
    ],
  },
  {
    id: 'cookies',
    title: 'Slapukai',
    paragraphs: [
      'BioBaltija svetainėje naudojami tik būtinieji slapukai ir naršyklės saugykla, užtikrinantys tinkamą ir saugų svetainės veikimą.',
      'Slapukus galite valdyti savo naršyklės nustatymuose. Juos išjungus, kai kurios svetainės funkcijos gali neveikti.',
      'Reklamos, analitikos ir naudotojų sekimo slapukų nenaudojame.',
    ],
    details: {
      summary: 'Slapukų paskirtis ir galiojimo trukmė',
      paragraphs: [
        'Prisijungimo slapukas – leidžia likti prisijungus. Galioja iki 15 minučių neveiklumo, daugiausia 2 valandas.',
        'Saugumo slapukas – skirtas saugumui užtikrinti. Galioja, kol uždaroma naršyklė.',
        'Naršyklės laikinoji atmintis – skirta pranešti apie sesijos pabaigą. Išvaloma uždarius kortelę.',
      ],
    },
  },
]
