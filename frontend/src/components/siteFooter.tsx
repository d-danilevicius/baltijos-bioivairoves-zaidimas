import { Link } from 'react-router-dom'
import {
  aboutLink,
  contactEmail,
  contactsLink,
  footerBrand,
  footerProject,
  licencesLink,
  privacyLink,
} from '../helpers/siteMessage'

export default function SiteFooter() {
  return (
    <footer className="border-t border-gray-300 bg-white px-4 py-4 text-center text-sm">
      <p>{footerBrand}</p>
      <p>{footerProject}</p>
      <p>
        <Link to="/about" className="underline">
          {aboutLink}
        </Link>
        {' | '}
        <Link to="/privacy" className="underline">
          {privacyLink}
        </Link>
        {' | '}
        <a href={`mailto:${contactEmail}`} className="underline">
          {contactsLink}
        </a>
        {' | '}
        <a href="/about#data-sources" className="underline">
          {licencesLink}
        </a>
      </p>
    </footer>
  )
}
