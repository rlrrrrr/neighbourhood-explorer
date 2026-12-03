import { fbt, type TranslatedString } from "fbtee";

export const MAX_MESSAGE_LENGTH = 500;

export type DirectionTarget = "high" | "low" | "any";

export function chatErrorMessage(code: string): TranslatedString {
  switch (code) {
    case "ai_disabled":
      return fbt(
        "Le chat est désactivé sur cette instance. La carte et la vue Données restent disponibles.",
        "Chat error when the decision model is disabled on the server",
      );
    case "ai_unavailable":
      return fbt(
        "L'assistant est indisponible pour le moment. La carte et la vue Données restent disponibles.",
        "Chat error when the decision model cannot be reached",
      );
    case "ai_busy":
      return fbt(
        "Trop de demandes sont déjà en cours. Réessaie dans un instant.",
        "Chat error when the bounded job queue is full",
      );
    case "ai_timeout":
      return fbt(
        "L'analyse a pris trop de temps. Réessaie avec une demande plus courte.",
        "Chat error when the analysis exceeds its deadline",
      );
    case "not_neighborhood_request":
      return fbt(
        "Ce message ne décrit pas un quartier où vivre. Décris l'ambiance, les commerces ou les transports qui comptent pour toi.",
        "Chat error when the message is not a neighborhood request",
      );
    case "invalid_text":
      return fbt(
        "Décris ta recherche en quelques mots, entre 3 et 500 caractères.",
        "Chat error when the message length is invalid",
      );
    case "invalid_city":
      return fbt(
        "Cette ville n'est pas disponible pour le moment.",
        "Chat error when the city plate code is invalid",
      );
    case "city_not_found":
      return fbt(
        "Cette ville n'est pas encore publiée.",
        "Chat error when the city does not exist in the database",
      );
    case "database_unavailable":
      return fbt(
        "Les données ne sont pas joignables pour le moment. Réessaie dans un instant.",
        "Chat error when the database is unavailable",
      );
    case "job_not_found":
      return fbt(
        "Ce résultat a expiré. Relance la recherche.",
        "Chat error when the polled job has expired",
      );
    case "network_error":
      return fbt(
        "Impossible de joindre le serveur. Vérifie ta connexion puis réessaie.",
        "Chat error when the network request fails",
      );
    default:
      return fbt(
        "Une erreur inattendue est survenue. Réessaie dans un instant.",
        "Generic chat error message",
      );
  }
}

export function isAiUnavailableCode(code: string): boolean {
  return (
    code === "ai_disabled" ||
    code === "ai_unavailable" ||
    code === "ai_busy" ||
    code === "ai_timeout"
  );
}

export function chatStageLabel(stage: string | null): TranslatedString {
  switch (stage) {
    case "gates":
      return fbt("Je vérifie que ta demande parle bien d'un quartier…", "Chat job stage: gates");
    case "concepts":
      return fbt("Je repère les critères de ta demande…", "Chat job stage: concepts");
    case "directions":
      return fbt("Je précise le sens de chaque critère…", "Chat job stage: directions");
    case "adjustments":
      return fbt(
        "J'ajuste les critères par rapport au quartier de référence…",
        "Chat job stage: adjustments",
      );
    case "scoring":
      return fbt("Je classe les quartiers…", "Chat job stage: scoring");
    default:
      return fbt("J'analyse ta demande…", "Chat job stage while queued");
  }
}

export function metricNameFor(metricKey: string, metricNames: ReadonlyMap<string, string>): string {
  return metricNames.get(metricKey) ?? metricKey;
}

export function directionWord(target: DirectionTarget): TranslatedString {
  switch (target) {
    case "high":
      return fbt("plus de", "Clarification answer meaning more of a metric");
    case "low":
      return fbt("moins de", "Clarification answer meaning less of a metric");
    case "any":
      return fbt("aucune préférence sur", "Clarification answer meaning no preference on a metric");
  }
}

export function clarificationMessage({
  original,
  metricName,
  target,
}: {
  original: string;
  metricName: string;
  target: DirectionTarget;
}): string {
  const suffix = ` — ${directionWord(target)} ${metricName}`;
  const available = Math.max(0, MAX_MESSAGE_LENGTH - suffix.length);

  return `${original.slice(0, available)}${suffix}`;
}

export function unsupportedAspectLabel(aspectKey: string): TranslatedString | string {
  if (aspectKey === "price") {
    return fbt("le prix", "Aspect the MVP cannot measure yet");
  }

  return aspectKey;
}

export function conceptLabel(conceptKey: string): TranslatedString | string {
  switch (conceptKey) {
    case "calm":
      return fbt("le calme", "Approximated concept: a calm neighborhood");
    case "lively":
      return fbt("l'animation", "Approximated concept: a lively neighborhood");
    case "family":
      return fbt("un cadre familial", "Approximated concept: a family-friendly neighborhood");
    case "student":
      return fbt("un cadre étudiant", "Approximated concept: a student-friendly neighborhood");
    case "everyday":
      return fbt(
        "la praticité au quotidien",
        "Approximated concept: a neighborhood convenient for daily life",
      );
    default:
      return conceptKey;
  }
}
