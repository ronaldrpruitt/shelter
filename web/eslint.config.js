import js from '@eslint/js';
import globals from 'globals';

// Keeps functions small and files single purpose. Run with `npm run lint`.
export default [
  { ignores: ['dist/**', 'public/**'] },
  js.configs.recommended,
  {
    files: ['src/**/*.js'],
    languageOptions: { globals: globals.browser },
    rules: {
      complexity: ['error', 12],
      'max-depth': ['error', 3],
      'max-lines': ['error', { max: 400, skipBlankLines: true, skipComments: true }],
      'max-lines-per-function': ['error', { max: 70, skipBlankLines: true, skipComments: true }],
      'max-statements-per-line': ['error', { max: 1 }],
      'no-unused-vars': 'error',
      'no-shadow': 'error',
      'prefer-const': 'error',
    },
  },
];
