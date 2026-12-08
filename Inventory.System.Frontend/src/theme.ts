import type { ThemeConfig } from "antd";

// Every color of the app. The stylesheets use them as variables: primaryHover is var(--color-primary-hover).
// index.html and manifest.webmanifest cannot read this file: their copies of primary and background are checked by a test.
export const colors = {
  primary: "#244bc3",
  primaryHover: "#2143af",
  primaryActive: "#19358d",
  primarySoft: "#edf2ff",
  focus: "#91b0ff",

  text: "#182236",
  textSecondary: "#475569",
  textPlaceholder: "#5d6b80",
  textInverse: "#ffffff",

  background: "#f8f9fb",
  surface: "#ffffff",
  surfaceMuted: "#f5f8fd",
  surfaceBorder: "#c8d3e2",
  surfaceShadow: "rgb(15 23 42 / 5%)",
  border: "#b5c0d1",
  borderSecondary: "#e0e6ef",

  success: "#146c43",
  successHover: "#12523b",
  successSoft: "#e8f5ee",
  warning: "#895200",
  warningHover: "#704100",
  warningSoft: "#fff1da",
  error: "#b42336",

  // Navigation and login background
  sidebar: "#10377f",
  sidebarLight: "#194ba5",
  sidebarDark: "#0b2858",
  sidebarShine: "rgb(217 235 255 / 10%)",
  sidebarHover: "rgb(8 34 81 / 28%)",
  sidebarShadow: "rgb(14 43 94 / 19%)",

  tableHeader: "#dce7fa",
  tableHeaderActive: "#cedefa",
  tableHeaderText: "#23395d",
  tableRowHover: "#e7f0ff",

  chartBar: "#9fb8f5",
  chartBarLight: "#dce7ff",
  priceTag: "#ffe16a",
};

export function applyColors() {
  for (const [name, value] of Object.entries(colors)) {
    document.documentElement.style.setProperty(cssVariable(name), value);
  }
}

export function cssVariable(name: string) {
  return `--color-${name.replace(/[A-Z]/g, (letter) => `-${letter.toLowerCase()}`)}`;
}

export const theme: ThemeConfig = {
  token: {
    colorPrimary: colors.primary,
    colorInfo: colors.primary,
    colorSuccess: colors.success,
    colorWarning: colors.warning,
    colorError: colors.error,
    borderRadius: 8,
    colorText: colors.text,
    colorTextSecondary: colors.textSecondary,
    colorTextPlaceholder: colors.textPlaceholder,
    colorBorder: colors.border,
    colorBorderSecondary: colors.borderSecondary,
    fontFamily: "Arial, sans-serif",
    fontFamilyCode: "Arial, sans-serif",
    fontSize: 16,
    fontSizeSM: 14,
    controlHeight: 44,
  },
  components: {
    Table: {
      headerBg: colors.tableHeader,
      headerColor: colors.tableHeaderText,
      headerSortActiveBg: colors.tableHeaderActive,
      headerSortHoverBg: colors.tableHeaderActive,
      rowHoverBg: colors.tableRowHover,
      cellPaddingBlock: 16,
      borderColor: colors.surfaceBorder,
    },
    Button: {
      colorPrimaryHover: colors.primaryHover,
      colorPrimaryActive: colors.primaryActive,
      primaryShadow: "none",
      dangerShadow: "none",
      defaultShadow: "none",
    },
  },
};
