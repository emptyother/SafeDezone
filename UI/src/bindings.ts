import { bindValue, trigger } from "cs2/api";

// Må stemme med SafeDezoneUISystem.kGroup i C#.
export const BINDING_GROUP = "SafeDezone";

export const enabled$ = bindValue<boolean>(BINDING_GROUP, "enabled", true);

export const toggleSafeDezone = () => trigger(BINDING_GROUP, "toggle");
