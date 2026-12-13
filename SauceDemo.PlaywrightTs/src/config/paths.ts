import path from 'node:path';

/** Plik z zapisaną sesją zalogowanego użytkownika (tworzy go tests/auth.setup.ts). */
export const standardUserState = path.resolve(__dirname, '../../.auth/standard_user.json');
