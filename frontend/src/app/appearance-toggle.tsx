import { fbs } from "fbtee";
import { Moon, Sun } from "lucide-react";
import { Button } from "../components/ui/button";
import { isDarkTheme, type ThemeName } from "./theme";

export function AppearanceToggle({
  theme,
  onChange,
}: {
  theme: ThemeName;
  onChange: (theme: ThemeName) => void;
}) {
  const dark = isDarkTheme(theme);

  const label = dark
    ? fbs("Passer au mode clair", "Label of the button switching the home page to light mode")
    : fbs("Passer au mode sombre", "Label of the button switching the home page to dark mode");

  return (
    <Button
      variant="ghost"
      size="icon"
      aria-label={label}
      onClick={() => onChange(dark ? "moda" : "gece")}
    >
      {dark ? (
        <Sun aria-hidden="true" className="size-4" />
      ) : (
        <Moon aria-hidden="true" className="size-4" />
      )}
    </Button>
  );
}
