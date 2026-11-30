import InfoSection from '../components/infoSection'
import PageLayout from '../components/pageLayout'
import { privacySections, privacyTitle } from '../helpers/privacyMessage'

export default function PrivacyPage() {
  return (
    <PageLayout>
      <article className="w-full max-w-3xl rounded-2xl bg-white p-8 shadow-md">
        <h1 className="text-2xl font-bold">{privacyTitle}</h1>
        {privacySections.map((section) => (
          <InfoSection key={section.id} section={section} />
        ))}
      </article>
    </PageLayout>
  )
}
