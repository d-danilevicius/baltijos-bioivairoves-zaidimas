export type AboutSection = {
  id: string
  title: string
  paragraphs: string[]
  // Facts that are not confirmed yet: only the name is shown, with the note, never an invented value
  unconfirmed?: string[]
  linksNotices?: boolean
}

export const aboutTitle = 'BioBaltija'
export const unconfirmedNote = 'Bus papildyta prieš viešą paleidimą.'
export const noticesLinkText = 'THIRD_PARTY_NOTICES.txt'
export const noticesLinkIntro = 'Trečiųjų šalių bibliotekų licencijos:'

export const aboutSections: AboutSection[] = [
  {
    id: 'about',
    title: 'Apie projektą',
    paragraphs: [
      'BioBaltija yra edukacinis lauko žaidimas mokykloms, gamtos centrams ir regioniniams parkams. Mokytojas pasirenka Lietuvos vietovę ir metų laiką, o užduotys sukuriamos iš biologinės įvairovės stebėjimų, gautų iš GBIF duomenų bazės.',
      'Tai studentiškas projektas.',
    ],
  },
  {
    id: 'trial',
    title: 'Bandomoji versija',
    paragraphs: [
      'Ši versija yra bandomoji (BETA). Joje gali būti klaidų, o duomenys gali būti pakeisti ar ištrinti. Ji skirta kviestiems pilnamečiams testuotojams.',
    ],
  },
  {
    id: 'testing-conditions',
    title: 'Testavimo sąlygos',
    paragraphs: [
      'Registruotis gali tik pilnamečiai testuotojai, turintys kvietimo kodą.',
      'Nenaudokite tikrų mokinių asmens duomenų.',
    ],
  },
  {
    id: 'privacy',
    title: 'Privatumas',
    paragraphs: [
      'Programa saugo el. pašto adresą, naudotojo vardą, rolę, klases, užduotis ir pateiktus atsakymus. Slaptažodis saugomas tik kaip užšifruota santrauka.',
    ],
    unconfirmed: ['Duomenų valdytojas', 'Teisinis pagrindas', 'Duomenų gavėjai', 'Saugojimo terminas'],
  },
  {
    id: 'cookies',
    title: 'Slapukai',
    paragraphs: [
      'Prisijungimo sesijos slapukas: jis reikalingas, kad liktumėte prisijungę. Sesija baigiasi po 15 minučių neveiklumo arba daugiausia po 2 valandų.',
      'Apsaugos nuo suklastotų užklausų slapukas: jis galioja, kol uždaroma naršyklė.',
      'Naršyklės sessionStorage žyma apie prasidėjusią sesiją: ji naudojama tik pranešti apie sesijos pabaigą ir išnyksta uždarius kortelę.',
      'Analitikos, reklamos ar sekimo slapukų nenaudojame.',
    ],
  },
  {
    id: 'data-sources',
    title: 'Duomenų šaltiniai ir licencijos',
    paragraphs: [
      'Stebėjimai ir nuotraukos gaunami per viešą GBIF API. Prie kiekvienos nuotraukos rodomas autorius, licencija ir nuoroda į šaltinį.',
      'Žemėlapio duomenys: © OpenStreetMap contributors.',
    ],
    linksNotices: true,
  },
  {
    id: 'copyright',
    title: 'Autorių teisės',
    paragraphs: [
      'Originalus programos kodas, dizainas ir turinys, sukurti autoriaus, yra saugomi autorių teisėmis ir negali būti kopijuojami, platinami ar naudojami be teisių turėtojo leidimo, išskyrus atvejus, kai tai leidžia įstatymai arba taikoma licencija.',
      'Trečiųjų šalių duomenys, nuotraukos, žemėlapiai ir bibliotekos išlaiko savo licencijas.',
    ],
    unconfirmed: ['Autorių teisių turėtojas'],
  },
  {
    id: 'contacts',
    title: 'Kontaktai',
    paragraphs: [],
    unconfirmed: ['Kontaktinis el. paštas'],
  },
]
