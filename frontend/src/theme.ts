import { createTheme } from '@mui/material/styles'
import { trTR } from '@mui/material/locale'
import createCache from '@emotion/cache'

/**
 * Görsel yön: resmi evrak ve mühür. Lacivert mürekkep, onayı simgeleyen koyu yeşil, sıcak olmayan soğuk gri zemin.
 * Başlıklar Manrope, metin IBM Plex Sans (ikisi de Türkçe karakterleri tam destekler, siteyle birlikte barındırılır).
 */
export const colors = {
  ink: '#12324A',
  inkSoft: '#2B4A63',
  seal: '#0E7C66',
  sealSoft: '#E1F3EE',
  paper: '#FFFFFF',
  ground: '#F2F5F8',
  line: '#DCE3EA',
  muted: '#5B6B7B',
  legal: '#A23B2A',
  legalSoft: '#FBE9E5',
  amber: '#9A5B06',
  amberSoft: '#FCEFD9',
}

export const theme = createTheme(
  {
    palette: {
      primary: { main: colors.ink, contrastText: '#fff' },
      secondary: { main: colors.seal, contrastText: '#fff' },
      success: { main: colors.seal },
      warning: { main: '#B26A00' },
      error: { main: '#B42318' },
      background: { default: colors.ground, paper: colors.paper },
      text: { primary: '#14212E', secondary: colors.muted },
      divider: colors.line,
    },
    shape: { borderRadius: 10 },
    typography: {
      fontFamily: '"IBM Plex Sans", system-ui, -apple-system, "Segoe UI", sans-serif',
      h1: { fontFamily: 'Manrope, system-ui, sans-serif', fontWeight: 800, letterSpacing: '-0.02em' },
      h2: { fontFamily: 'Manrope, system-ui, sans-serif', fontWeight: 800, letterSpacing: '-0.015em' },
      h3: { fontFamily: 'Manrope, system-ui, sans-serif', fontWeight: 700 },
      h4: { fontFamily: 'Manrope, system-ui, sans-serif', fontWeight: 700 },
      h5: { fontFamily: 'Manrope, system-ui, sans-serif', fontWeight: 700 },
      h6: { fontFamily: 'Manrope, system-ui, sans-serif', fontWeight: 700 },
      overline: { fontWeight: 600, letterSpacing: '0.08em' },
      button: { textTransform: 'none', fontWeight: 600 },
    },
    components: {
      MuiCard: { defaultProps: { variant: 'outlined' } },
      MuiPaper: { styleOverrides: { outlined: { borderColor: colors.line } } },
      MuiTextField: { defaultProps: { size: 'small', fullWidth: true } },
      MuiButton: { defaultProps: { disableElevation: true } },
      MuiChip: { styleOverrides: { root: { fontWeight: 600 } } },
      MuiTableCell: { styleOverrides: { head: { fontWeight: 600, color: colors.muted, fontSize: 12.5 } } },
    },
  },
  trTR,
)

/** Sunucuda (önceden üretim) ve tarayıcıda aynı anahtarla oluşturulur; hidrasyonda stiller eşleşir. */
export function createEmotionCache() {
  return createCache({ key: 'css', prepend: true })
}
