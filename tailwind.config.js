/** @type {import('tailwindcss').Config} */
module.exports = {
  darkMode: ["class"],
  content: [
    "./LoyaltySystem.App/**/*.razor",
    "./LoyaltySystem.App/**/*.cshtml",
    "./LoyaltySystem.App/**/*.html",
    "./LoyaltySystem.App/**/*.js"
  ],
  theme: {
    // A compact, application-level rhythm. These values intentionally match the
    // spatial density of 90% browser zoom while retaining normal reflow.
    spacing: {
      px: "1px",
      0: "0px",
      0.5: "0.1125rem",
      1: "0.225rem",
      1.5: "0.3375rem",
      2: "0.45rem",
      2.5: "0.5625rem",
      3: "0.675rem",
      3.5: "0.7875rem",
      4: "0.9rem",
      5: "1.125rem",
      6: "1.35rem",
      7: "1.575rem",
      8: "1.8rem",
      9: "2.025rem",
      10: "2.25rem",
      11: "2.475rem",
      12: "2.7rem",
      14: "3.15rem",
      16: "3.6rem",
      20: "4.5rem",
      24: "5.4rem",
      28: "6.3rem",
      32: "7.2rem",
      36: "8.1rem",
      40: "9rem",
      44: "9.9rem",
      48: "10.8rem",
      52: "11.7rem",
      56: "12.6rem",
      60: "13.5rem",
      64: "14.4rem",
      72: "16.2rem",
      80: "18rem",
      96: "21.6rem"
    },
    fontSize: {
      // Keep captions and form text above readable minimums; scale only the
      // sizes that add visual hierarchy and consume the most vertical space.
      xs: ["0.75rem", { lineHeight: "1rem" }],
      sm: ["0.875rem", { lineHeight: "1.25rem" }],
      base: ["0.9375rem", { lineHeight: "1.4rem" }],
      lg: ["1rem", { lineHeight: "1.4rem" }],
      xl: ["1.125rem", { lineHeight: "1.5rem" }],
      "2xl": ["1.35rem", { lineHeight: "1.75rem" }],
      "3xl": ["1.6875rem", { lineHeight: "2rem" }],
      "4xl": ["2.025rem", { lineHeight: "2.25rem" }],
      "5xl": ["2.7rem", { lineHeight: "1" }],
      "6xl": ["3.375rem", { lineHeight: "1" }],
      "7xl": ["4.05rem", { lineHeight: "1" }],
      "8xl": ["5.4rem", { lineHeight: "1" }],
      "9xl": ["7.2rem", { lineHeight: "1" }]
    },
    container: {
      center: true,
      padding: "1.5rem",
      screens: {
        "2xl": "1440px"
      }
    },
    extend: {
      colors: {
        border: "hsl(var(--border) / <alpha-value>)",
        input: "hsl(var(--input) / <alpha-value>)",
        ring: "hsl(var(--ring) / <alpha-value>)",
        background: "hsl(var(--background) / <alpha-value>)",
        foreground: "hsl(var(--foreground) / <alpha-value>)",
        primary: {
          DEFAULT: "hsl(var(--primary) / <alpha-value>)",
          foreground: "hsl(var(--primary-foreground) / <alpha-value>)"
        },
        secondary: {
          DEFAULT: "hsl(var(--secondary) / <alpha-value>)",
          foreground: "hsl(var(--secondary-foreground) / <alpha-value>)"
        },
        destructive: {
          DEFAULT: "hsl(var(--destructive) / <alpha-value>)",
          foreground: "hsl(var(--destructive-foreground) / <alpha-value>)"
        },
        muted: {
          DEFAULT: "hsl(var(--muted) / <alpha-value>)",
          foreground: "hsl(var(--muted-foreground) / <alpha-value>)"
        },
        accent: {
          DEFAULT: "hsl(var(--accent) / <alpha-value>)",
          foreground: "hsl(var(--accent-foreground) / <alpha-value>)"
        },
        popover: {
          DEFAULT: "hsl(var(--popover) / <alpha-value>)",
          foreground: "hsl(var(--popover-foreground) / <alpha-value>)"
        },
        card: {
          DEFAULT: "hsl(var(--card) / <alpha-value>)",
          foreground: "hsl(var(--card-foreground) / <alpha-value>)"
        }
      },
      borderRadius: {
        lg: "var(--radius)",
        md: "calc(var(--radius) - 2px)",
        sm: "calc(var(--radius) - 4px)"
      },
      boxShadow: {
        glow: "0 18px 50px hsl(var(--primary) / 0.18)",
        soft: "0 18px 40px rgba(15, 23, 42, 0.08)"
      },
      backgroundImage: {
        "brand-radial":
          "radial-gradient(circle at top left, hsl(var(--primary) / 0.07), transparent 26%), radial-gradient(circle at bottom right, hsl(var(--accent-foreground) / 0.05), transparent 22%)",
        "card-sheen":
          "linear-gradient(180deg, hsl(var(--card) / 0.98), hsl(var(--card) / 0.88)), radial-gradient(circle at top, hsl(var(--primary) / 0.09), transparent 42%)"
      }
    }
  },
  plugins: [
    require("@tailwindcss/forms"),
    require("@tailwindcss/typography"),
    require("@tailwindcss/aspect-ratio")
  ]
};
