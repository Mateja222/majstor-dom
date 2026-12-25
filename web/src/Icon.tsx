const paths = {
  search: 'M10.500 4a6.500 6.500 0 1 0 0 13 6.500 6.500 0 0 0 0-13M15.500 15.500 21 21',
  person: 'M12 3.500a4 4 0 1 0 0 8 4 4 0 0 0 0-8M4 21c0-4.500 3.500-7 8-7s8 2.500 8 7',
  photo: 'M3 5h18v14H3zM3 16l5-5 4 4 3-3 6 5M15.500 8.500h.01',
  tag: 'M3 3h9l9 9-9 9-9-9zM8 8h.01',
  area: 'M3 21 21 3v18zM14 21v-2.500M9.500 21v-2M18.500 21v-2',
  pin: 'M12 21.500s7-6.700 7-12a7 7 0 0 0-14 0c0 5.300 7 12 7 12M12 7a2.500 2.500 0 1 0 0 5 2.500 2.500 0 0 0 0-5',
  calendar: 'M3.500 5.500h17V21h-17zM3.500 10.500h17M8 2.500v5M16 2.500v5',
  clock: 'M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18M12 7.500V12l3.500 2.500',
  send: 'M3 11.500 21 3l-6 18-4-7.500zM11 13.500 21 3',
  star: 'm12 3 2.700 5.800 6.300.7-4.700 4.300 1.300 6.200-5.600-3.100L6.400 20l1.300-6.200L3 9.500l6.300-.7z',
  info: 'M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18M12 11v5.500M12 7.500h.01',
  chat: 'M3 4h18v13H11l-5 4.500V17H3zM7.500 9h9M7.500 12.500h5',
  route: 'M6 3.500a2.500 2.500 0 1 0 0 5 2.500 2.500 0 0 0 0-5M18 15.500a2.500 2.500 0 1 0 0 5 2.500 2.500 0 0 0 0-5M8.500 6H16a3 3 0 0 1 0 6H8a3 3 0 0 0 0 6h7.500',
  check: 'M3.500 3.500h17v17h-17zM7.500 12l3.300 3.500L16.500 9',
  city: 'M3 21V9h7v12M10 21V3h11v18M2 21h20M14 7.500h3M14 12h3M14 16.500h3M6 13h1M6 17h1',
  sun: 'M12 7.500a4.500 4.500 0 1 0 0 9 4.500 4.500 0 0 0 0-9M12 2v2M12 20v2M2 12h2M20 12h2M5 5l1.400 1.400M17.600 17.600 19 19M19 5l-1.400 1.400M6.400 17.600 5 19',
  card: 'M2.500 5h19v14h-19zM8 9a2 2 0 1 0 0 4 2 2 0 0 0 0-4M5 16.500c0-1.500 1.500-2 3-2s3 .5 3 2M14 10h4.500M14 14h4.500',
  inbox: 'M3 13 6 4h12l3 9v7H3zM3 13h5.500l1.500 3h4l1.500-3H21',
  pen: 'M4 20l1-4.500L16.500 4 20 7.500 8.500 19zM14 6.500 17.500 10',
  key: 'M8 11a5 5 0 1 0 0 10 5 5 0 0 0 0-10M11.500 12.500 21 3M17 7l3 3',
}
export type IconName = keyof typeof paths

/** Ikonica u žutom polju naslovne trake; naslov pored nje nosi značenje. */
export const Icon = ({ name }: { name: IconName }) => (
  <span className="icon" aria-hidden="true">
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.200" strokeLinecap="round" strokeLinejoin="round"><path d={paths[name]} /></svg>
  </span>
)
