/** @type {import('tailwindcss').Config} */
export default {
  content: ['./index.html', './src/**/*.{ts,tsx}'],
  theme: {
    extend: {
      colors: {
        navy: {
          DEFAULT: '#16324F',
          dark: '#0F243A',
          light: '#1F4469'
        },
        teal: {
          DEFAULT: '#176B87',
          hover: '#12566D',
          soft: '#E6F4F8'
        },
        canvas: '#F5F7FA',
        borderc: '#D9E2EC'
      }
    }
  },
  plugins: []
};
