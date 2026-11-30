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
      'Prašymus ištrinti duomenis siųskite el. paštu; juos išnagrinėsime per vieną mėnesį.',
      'Ištrinti duomenys dar gali likti užšifruotose atsarginėse kopijose, kol šios kopijos bus pašalintos.',
      `Privatumo klausimais kreipkitės el. paštu ${contactEmail}.`,
      'Taip pat turite teisę pateikti skundą Valstybinei duomenų apsaugos inspekcijai.',
    ],
  },
  {
    id: 'cookies',
    title: 'Slapukai',
    paragraphs: [
      'BioBaltija svetainėje naudojami tik būtinieji slapukai, reikalingi tinkamam ir saugiam svetainės veikimui.',
      'Reklamos, analitikos ir naudotojų sekimo slapukų nenaudojame.',
    ],
  },
]
