/** Alat okačen na radioničku tablu, ukras u zaglavlju početne strane. */
export function Pegboard() {
  const main = '#ffd21f', dark = '#16233b', wood = '#c07a3e', steel = '#f4f6f8'
  return (
    <svg className="tools" viewBox="0 0 560 430" aria-hidden="true">
      {/* čekić */}
      <g transform="translate(70 40)">
        <rect x="-10" y="28" width="20" height="215" rx="8" fill={wood} />
        <rect x="-12" y="150" width="24" height="95" rx="9" fill={main} />
        <path d="M-52 4h66c26 0 40 8 52 26l-10 4c-12-8-22-6-32-4h-76z" fill={main} />
        <rect x="-62" y="0" width="18" height="36" rx="3" fill={main} />
      </g>
      {/* ključ */}
      <g transform="translate(180 30)" fill={main}>
        <path d="M-32 0c-14 22-8 50 18 60v150c-26 10-32 40-16 62l16-14v-20l14-8 14 8v20l16 14c16-22 10-52-16-62V60c26-10 32-38 18-60L18 14v22L0 46l-18-10V14z" />
        <rect x="-5" y="80" width="10" height="110" rx="5" fill={dark} />
      </g>
      {/* valjak */}
      <g transform="translate(300 40)">
        <rect x="-62" y="0" width="112" height="46" rx="8" fill={steel} stroke={main} strokeWidth="7" />
        <path d="M50 23h22v52H0v45" fill="none" stroke={main} strokeWidth="9" strokeLinejoin="round" />
        <rect x="-13" y="116" width="26" height="110" rx="11" fill="#d8402f" />
      </g>
      {/* odvijač */}
      <g transform="translate(425 34)">
        <rect x="-20" y="0" width="40" height="110" rx="16" fill="#5a8bf5" />
        <path d="M-7 14v82M7 14v82" stroke="#fff" strokeOpacity=".45" strokeWidth="5" strokeLinecap="round" />
        <path d="M-6 110H6v112l5 14v16h-22v-16l5-14z" fill={main} />
      </g>
      {/* mistrija */}
      <g transform="translate(510 34)">
        <rect x="-11" y="0" width="22" height="78" rx="10" fill={wood} />
        <path d="M0 76v40" stroke={main} strokeWidth="10" />
        <path d="M-40 112h80L0 240z" fill={steel} stroke={main} strokeWidth="7" strokeLinejoin="round" />
      </g>
      {/* libela */}
      <g transform="translate(20 330)">
        <rect width="520" height="66" rx="8" fill={main} />
        <rect x="205" y="12" width="110" height="30" rx="15" fill="#c8e06a" />
        <ellipse cx="260" cy="24" rx="17" ry="8" fill="#fff" fillOpacity=".85" />
        <path d="M239 12v30M281 12v30" stroke={dark} strokeWidth="3" />
        <circle cx="50" cy="33" r="15" fill={dark} /><circle cx="470" cy="33" r="15" fill={dark} />
      </g>
    </svg>
  )
}
