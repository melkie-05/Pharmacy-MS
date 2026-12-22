/** @type {import('tailwindcss').Config} */
export default {
  content: ['./index.html', './src/**/*.{ts,tsx}'],
  theme: {
    extend: {
      colors: {
        navy: {
          DEFAULT: '#0F293A',
          dark: '#0A1D29',
          light: '#193D54'
        },
        teal: {
          DEFAULT: '#0D9488',
          hover: '#0F766E',
          soft: '#E6F7F4'
        }
      }
    }
  },
  plugins: []
};
