import { betaNotice } from '../helpers/siteMessage'

export default function BetaBanner() {
  return (
    <p role="note" className="bg-accent px-4 py-2 text-center text-sm font-semibold text-ink">
      {betaNotice}
    </p>
  )
}
