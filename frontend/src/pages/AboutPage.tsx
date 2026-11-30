import InfoSection from '../components/infoSection'
import PageLayout from '../components/pageLayout'
import { aboutSections, aboutTagline, aboutTitle } from '../helpers/aboutMessage'

export default function AboutPage() {
  return (
    <PageLayout>
      <article className="w-full max-w-3xl rounded-2xl bg-white p-8 shadow-md">
        <h1 className="text-2xl font-bold">{aboutTitle}</h1>
        <p className="italic">{aboutTagline}</p>
        {aboutSections.map((section) => (
          <InfoSection key={section.id} section={section} />
        ))}
      </article>
    </PageLayout>
  )
}
