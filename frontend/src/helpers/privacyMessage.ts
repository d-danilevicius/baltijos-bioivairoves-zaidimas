import type { InfoSectionContent } from '../components/infoSection'
import { contactEmail } from './siteMessage'

export const privacyTitle = 'Privatumas ir slapukai'

export const privacySections: InfoSectionContent[] = [
  {
    id: 'privacy',
    title: 'Asmens duomenys',
    paragraphs: [
      'Asmens duomenys tvarkomi paskyrų administravimo, sistemos veikimo, testavimo ir saugumo užtikrinimo tikslais.',
      'Tvarkomi paskyros duomenys (el. paštas, naudotojo vardas, rolė), mokymosi veiklos informacija (klasės, užduotys, pateikti atsakymai) ir techniniai veiklos duomenys (prisijungimų ir prieigos įvykių žurnalas).',
      'Žemėlapio plytelės ir stebėjimų nuotraukos įkeliamos tiesiogiai iš išorinių serverių (OpenStreetMap ir nuotraukų prieglobos), todėl jų tiekėjai gali matyti jūsų IP adresą.',
      'Asmens duomenų apsaugai taikomos techninės ir organizacinės saugumo priemonės.',
      'Naudotojai turi teisę susipažinti su savo asmens duomenimis, prašyti juos ištaisyti, ištrinti, apriboti jų tvarkymą ir naudotis kitomis pagal BDAR taikomomis teisėmis.',
      `Privatumo klausimais galima kreiptis el. paštu ${contactEmail}.`,
      'Naudotojai taip pat turi teisę pateikti skundą Valstybinei duomenų apsaugos inspekcijai.',
    ],
  },
  {
    id: 'cookies',
    title: 'Slapukai',
    paragraphs: [
      'Svetainėje naudojami tik būtinieji slapukai ir naršyklės saugykla, reikalingi prisijungimui, svetainės veikimui ir saugumui užtikrinti.',
      'Prisijungimo slapukas reikalingas, kad liktumėte prisijungę. Jis nustoja galioti po 15 minučių neveiklumo arba daugiausia po 2 valandų nuo prisijungimo.',
      'Apsaugos slapukas saugo formas nuo suklastotų užklausų. Jis ištrinamas uždarius naršyklę.',
      'Naršyklės laikinoji atmintis naudojama tik pranešti apie sesijos pabaigą. Ji išvaloma uždarius naršyklės kortelę.',
      'Reklamos, analitikos ir naudotojų sekimo slapukai nenaudojami.',
    ],
  },
]
