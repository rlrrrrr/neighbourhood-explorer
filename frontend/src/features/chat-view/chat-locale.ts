export type JudgmentLocale = "fr" | "en" | "tr";

export function judgmentLocale(locale: string): JudgmentLocale {
  if (locale === "tr") {
    return "tr";
  }

  if (locale === "en" || locale === "ar") {
    return "en";
  }

  return "fr";
}
