export interface User {
  username: string;
  password: string;
}

const demoPassword = 'secret_sauce';

/** Publiczne dane demo. Dla prawdziwej aplikacji trzymaj sekrety w zmiennych środowiskowych. */
export const users = {
  standard: { username: 'standard_user', password: demoPassword },
  lockedOut: { username: 'locked_out_user', password: demoPassword },
  problem: { username: 'problem_user', password: demoPassword },
} satisfies Record<string, User>;
