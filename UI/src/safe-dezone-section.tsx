import { Children, cloneElement, isValidElement, ReactElement, ReactNode } from "react";
import { useValue } from "cs2/api";
import { tool } from "cs2/bindings";
import { useLocalization } from "cs2/l10n";
import { ModuleRegistryExtend } from "cs2/modding";
import { enabled$, toggleSafeDezone } from "bindings";
import { LocaleKeys } from "locale";
import { vanilla } from "vanilla";
import iconSrc from "images/SafeDezone.svg";

/** Seksjonen med Safe dezone-knappen. Vises bare når soneverktøyet er aktivt. */
const SafeDezoneSection = () => {
  const enabled = useValue(enabled$);
  const { translate } = useLocalization();

  const Section = vanilla("Section");
  const ToolButton = vanilla("ToolButton");
  if (!Section || !ToolButton) {
    return null;
  }

  const t = (entry: readonly [string, string]) => translate(entry[0], entry[1]) ?? entry[1];
  const tooltipTheme = vanilla("descriptionTooltipTheme");
  const tooltip = (
    <>
      <div className={tooltipTheme?.title}>{t(LocaleKeys.TooltipTitle)}</div>
      <div className={tooltipTheme?.content}>{t(LocaleKeys.TooltipDescription)}</div>
    </>
  );

  return (
    <Section title={t(LocaleKeys.SectionTitle)}>
      <ToolButton
        className={vanilla("toolButtonTheme")?.button}
        selected={enabled}
        tooltip={tooltip}
        onSelect={toggleSafeDezone}
        src={iconSrc}
        focusKey={vanilla("FOCUS_DISABLED")}
      />
    </Section>
  );
};

/**
 * Utvider vanilla MouseToolOptions: rendrer originalen og legger seksjonen vår sist
 * blant barna, slik at den havner i samme panel og stil som Modus-seksjonen.
 * Vi bruker cloneElement i stedet for å mutere props.children.
 */
export const MouseToolOptionsExtension: ModuleRegistryExtend = (Component: any) => (props: any) => {
  const activeTool = useValue(tool.activeTool$);
  const isZoneTool = activeTool?.id === tool.ZONE_TOOL;

  const original: ReactNode =
    typeof Component === "function" ? Component(props) : <Component {...props} />;

  if (!isZoneTool) {
    return original as ReactElement;
  }

  const section = <SafeDezoneSection key="safe-dezone" />;

  if (isValidElement(original)) {
    const element = original as ReactElement<{ children?: ReactNode }>;
    return cloneElement(element, undefined, ...Children.toArray(element.props.children), section);
  }

  return (
    <>
      {original}
      {section}
    </>
  );
};
