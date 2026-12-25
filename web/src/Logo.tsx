const ruler = 'M6 35 11 7 20 26 29 7 34 35'
const bow = 'M49 7H56C67 7 72 13 72 21S67 35 56 35H49'

/** Znak: M je sklopivi drveni metar, a D lučna testera (ravan list i savijen ram). */
export function LogoMark({ size = 36 }: { size?: number }) {
  return (
    <svg width={size * 1.95} height={size} viewBox="0 0 78 40" aria-hidden="true" fill="none" strokeLinecap="round" strokeLinejoin="round">
      <path d={ruler} stroke="#16233b" strokeWidth="10" />
      <path d={ruler} stroke="#ffd21f" strokeWidth="6.4" />
      <path d="M6.700 30.900h2.800M7.500 26.500h2.800M8.300 22h2.800M9 17.500h2.800M33.300 30.900h-2.800M32.500 26.500h-2.800M31.700 22h-2.800M31 17.500h-2.800" stroke="#16233b" strokeWidth="1.300" strokeLinecap="butt" />
      <g fill="#16233b"><circle cx="11" cy="7" r="1.700" /><circle cx="20" cy="26" r="1.700" /><circle cx="29" cy="7" r="1.700" /></g>
      <path d="M52 5v32h-4.500l-3.500-2.700 3.500-2.600-3.500-2.700 3.500-2.700-3.500-2.600 3.500-2.700-3.500-2.700 3.500-2.600-3.500-2.700 3.500-2.700-3.500-2.600L47.500 5z" fill="#dfe7f0" stroke="#16233b" strokeWidth="1" />
      <path d={bow} stroke="#16233b" strokeWidth="8.500" />
      <path d={bow} stroke="#f0563d" strokeWidth="6.400" />
      <g fill="#16233b"><circle cx="49.500" cy="7" r="1.700" /><circle cx="49.500" cy="35" r="1.700" /></g>
    </svg>
  )
}

export const Logo = ({ size }: { size?: number }) => <span className="logo"><LogoMark size={size} />Majstor Dom</span>
