import type { InfoSectionContent } from '../components/infoSection'
import { contactEmail } from './siteMessage'

export const aboutTitle = 'BioBaltija'
export const aboutTagline = 'Pažink Lietuvos gamtą žaisdamas.'

export const aboutSections: InfoSectionContent[] = [
  {
    id: 'about',
    title: 'Apie BioBaltija',
    paragraphs: [
      'BioBaltija – edukacinis žaidimas, skirtas Lietuvos biologinės įvairovės pažinimui. Žaidimas skatina domėtis gamta, pažinti įvairias rūšis ir gilinti žinias atliekant interaktyvias užduotis.',
      'Projektas skirtas mokykloms, gamtos centrams ir visiems, besidomintiems Lietuvos gamta.',
      'BioBaltija kuriamas kaip nekomercinis studentiškas projektas „Baltijos biologinės įvairovės žaidimas“.',
    ],
  },
  {
    id: 'trial',
    title: 'Bandomoji versija (BETA)',
    paragraphs: [
      'Projektas šiuo metu kuriamas ir testuojamas. Galimi veikimo sutrikimai, turinio ir funkcionalumo pakeitimai.',
    ],
  },
  {
    id: 'data-sources',
    title: 'Duomenų šaltiniai',
    paragraphs: [
      'Biologinės įvairovės duomenys – GBIF.',
      'Žemėlapiai – © OpenStreetMap contributors.',
      'Duomenys, nuotraukos ir trečiųjų šalių programinė įranga naudojami pagal jiems taikomas licencijas.',
    ],
    links: [
      { text: 'GBIF', href: 'https://www.gbif.org/' },
      { text: 'OpenStreetMap autorių teisės', href: 'https://www.openstreetmap.org/copyright' },
      { text: 'Trečiųjų šalių programinės įrangos licencijos', href: '/THIRD_PARTY_NOTICES.txt' },
    ],
  },
  {
    id: 'copyright',
    title: 'Autorių teisės',
    paragraphs: [
      'Originalus projekto turinys, dizainas ir programinis kodas yra saugomi autorių teisių. Trečiųjų šalių turiniui taikomos atitinkamos licencijos.',
    ],
  },
  {
    id: 'contacts',
    title: 'Kontaktai',
    paragraphs: ['Turite klausimų, pasiūlymų ar pastebėjote klaidą?', 'Susisiekite el. paštu:'],
    links: [{ text: contactEmail, href: `mailto:${contactEmail}` }],
  },
]
