/** @type {import('tailwindcss').Config} */
export default {
  content: ['./index.html', './src/**/*.{js,ts,jsx,tsx}'],
  theme: {
    extend: {
      colors: {
        cosmos: {
          950: '#0f1238',
          900: '#191e52',
          800: '#1c2270',
          line: '#343b8f',
          glow: '#8a97ff',
          star: '#ffc857',
          ink: '#eef0ff',
          muted: '#a9afdb',
          ok: '#6ee7b7',
        },
      },
      fontFamily: {
        sans: ['"Optima"', '"Candara"', '"Gill Sans"', '"Segoe UI"', 'sans-serif'],
      },
    },
  },
  plugins: [],
};
