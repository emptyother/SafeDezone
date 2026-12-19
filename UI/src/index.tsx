import { ModRegistrar } from "cs2/modding";
import { MouseToolOptionsExtension } from "safe-dezone-section";
import { MOUSE_TOOL_OPTIONS_PATH, setRegistry } from "vanilla";

const register: ModRegistrar = (moduleRegistry) => {
  setRegistry(moduleRegistry);
  moduleRegistry.extend(MOUSE_TOOL_OPTIONS_PATH, "MouseToolOptions", MouseToolOptionsExtension);
  console.log("SafeDezone: UI-modul registrert.");
};

export default register;
