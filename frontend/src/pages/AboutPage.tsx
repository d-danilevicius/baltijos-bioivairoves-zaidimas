import PageLayout from '../components/pageLayout'
import {
  aboutSections,
  aboutTitle,
  noticesLinkIntro,
  noticesLinkText,
  unconfirmedNote,
  type AboutSection,
} from '../helpers/aboutMessage'

function Section({ section }: { section: AboutSection }) {
  const titleId = `${section.id}-title`

  return (
    <section id={section.id} aria-labelledby={titleId} className="mt-6">
      <h2 id={titleId} className="mb-2 text-xl font-semibold">
        {section.title}
      </h2>
      {section.paragraphs.map((text) => (
        <p key={text} className="mb-2">
          {text}
        </p>
      ))}
      {section.linksNotices && (
        <p className="mb-2">
          {noticesLinkIntro}{' '}
          <a href="/THIRD_PARTY_NOTICES.txt" className="underline">
            {noticesLinkText}
          </a>
        </p>
      )}
      {section.unconfirmed && (
        <ul className="list-disc pl-6">
          {section.unconfirmed.map((name) => (
            <li key={name}>
              {name}: <em>{unconfirmedNote}</em>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}

export default function AboutPage() {
  return (
    <PageLayout>
      <article className="w-full max-w-3xl rounded-2xl bg-white p-8 shadow-md">
        <h1 className="text-2xl font-bold">{aboutTitle}</h1>
        {aboutSections.map((section) => (
          <Section key={section.id} section={section} />
        ))}
      </article>
    </PageLayout>
  )
}
