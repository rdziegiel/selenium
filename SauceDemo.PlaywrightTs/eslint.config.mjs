import { defineConfig, globalIgnores } from 'eslint/config';
import tseslint from 'typescript-eslint';

// Cel: wykryć pominięty `await` (np. przy expect(...)), który daje fałszywie zielony test,
// a którego kompilator TypeScript nie zgłasza.
export default defineConfig([
  globalIgnores(['playwright-report/', 'test-results/', 'blob-report/']),
  {
    files: ['**/*.ts'],
    languageOptions: {
      parser: tseslint.parser,
      parserOptions: { projectService: true, tsconfigRootDir: import.meta.dirname },
    },
    plugins: { '@typescript-eslint': tseslint.plugin },
    rules: {
      '@typescript-eslint/no-floating-promises': 'error',
      '@typescript-eslint/await-thenable': 'error',
    },
  },
]);
