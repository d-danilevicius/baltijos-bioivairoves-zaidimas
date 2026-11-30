import { Link } from 'react-router-dom'
import { aboutLink, footerCopyright, footerProject } from '../helpers/siteMessage'

export default function SiteFooter() {
  return (
    <footer className="border-t border-gray-300 px-4 py-4 text-center text-sm">
      <p>{footerCopyright}</p>
      <p>{footerProject}</p>
      <p>
        <Link to="/about" className="underline">
          {aboutLink}
        </Link>
      </p>
    </footer>
  )
}
